using HarmonyLib;
using InDappledGroves.BlockEntities;
using System.Reflection;
using Vintagestory.GameContent;

namespace MechanicalWoodSplitter.Code.Compatibility.InDappledGroves
{
    [HarmonyPatchCategory("mod:indappledgroves")]
    [HarmonyPatch]
    public static class FixItemStackSizeOfChoppingBlock
    {
        public static MethodBase TargetMethod() =>
            AccessTools.Method(typeof(IDGBEWorkstation), nameof(IDGBEWorkstation.Initialize));

        public static void Postfix(BlockEntityDisplay __instance)
        {
            if (__instance.InventoryClassName != "choppingblock") return;
            __instance.Inventory[0].MaxSlotStackSize = 1;
            __instance.Inventory[1].MaxSlotStackSize = 0;
        }
    }
}
