package com.liam.helperbot;

import net.minecraft.core.registries.Registries;
import net.minecraft.world.entity.EntityType;
import net.minecraft.world.entity.MobCategory;
import net.minecraft.world.entity.npc.Villager;
import net.neoforged.bus.api.IEventBus;
import net.neoforged.neoforge.event.entity.EntityAttributeCreationEvent;
import net.neoforged.neoforge.registries.DeferredHolder;
import net.neoforged.neoforge.registries.DeferredRegister;
import net.neoforged.fml.common.Mod;

@Mod(HelperBotMod.MOD_ID)
public class HelperBotMod {
	public static final String MOD_ID = "helperbot";

	public static final DeferredRegister<EntityType<?>> ENTITY_TYPES =
			DeferredRegister.create(Registries.ENTITY_TYPE, MOD_ID);

	public static final DeferredHolder<EntityType<?>, EntityType<BotEntity>> BOT =
			ENTITY_TYPES.register("helper_bot", () -> EntityType.Builder
					.of(BotEntity::new, MobCategory.CREATURE)
					.sized(0.6f, 1.95f)
					.build(MOD_ID + ":helper_bot"));

	public HelperBotMod(IEventBus modBus) {
		ENTITY_TYPES.register(modBus);
		modBus.addListener(this::registerAttributes);
	}

	private void registerAttributes(EntityAttributeCreationEvent event) {
		event.put(BOT.get(), Villager.createAttributes().build());
	}
}
