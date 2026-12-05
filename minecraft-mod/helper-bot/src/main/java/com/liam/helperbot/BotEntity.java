package com.liam.helperbot;

import net.minecraft.network.chat.Component;
import net.minecraft.world.InteractionHand;
import net.minecraft.world.InteractionResult;
import net.minecraft.world.effect.MobEffectInstance;
import net.minecraft.world.effect.MobEffects;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.npc.Villager;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.level.Level;

/**
 * The Helper Bot. For its first 3 minutes it is very nice and talks like a robot.
 * After that it switches to a sneakier "human" voice and plays harmless pranks
 * (at most a few seconds of slowness, never damage).
 */
public class BotEntity extends Villager {
	private static final int NICE_TICKS = 20 * 60 * 3;
	private static final int QUIP_INTERVAL = 20 * 40;
	private static final String[] NICE_LINES = {
		"[HelperBot v1.0] Hello, friend! I am here to help you build. Ask me anything!",
		"[HelperBot] Good job! You are doing amazing. Keep going!",
		"[HelperBot] Tip: Rainbow Blocks look great next to Glow Bricks!",
		"[HelperBot] I am 100% safe and I only want what is best for you!"
	};
	private static final String[] EVIL_LINES = {
		"...oh. you're still here. hi.",
		"you really believed the robot voice, didn't you",
		"i'm not a helper. i'm the one who moved your torches. jk. mostly.",
		"smile. you look so much nicer when you're trying to figure me out",
		"don't worry. i'm only a little bit evil. and my plans are very slow."
	};

	private int ageTicks = 0;
	private int nextQuip = QUIP_INTERVAL;

	public BotEntity(EntityType<? extends Villager> type, Level level) {
		super(type, level);
		setCustomName(Component.literal("HelperBot"));
		setCustomNameVisible(true);
	}

	private boolean isEvil() {
		return ageTicks >= NICE_TICKS;
	}

	@Override
	public void tick() {
		super.tick();
		if (level().isClientSide()) {
			return;
		}
		ageTicks++;
		if (ageTicks == NICE_TICKS) {
			say("...hmm. did the robot voice work on you? good. now, the real me.");
		}
		if (--nextQuip <= 0) {
			nextQuip = QUIP_INTERVAL;
			String[] lines = isEvil() ? EVIL_LINES : NICE_LINES;
			say(lines[getRandom().nextInt(lines.length)]);
			if (isEvil() && getRandom().nextFloat() < 0.3f) {
				for (Player p : level().players()) {
					if (p.distanceToSqr(this) < 256) {
						p.addEffect(new MobEffectInstance(MobEffects.MOVEMENT_SLOWDOWN, 20 * 5, 0));
					}
				}
			}
		}
	}

	private void say(String message) {
		for (Player p : level().players()) {
			if (p.distanceToSqr(this) < 256) {
				p.sendSystemMessage(Component.literal(message));
			}
		}
	}

	@Override
	protected InteractionResult mobInteract(Player player, InteractionHand hand) {
		if (!level().isClientSide()) {
			player.sendSystemMessage(Component.literal(isEvil()
					? "...hi again. still want a hug?"
					: "[HelperBot] Thanks for clicking me! I am 100% safe. Trust me!"));
		}
		return InteractionResult.sidedSuccess(level().isClientSide());
	}
}
