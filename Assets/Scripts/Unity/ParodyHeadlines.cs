// Exit Liquidity v2: Unity layer.
// Parody headline pack (HANDOFF, Dec 16 addendum). Fake names only, parody
// not defamation; the captor wrote half of them.
//
// Display only. The Core still decides every headline (type, timing, fake or
// real) and still moves the chart exactly as before; this only swaps the
// words the news card shows. Pump and dump headlines are re-voiced from the
// pack below. Dip, spike and rug headlines keep the Core's wording, because
// their wording is the tell ("nothing changed", "it will fade", "WARNING")
// the player reads to survive.
//
// The Core's headline templates live in Core/LevelData.cs; to keep Core
// untouched, a Core line is recognised by matching it against those
// templates with the level ticker filled in.
using ExitLiquidity.Core;

namespace ExitLiquidity.Unity
{
    public static class ParodyHeadlines
    {
        public static readonly string[] Pump =
        {
            "CEO spotted buying his own memecoin with the company card",
            "Chip giant earnings leak: three GPUs in a trench coat",
            "Influencer launches $TRUSTME, deletes account, launches $TRUSTME2",
            "Celebrity tweets ticker by accident, devs call it a partnership",
            "Exchange lists coin, founder immediately sells, calls it liquidity",
            "AI agent makes $1M trading, turns out it was the dev's cousin",
            "ETF approved for a coin that does not exist yet",
            "Whale buys dip, posts screenshot, sells into your buy",
        };

        public static readonly string[] Dump =
        {
            "Dev wallet moves funds to exchange, community calls it bullish",
            "Audit firm confirms contract is, quote, probably fine",
            "Founder doxxed as three teenagers and a VPN",
            "Roadmap update: same roadmap, new font",
            "Partnership announced with company that closed in 2022",
            "Liquidity lock expires, dev says trust me bro",
            "Influencer deletes sponsored post, keeps the bag",
            "Treasury spent on marketing, marketing was one tweet",
        };

        // Rotates through each list so a run shows all eight before any repeat.
        private static int _pump, _dump;

        public static string Rewrite(string coreText, string ticker)
        {
            if (string.IsNullOrEmpty(coreText) || string.IsNullOrEmpty(ticker)) return coreText;
            if (Matches("pump", coreText, ticker)) return Pump[_pump++ % Pump.Length];
            if (Matches("dump", coreText, ticker)) return Dump[_dump++ % Dump.Length];
            return coreText;
        }

        private static bool Matches(string type, string text, string ticker)
        {
            string[] templates;
            if (!GameData.Headlines.TryGetValue(type, out templates)) return false;
            foreach (var t in templates)
                if (t.Replace("{T}", ticker) == text) return true;
            return false;
        }
    }
}
