using HarmonyLib;
using InDappledGroves.BlockEntities;
using InDappledGroves.CollectibleBehaviors;
using MechanicalWoodSplitter.Code.Items;
using System;
using System.Reflection;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
using Vintagestory.GameContent.Mechanics;

namespace MechanicalWoodSplitter.Code.Compatibility.InDappledGroves
{
    [HarmonyPatchCategory("mod:indappledgroves")]
    [HarmonyPatch]
    public static class DisplayHelveRecipeProgress
    {
        public static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(IDGBEWorkstation), nameof(IDGBEWorkstation.GetBlockInfo));

        public static void Postfix(BlockEntityDisplay __instance, IPlayer forPlayer, StringBuilder dsc)
        {
            if (__instance is not IDGBEWorkstation workstation || workstation.InputSlot.Empty) return;

            var world = workstation.Api.World;
            BEHelveHammer helve = null;
            foreach (var face in BlockFacing.HORIZONTALS)
            {
                var candidate = world.BlockAccessor.GetBlockEntity<BEHelveHammer>(workstation.Pos.AddCopy(face, 3));
                if (candidate?.HammerStack?.Collectible is HelveAxe && candidate.facing == face.Opposite)
                {
                    helve = candidate;
                    break;
                }
            }

            if (helve == null) return;

            var handler = workstation.recipeHandler;
            if (!handler.GetMatchingRecipes(world, workstation.InputSlot, "chopping",
                workstation.InventoryClassName, workstation.workstationtype, out var recipe)) return;

            // IDG already displays the matching output if the player is holding a chopping tool.
            var held = forPlayer.InventoryManager.ActiveHotbarSlot.Itemstack;
            bool idgShowsRecipe = held?.Collectible.GetBehavior<BehaviorIDGTool>()?.GetToolModeName(held) == "chopping";

            if (!idgShowsRecipe)
            {
                dsc.AppendLine(helve.HammerStack.GetName() + ":");
                foreach (var output in recipe.Output)
                {
                    var stack = output.ResolvedItemstack;
                    dsc.AppendLine($"{Lang.GetMatching("indappledgroves:recipeoutputstack")} {stack.StackSize} {stack.GetName()}");
                }

                var returnStack = recipe.ReturnStack.ResolvedItemstack;
                if (returnStack is { Id: not 0 })
                {
                    dsc.AppendLine($"& {returnStack.StackSize} {returnStack.GetName()}");
                }
            }

            // The percentage is synchronised by IDG, but its recipe object is not.
            if (!idgShowsRecipe || handler.recipe == null)
            {
                dsc.AppendLine($"{Lang.GetMatching("indappledgroves:recipeprogress")} {Math.Round(handler.recipeProgress * 100)}%");
            }
        }
    }
}
