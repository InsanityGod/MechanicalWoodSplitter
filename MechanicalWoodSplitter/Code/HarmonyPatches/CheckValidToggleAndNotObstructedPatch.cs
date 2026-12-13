using HarmonyLib;
using MechanicalWoodSplitter.Code.BlockEntities;
using MechanicalWoodSplitter.Code.EntityBehaviors;
using MechanicalWoodSplitter.Code.Items;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent.Mechanics;

namespace MechanicalWoodSplitter.Code.HarmonyPatches
{
    [HarmonyPatch(typeof(BEHelveHammer), "CheckValidToggleAndNotObstructed")]
    public static class CheckValidToggleAndNotObstructedPatch
    {
        public static void Postfix(BEHelveHammer __instance)
        {
            var traverse = Traverse.Create(__instance);
            var target = traverse.Field("targetAnvil");
            var behavior = __instance.GetBehavior<HelveAxeBaseBlockEntitybehavior>();
            if (behavior == null) return;
            if (__instance.HammerStack?.Item is not HelveAxe)
            {
                behavior.FakeAnvil.workstation = null;
                return; // vanilla hammer and anvil remain untouched
            }
            var pos = traverse.Field("anvilPos").GetValue<BlockPos>();
            var station = __instance.Api.World.BlockAccessor.GetBlockEntity(pos) as BEChoppingBlock;
            behavior.FakeAnvil.workstation = station;
            // Do not allow a helve axe to hammer an actual anvil.
            target.SetValue(station == null ? null : behavior.FakeAnvil);
        }
    }
}
