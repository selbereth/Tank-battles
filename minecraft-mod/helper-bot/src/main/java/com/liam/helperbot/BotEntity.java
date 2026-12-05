package com.liam.helperbot;

import net.minecraft.entity.EntityType;
import net.minecraft.entity.effect.StatusEffectInstance;
import net.minecraft.entity.effect.StatusEffects;
import net.minecraft.entity.passive.VillagerEntity;
import net.minecraft.entity.player.PlayerEntity;
import net.minecraft.text.Text;
import net.minecraft.util.ActionResult;
import net.minecraft.util.Hand;
import net.minecraft.world.World;

/**
 * The Helper Bot. For its first 3 minutes it is very nice and talks like a robot.
 * After that it switches to a sneakier "human" voice and plays harmless pranks
 * (it can only make you slow for a few seconds, never hurt you).
 */
public class BotEntity extends VillagerEntity {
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

	public BotEntity(EntityType<? extends VillagerEntity> type, World world) {
		super(type, world);
		setCustomName(Text.literal("HelperBot"));
		setCustomNameVisible(true);
	}

	private boolean isEvil() {
		return ageTicks >= NICE_TICKS;
	}

	@Override
	public void tick() {
		super.tick();
		if (getWorld().isClient()) {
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
				for (PlayerEntity p : getWorld().getPlayers()) {
					if (p.squaredDistanceTo(this) < 256) {
						p.addStatusEffect(new StatusEffectInstance(StatusEffects.SLOWNESS, 20 * 5, 0));
					}
				}
			}
		}
	}

	private void say(String message) {
		for (PlayerEntity p : getWorld().getPlayers()) {
			if (p.squaredDistanceTo(this) < 256) {
				p.sendMessage(Text.literal(message), false);
			}
		}
	}

	@Override
	public ActionResult interactMob(PlayerEntity player, Hand hand) {
		if (!getWorld().isClient()) {
			player.sendMessage(Text.literal(isEvil()
					? "...hi again. still want a hug?"
					: "[HelperBot] Thanks for clicking me! I am 100% safe. Trust me!"), false);
		}
		return ActionResult.SUCCESS;
	}
}
