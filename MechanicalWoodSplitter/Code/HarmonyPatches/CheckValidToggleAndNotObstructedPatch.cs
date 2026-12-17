using HarmonyLib;
using MechanicalWoodSplitter.Code.BlockEntities;
using MechanicalWoodSplitter.Code.Compatibility.InDappledGroves;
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
            var api = __instance.Api;
            var station = api.World.BlockAccessor.GetBlockEntity(pos);
            var supported = station is BEChoppingBlock ||
                (api.ModLoader.IsModEnabled("indappledgroves") && IDGProcessing.IsWorkstation(station));
            behavior.FakeAnvil.workstation = supported ? station : null;
            // Do not allow a helve axe to hammer an actual anvil.
            target.SetValue(supported ? behavior.FakeAnvil : null);
        }
    }
}
