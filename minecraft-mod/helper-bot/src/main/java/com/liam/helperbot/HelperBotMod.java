package com.liam.helperbot;

import net.fabricmc.api.ModInitializer;
import net.fabricmc.fabric.api.object.builder.v1.entity.FabricDefaultAttributeRegistry;
import net.fabricmc.fabric.api.object.builder.v1.entity.FabricEntityTypeBuilder;
import net.minecraft.entity.EntityDimensions;
import net.minecraft.entity.EntityType;
import net.minecraft.entity.SpawnGroup;
import net.minecraft.entity.passive.VillagerEntity;
import net.minecraft.registry.Registries;
import net.minecraft.registry.Registry;
import net.minecraft.registry.RegistryKey;
import net.minecraft.registry.RegistryKeys;
import net.minecraft.util.Identifier;

public class HelperBotMod implements ModInitializer {
	public static final Identifier BOT_ID = Identifier.of("helperbot", "helper_bot");
	public static EntityType<BotEntity> BOT;

	@Override
	public void onInitialize() {
		RegistryKey<EntityType<?>> key = RegistryKey.of(RegistryKeys.ENTITY_TYPE, BOT_ID);
		BOT = Registry.register(Registries.ENTITY_TYPE, BOT_ID,
				FabricEntityTypeBuilder.create(SpawnGroup.CREATURE, BotEntity::new)
						.dimensions(EntityDimensions.fixed(0.6f, 1.95f))
						.build(key));
		FabricDefaultAttributeRegistry.register(BOT, VillagerEntity.createVillagerAttributes());
	}
}
