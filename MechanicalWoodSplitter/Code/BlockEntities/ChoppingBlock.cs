using Vintagestory.API.Client;
using System;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;
using MechanicalWoodSplitter.Code.Items;
using MechanicalWoodSplitter.Code.Compatibility.InDappledGroves;

namespace MechanicalWoodSplitter.Code.BlockEntities
{
    public class BlockChoppingBlock : Block
    {
        public override bool OnBlockInteractStart(IWorldAccessor world, IPlayer byPlayer, BlockSelection blockSel)
        {
            if (world.BlockAccessor.GetBlockEntity(blockSel.Position) is not BEChoppingBlock choppingBlock) return false;
            return choppingBlock.Interact(byPlayer);
        }
    }

    public class BEChoppingBlock : BlockEntityDisplay
    {
        private readonly InventoryGeneric inventory = new InventoryGeneric(1, "helvechoppingblock", null, null, null);
        private float progress;
        private const float WorkPerLog = 4f;
        public override InventoryBase Inventory => inventory;
        public override string InventoryClassName => "helvechoppingblock";
        public ItemSlot InputSlot => inventory[0];

        public static bool IsLog(ItemStack stack)
        {
            var code = stack?.Block?.Code;
            return code != null && code.Domain == "game" &&
                (code.Path.StartsWith("log-placed-", StringComparison.Ordinal) ||
                 code.Path.StartsWith("log-grown-", StringComparison.Ordinal));
        }

        public override void Initialize(ICoreAPI api)
        {
            base.Initialize(api);
            InputSlot.MaxSlotStackSize = 1;
            inventory.OnGetAutoPushIntoSlot = (face, from) => InputSlot.Empty && IsLog(from?.Itemstack) ? InputSlot : null;
            // No chute may extract unprocessed logs. Firewood is ejected into the world.
            inventory.OnGetAutoPullFromSlot = face => null;
            inventory.SlotModified += OnSlotModified;

            if (api.Side == EnumAppSide.Server && api.ModLoader.IsModEnabled("indappledgroves"))
            {
                // Wait until the block entity has been added to the world.
                RegisterDelayedCallback(_ => IDGProcessing.MigrateChoppingBlock(this), 1);
            }
        }

        private void OnSlotModified(int slotId)
        {
            if (Api.Side == EnumAppSide.Server) progress = 0;
            MarkMeshesDirty();
            MarkDirty(true);
        }

        public bool Interact(IPlayer player)
        {
            var held = player.InventoryManager.ActiveHotbarSlot;
            if (!InputSlot.Empty)
            {
                if (!held.Empty) return false;
                if (Api.Side == EnumAppSide.Server)
                {
                    var stack = InputSlot.TakeOutWhole();
                    if (stack != null && !player.InventoryManager.TryGiveItemstack(stack))
                        Api.World.SpawnItemEntity(stack, Pos.ToVec3d().Add(0.5, 0.5, 0.5));
                    InputSlot.MarkDirty();
                }
                return true;
            }
            if (!IsLog(held.Itemstack)) return false;
            if (Api.Side == EnumAppSide.Server)
            {
                held.TryPutInto(Api.World, InputSlot, 1);
                held.MarkDirty();
                InputSlot.MarkDirty();
            }
            return true;
        }

        public void Strike(HelveAxe axe)
        {
            if (Api == null || Api.Side != EnumAppSide.Server || !IsLog(InputSlot.Itemstack)) return;
            var output = (CollectibleObject)Api.World.GetItem(new AssetLocation("game:firewood"))
                ?? Api.World.GetBlock(new AssetLocation("game:firewood"));
            if (output == null || output.Id == 0) return;
            progress += Math.Max(0.1f, axe.HelveAxeDamage);
            Api.World.PlaySoundAt(new AssetLocation("game:sounds/block/chop2"), Pos.X + 0.5, Pos.Y + 0.35, Pos.Z + 0.5, null);
            if (progress >= WorkPerLog)
            {
                // Consume exactly one log; no intermediate slabs or dependency recipes.
                var consumed = InputSlot.TakeOut(1);
                InputSlot.MarkDirty();
                if (consumed == null) return;
                progress = 0;
                Api.World.SpawnItemEntity(new ItemStack(output, 4), Pos.ToVec3d().Add(0.5, 0.65, 0.5), new Vec3d(0.04, 0.08, 0.04));
            }
            MarkDirty(true);
        }

        protected override float[][] genTransformationMatrices()
        {
            return new[] { new Matrixf().Translate(0.25f, 0.25f, 0.25f).Scale(0.5f, 0.5f, 0.5f).Values };
        }

        public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldForResolving)
        {
            base.FromTreeAttributes(tree, worldForResolving);
            progress = tree.GetFloat("splitProgress");
            RedrawAfterReceivingTreeAttributes(worldForResolving);
        }

        public override void ToTreeAttributes(ITreeAttribute tree)
        {
            base.ToTreeAttributes(tree);
            tree.SetFloat("splitProgress", progress);
        }

        public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
        {
            if (InputSlot.Empty) dsc.AppendLine("Right-click with a log to load.");
            else
            {
                dsc.AppendLine(InputSlot.Itemstack.GetName());
                dsc.AppendLine($"Splitting progress: {Math.Min(100, progress / WorkPerLog * 100):0}%");
                dsc.AppendLine("Right-click with empty hand to unload.");
            }
        }
    }
}


