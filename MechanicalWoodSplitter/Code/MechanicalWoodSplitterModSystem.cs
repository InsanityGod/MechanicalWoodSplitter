using MechanicalWoodSplitter.Code.BlockEntities;
using MechanicalWoodSplitter.Code.EntityBehaviors;
using MechanicalWoodSplitter.Code.Items;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Util;
using Vintagestory.GameContent.Mechanics;

namespace MechanicalWoodSplitter.Code
{
    public partial class MechanicalWoodSplitterModSystem : ModSystem
    {
        public override void Start(ICoreAPI api)
        {
            api.RegisterItemClass($"{Mod.Info.ModID}.helveaxe", typeof(HelveAxe));
            api.RegisterBlockClass($"{Mod.Info.ModID}.choppingblock", typeof(BlockChoppingBlock));
            api.RegisterBlockEntityClass($"{Mod.Info.ModID}.choppingblock", typeof(BEChoppingBlock));
            api.RegisterBlockEntityBehaviorClass($"{Mod.Info.ModID}.HelveAxeBaseBlockEntityBehavior", typeof(HelveAxeBaseBlockEntitybehavior));
            // Keep the existing registry names rather than using AutoRegistry via AutoSetup.
            AutoPatch(api);
        }

        public override void AssetsFinalize(ICoreAPI api)
        {
            foreach(var helveHammerBase in api.World.Blocks.OfType<BlockHelveHammer>())
            {
                helveHammerBase.BlockEntityBehaviors = helveHammerBase.BlockEntityBehaviors.Append(new BlockEntityBehaviorType()
                {
                    Name = $"{Mod.Info.ModID}.HelveAxeBaseBlockEntityBehavior"
                });
            }
        }

        public override void Dispose() => AutoDispose();
    }
}