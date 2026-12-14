using UnityEngine;

namespace RoadforHead.Core
{
    /// <summary>
    /// Scene-resident binder attached to HitStopManager that injects the 64-PPU HD VFX sprites,
    /// Dead Cells '!' telegraph alert, blazing slash smears, and Shovel Knight treasure gem sprites at Awake.
    /// </summary>
    public class VfxAssetBinder : MonoBehaviour
    {
        public Sprite sparkSprite;
        public Sprite smokeSprite;
        public Sprite ringSprite;
        public Sprite exclaimSprite;
        public Sprite gemAmberSprite;
        public Sprite gemRubySprite;
        public Sprite gemSapphireSprite;
        public Sprite slashVfx0;
        public Sprite slashVfx1;
        public Sprite slashVfx2;
        public Sprite lanceVfx;

        private void Awake()
        {
            PixelVFX.ConfigureSprites(sparkSprite, smokeSprite, ringSprite);
            if (exclaimSprite != null) CombatFeel.ConfigureExclaimSprite(exclaimSprite);
            CombatFeel.ConfigureCombatSprites(gemAmberSprite, gemRubySprite, gemSapphireSprite,
                slashVfx0, slashVfx1, slashVfx2, lanceVfx);
        }
    }
}
