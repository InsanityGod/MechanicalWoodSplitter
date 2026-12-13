using Vintagestory.API.Common;

namespace MechanicalWoodSplitter.Code.Items
{
    public class HelveAxe : Item
    {
        public float HelveAxeDamage { get; private set; }
        public override void OnLoaded(ICoreAPI api)
        {
            base.OnLoaded(api);
            // Preserve upstream metal-tier progression even if nested ByType attributes
            // are not expanded by the installed game version.
            float defaultDamage = LastCodePart() switch
            {
                "tinbronze" => 0.5f,
                "bismuthbronze" => 0.6f,
                "blackbronze" => 0.8f,
                "iron" => 1f,
                "meteoriciron" => 1.5f,
                "steel" => 2f,
                _ => 1f
            };
            HelveAxeDamage = Attributes?["HelveAxeDamage"].AsFloat(defaultDamage) ?? defaultDamage;
        }
    }
}
