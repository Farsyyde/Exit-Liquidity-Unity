// Exit Liquidity v2 — Unity layer.
// Palette from the web game: felt greens, cream text, terminal accents.
using UnityEngine;

namespace ExitLiquidity.Unity
{
    public static class Palette
    {
        public static readonly Color Felt = Hex("16332f");
        public static readonly Color Felt2 = Hex("0e2220");
        public static readonly Color Panel = Hex("1f2636");
        public static readonly Color PanelEdge = Hex("3a4662");
        public static readonly Color Cream = Hex("efe6cf");
        public static readonly Color Ink = Hex("141821");
        public static readonly Color Up = Hex("4bc292");
        public static readonly Color Down = Hex("fe5f55");
        public static readonly Color Gold = Hex("f5b83d");
        public static readonly Color Blue = Hex("3aa0ff");
        public static readonly Color Curse = Hex("b06cff");
        public static readonly Color Dim = Hex("8a94ad");

        // Modal overlays (title / intro / intermission / end): darker than the
        // felt background, near-opaque, so the overlay reads as owning the screen.
        public static readonly Color Overlay = HexA("0a1210", 0.94f);

        public static Color Hex(string hex)
        {
            Color c;
            if (ColorUtility.TryParseHtmlString("#" + hex, out c)) return c;
            return Color.white;
        }

        public static Color HexA(string hex, float alpha)
        {
            var c = Hex(hex);
            c.a = alpha;
            return c;
        }
    }
}
