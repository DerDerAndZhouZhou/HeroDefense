using UnityEngine;

namespace GuardBridge.Runtime
{
    [CreateAssetMenu(
        fileName = "GuardBridgeArtCatalog",
        menuName = "Guard Bridge/Art Catalog")]
    public sealed class GuardBridgeArtCatalog : ScriptableObject
    {
        public Sprite PlayerBack;
        public Sprite CloudFeatherCarrier;
        public Sprite Gem;
        public Sprite Rock;
        public Sprite[] EnemyArchetypes;
        public Sprite Boss;

        public Color DeepIndigo = new Color(0.086f, 0.145f, 0.243f, 1f);
        public Color Jade = new Color(0.286f, 0.718f, 0.651f, 1f);
        public Color Ochre = new Color(0.659f, 0.435f, 0.271f, 1f);
        public Color Cinnabar = new Color(0.839f, 0.314f, 0.247f, 1f);
        public Color MineralGold = new Color(0.953f, 0.776f, 0.357f, 1f);
    }
}

