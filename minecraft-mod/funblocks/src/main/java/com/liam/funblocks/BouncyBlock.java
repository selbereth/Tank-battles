package com.liam.funblocks;

import net.minecraft.block.Block;
import net.minecraft.block.BlockState;
import net.minecraft.entity.Entity;
import net.minecraft.util.math.BlockPos;
import net.minecraft.util.math.Vec3d;
import net.minecraft.world.BlockView;
import net.minecraft.world.World;

/** A block you bounce on, and you take no fall damage. */
public class BouncyBlock extends Block {
	public BouncyBlock(Settings settings) {
		super(settings);
	}

	@Override
	public void onLandedUpon(World world, BlockState state, BlockPos pos, Entity entity, float fallDistance) {
		entity.handleFallDamage(fallDistance, 0.0F, world.getDamageSources().fall());
	}

	@Override
	public void onEntityLand(BlockView world, Entity entity) {
		Vec3d v = entity.getVelocity();
		if (v.y < 0) {
			entity.setVelocity(v.x, -v.y * 0.95, v.z);
		}
	}
}
