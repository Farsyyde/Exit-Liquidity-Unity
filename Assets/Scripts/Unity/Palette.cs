// Exit Liquidity v2 — Unity layer.
// Design-system palette (super-premium brief, Dec 4): dark green-black
// background, green = up / profit, red = down / loss, gold = KEPT carry-over
// and premium accents only, eggshell = primary text, muted gray-green =
// secondary text. No other hues: every surface is a shade of the felt green.
using UnityEngine;

namespace ExitLiquidity.Unity
{
    public static class Palette
    {
        // Surfaces, darkest to lightest. All share the felt-green hue.
        public static readonly Color Felt2 = Hex("0e2220");     // page background, recessed rows
        public static readonly Color Panel = Hex("132b28");     // raised panels (chart, news, score row)
        public static readonly Color Felt = Hex("16332f");      // top bar
        public static readonly Color PanelEdge = Hex("2b4842"); // quiet buttons, disabled fills, hairlines

        // Modal overlays (title / intro / intermission / end): darker than the
        // felt background, near-opaque, so the overlay reads as owning the screen.
        public static readonly Color Overlay = HexA("0a1210", 0.94f);

        // Text
        public static readonly Color Cream = Hex("efe6cf");     // primary text (eggshell)
        public static readonly Color Dim = Hex("8ea398");       // secondary text (muted gray-green)
        public static readonly Color Ink = Hex("0b1a18");       // text on bright buttons

        // Signal colors
        public static readonly Color Up = Hex("4bc292");
        public static readonly Color Down = Hex("fe5f55");
        public static readonly Color Gold = Hex("f5b83d");

        // Kept so existing call sites compile; mapped onto the brief's palette
        // instead of introducing blue / purple.
        public static readonly Color Blue = Cream;  // was 3aa0ff, used by the SNIPED pop
        public static readonly Color Curse = Down;  // was b06cff, currently unused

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
