using InDappledGroves.BlockEntities;
using InDappledGroves.Util.Config;
using MechanicalWoodSplitter.Code.BlockEntities;
using MechanicalWoodSplitter.Code.Items;
using System.Runtime.CompilerServices;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace MechanicalWoodSplitter.Code.Compatibility.InDappledGroves
{
    // Keep IDG types out of the method signatures and prevent inlining into the standalone path.
    internal static class IDGProcessing
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool IsWorkstation(BlockEntity station) => station is IDGBEWorkstation;

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void MigrateChoppingBlock(BEChoppingBlock source)
        {
            var api = source.Api;
            var world = api.World;
            var pos = source.Pos;
            var blocks = world.BlockAccessor;

            // The chunk may have unloaded or the block may have been removed before the callback.
            if (blocks.GetBlockEntity(pos) != source) return;

            // Other mods can reuse BEChoppingBlock; only migrate our own block.
            var code = blocks.GetBlock(pos).Code;
            if (code.Domain != "mechanicalwoodsplitter" || code.Path != "choppingblock") return;

            // The standalone shape uses oak textures and has no directional variant.
            var replacement = world.GetBlock(new AssetLocation("indappledgroves:choppingblock-oak-east"));
            if (replacement == null || replacement.BlockId == 0)
            {
                api.Logger.Warning("Mechanical Wood Splitter: IDG chopping block not found; leaving the standalone block at " + pos);
                return;
            }

            // Remove the input before replacing the old block entity so it cannot be dropped twice.
            var stack = source.InputSlot.Empty ? null : source.InputSlot.TakeOutWhole();
            blocks.SetBlock(replacement.BlockId, pos);

            if (blocks.GetBlockEntity(pos) is IDGBEWorkstation workstation)
            {
                if (stack == null) return;

                // Use the same recipe acceptance check as IDG's automated input.
                if (workstation.InputSlot.Empty && stack.StackSize <= workstation.InputSlot.MaxSlotStackSize &&
                    workstation.recipeHandler.GetMatchingRecipes(world, new DummySlot(stack), "any",
                        workstation.InventoryClassName, workstation.workstationtype, out _))
                {
                    workstation.InputSlot.Itemstack = stack;
                    workstation.InputSlot.MarkDirty();
                    workstation.updateMeshes();
                    workstation.MarkDirty(true);
                    return;
                }
            }
            else
            {
                api.Logger.Warning("Mechanical Wood Splitter: IDG workstation was not created at " + pos);
            }

            // Do not discard a log that IDG cannot process.
            if (stack != null)
                world.SpawnItemEntity(stack, pos.ToVec3d().Add(0.5, 0.5, 0.5));
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Strike(ICoreAPI api, BlockEntity station, HelveAxe axe)
        {
            if (station is not IDGBEWorkstation workstation) return;

            workstation.recipecomplete = false;
            if (workstation.InputSlot.Empty) return;

            workstation.recipeHandler.GetMatchingRecipes(
                api.World,
                workstation.InputSlot,
                "chopping",
                workstation.Block.Attributes["inventoryclass"].ToString(),
                workstation.Block.Attributes["workstationproperties"]["workstationtype"].ToString(),
                out var recipe
            );

            workstation.recipeHandler.recipe = recipe;
            if (recipe == null) return;

            var handler = workstation.recipeHandler;
            var inputStack = workstation.InputSlot.Itemstack;
            handler.resistance = (inputStack.Block != null ? inputStack.Block.Resistance : inputStack.Item.Attributes["resistance"].AsFloat(0f)) * IDGToolConfig.Current.baseWorkstationResistanceMult;
            handler.curDmgFromMiningSpeed = axe.HelveAxeDamage * IDGToolConfig.Current.baseWorkstationMiningSpdMult;
            handler.currentMiningDamage += 0.5f * handler.curDmgFromMiningSpeed;
            handler.recipeProgress = handler.currentMiningDamage / handler.resistance;

            if (handler.currentMiningDamage >= handler.resistance)
            {
                workstation.recipecomplete = true;
                var returnStack = recipe.ReturnStack.ResolvedItemstack;
                var craftedStacks = recipe.TryCraftNow(api, workstation.InputSlot);
                workstation.InputSlot.Itemstack = null;

                if (returnStack.Collectible.FirstCodePart(0) != "air")
                {
                    craftedStacks = [..craftedStacks, returnStack.Clone()];
                }

                foreach (var output in craftedStacks)
                {
                    // IDG leaves empty entries for outputs with a non-positive quantity.
                    if (output == null) continue;
                    for (int i = output.StackSize; i > 0; i--)
                    {
                        var single = output.Clone();
                        single.StackSize = 1;
                        api.World.SpawnItemEntity(single, workstation.Pos.ToVec3d(), new Vec3d(0.05, 0.1, 0.05));
                    }
                }

                handler.clearRecipe(true);
            }

            workstation.updateMeshes();
            workstation.MarkDirty(true);
        }
    }
}
