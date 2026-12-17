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
            if (workstation == null || HelveAxeStack?.Collectible is not HelveAxe axe) return;
            if (api.World.BlockAccessor.GetBlockEntity(workstation.Pos) != workstation) return;

            // Vanilla calls this on visible client impacts as well as server processing ticks.
            if (api.Side == EnumAppSide.Client)
            {
                api.World.PlaySoundAt(new AssetLocation("game:sounds/block/chop2"), workstation.Pos.X + 0.5,
                    workstation.Pos.Y + 0.5, workstation.Pos.Z + 0.5, null, true, 12f, 1f);
                return;
            }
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
