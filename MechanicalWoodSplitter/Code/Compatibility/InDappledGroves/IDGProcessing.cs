using InDappledGroves.BlockEntities;
using InDappledGroves.Util.Config;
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
        internal static void Strike(ICoreAPI api, BlockEntity station, HelveAxe axe)
        {
            if (station is not IDGBEWorkstation workstation) return;

            workstation.recipecomplete = false;
            if (workstation.InputSlot.Empty) return;

            api.World.PlaySoundAt(new AssetLocation("game:sounds/block/chop2"), workstation.Pos.X, workstation.Pos.Y, workstation.Pos.Z, null);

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
                    for (int i = output.StackSize; i > 0; i--)
                    {
                        api.World.SpawnItemEntity(new ItemStack(output.Collectible, 1), workstation.Pos.ToVec3d(), new Vec3d(0.05, 0.1, 0.05));
                    }
                }

                handler.clearRecipe(true);
            }

            workstation.updateMeshes();
            workstation.MarkDirty(true);
        }
    }
}
