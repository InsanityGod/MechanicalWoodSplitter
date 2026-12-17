using MechanicalWoodSplitter.Code.BlockEntities;
using MechanicalWoodSplitter.Code.Compatibility.InDappledGroves;
using MechanicalWoodSplitter.Code.EntityBehaviors;
using MechanicalWoodSplitter.Code.Items;
using Vintagestory.API.Common;
using Vintagestory.GameContent;
using Vintagestory.GameContent.Mechanics;

namespace MechanicalWoodSplitter.Code.FakeStuff
{
    // Reuses the vanilla helve strike callback without performing anvil work.
    public class FakeBlockEntityAnvil(HelveAxeBaseBlockEntitybehavior helveAxeBehavior) : BlockEntityAnvil
    {
        public BlockEntity workstation { get; internal set; }
        public ItemStack HelveAxeStack => (HelveAxeBehavior.Blockentity as BEHelveHammer)?.HammerStack;
        public readonly HelveAxeBaseBlockEntitybehavior HelveAxeBehavior = helveAxeBehavior;

        public override void OnHelveHammerHit()
        {
            var api = HelveAxeBehavior.Api;
            if (api.Side != EnumAppSide.Server || workstation == null || HelveAxeStack?.Collectible is not HelveAxe axe) return;
            if (api.World.BlockAccessor.GetBlockEntity(workstation.Pos) != workstation) return;
            if (workstation is BEChoppingBlock choppingBlock)
            {
                choppingBlock.Strike(axe);
            }
            else if (api.ModLoader.IsModEnabled("indappledgroves"))
            {
                IDGProcessing.Strike(api, workstation, axe);
            }
        }
    }
}
