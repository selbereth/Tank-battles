package com.liam.funblocks;

import net.fabricmc.api.ModInitializer;
import net.fabricmc.fabric.api.itemgroup.v1.ItemGroupEvents;
import net.minecraft.block.AbstractBlock;
import net.minecraft.block.Block;
import net.minecraft.block.MapColor;
import net.minecraft.block.piston.PistonBehavior;
import net.minecraft.item.BlockItem;
import net.minecraft.item.Item;
import net.minecraft.item.ItemGroups;
import net.minecraft.registry.Registries;
import net.minecraft.registry.Registry;
import net.minecraft.registry.RegistryKey;
import net.minecraft.registry.RegistryKeys;
import net.minecraft.sound.BlockSoundGroup;
import net.minecraft.util.Identifier;

import java.util.function.Function;

public class FunBlocks implements ModInitializer {
	public static final String MOD_ID = "funblocks";

	public static Block RAINBOW_BLOCK;
	public static Block GLOW_BRICK;
	public static Block BOUNCY_BLOCK;

	private static Block register(String name, Function<AbstractBlock.Settings, Block> maker, AbstractBlock.Settings settings) {
		Identifier id = Identifier.of(MOD_ID, name);
		RegistryKey<Block> blockKey = RegistryKey.of(RegistryKeys.BLOCK, id);
		Block block = Registry.register(Registries.BLOCK, blockKey, maker.apply(settings.registryKey(blockKey)));
		RegistryKey<Item> itemKey = RegistryKey.of(RegistryKeys.ITEM, id);
		Registry.register(Registries.ITEM, itemKey,
				new BlockItem(block, new Item.Settings().registryKey(itemKey).useBlockPrefixedTranslationKey()));
		return block;
	}

	@Override
	public void onInitialize() {
		RAINBOW_BLOCK = register("rainbow_block", Block::new,
				AbstractBlock.Settings.create().mapColor(MapColor.PINK).strength(1.5f, 6.0f).sounds(BlockSoundGroup.AMETHYST_BLOCK).requiresTool());
		GLOW_BRICK = register("glow_brick", Block::new,
				AbstractBlock.Settings.create().mapColor(MapColor.YELLOW).strength(1.5f, 6.0f).sounds(BlockSoundGroup.STONE).luminance(state -> 15));
		BOUNCY_BLOCK = register("bouncy_block", BouncyBlock::new,
				AbstractBlock.Settings.create().mapColor(MapColor.LIME).strength(0.5f).sounds(BlockSoundGroup.SLIME).pistonBehavior(PistonBehavior.NORMAL));

		ItemGroupEvents.modifyEntriesEvent(ItemGroups.BUILDING_BLOCKS).register(entries -> {
			entries.add(RAINBOW_BLOCK);
			entries.add(GLOW_BRICK);
			entries.add(BOUNCY_BLOCK);
		});
	}
}
