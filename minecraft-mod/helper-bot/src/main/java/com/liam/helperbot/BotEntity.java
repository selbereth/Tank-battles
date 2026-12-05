package com.liam.helperbot;

import net.minecraft.network.chat.Component;
import net.minecraft.sounds.SoundEvent;
import net.minecraft.sounds.SoundEvents;
import net.minecraft.sounds.SoundSource;
import net.minecraft.world.InteractionHand;
import net.minecraft.world.InteractionResult;
import net.minecraft.world.effect.MobEffectInstance;
import net.minecraft.world.effect.MobEffects;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.npc.Villager;
import net.minecraft.world.entity.player.Player;
import net.minecraft.world.level.Level;

/**
 * The Helper Bot. For its first 3 minutes it is very nice (happy voice).
 * After that it switches to a sneaky voice and plays harmless pranks
 * (at most a few seconds of slowness, never damage).
 *
 * It talks with sounds only, no chat text. The sounds below are built-in
 * placeholders; swap them for recorded voice clips (see README).
 */
public class BotEntity extends Villager {
	private static final int NICE_TICKS = 20 * 60 * 3;
	private static final int QUIP_INTERVAL = 20 * 40;
	private static final SoundEvent NICE_VOICE = SoundEvents.VILLAGER_CELEBRATE;
	private static final SoundEvent EVIL_VOICE = SoundEvents.ENDERMAN_STARE;
	private static final SoundEvent SWITCH_VOICE = SoundEvents.ENDERMAN_TELEPORT;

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
			speak(SWITCH_VOICE);
		}
		if (--nextQuip <= 0) {
			nextQuip = QUIP_INTERVAL;
			speak(isEvil() ? EVIL_VOICE : NICE_VOICE);
			if (isEvil() && getRandom().nextFloat() < 0.3f) {
				for (Player p : level().players()) {
					if (p.distanceToSqr(this) < 256) {
						p.addEffect(new MobEffectInstance(MobEffects.MOVEMENT_SLOWDOWN, 20 * 5, 0));
					}
				}
			}
		}
	}

	private void speak(SoundEvent sound) {
		level().playSound(null, getX(), getY(), getZ(), sound, SoundSource.NEUTRAL, 2.0f, isEvil() ? 0.6f : 1.2f);
	}

	@Override
	protected InteractionResult mobInteract(Player player, InteractionHand hand) {
		if (!level().isClientSide()) {
			speak(isEvil() ? EVIL_VOICE : NICE_VOICE);
		}
		return InteractionResult.sidedSuccess(level().isClientSide());
	}
}
