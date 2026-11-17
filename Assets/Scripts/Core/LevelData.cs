// Exit Liquidity v2 — pure core (no UnityEngine dependency).
// Game data tables ported from the web game: LEVELS, HEAD (headlines), INDS, CONS.
// Layer display names and the Operator framing are v2 additions (see rebuild plan).
using System.Collections.Generic;

namespace ExitLiquidity.Core
{
    public sealed class LevelDef
    {
        public int Index;          // 0..7, run order (level 8 is index 0)
        public string Ticker;
        public string DisplayName; // v2: story name for the layer
        public double Gain;        // target = bank * (1 + gain)
        public double Volatility;
        public double FakeChance;  // probability a headline is planted
        public bool HasRug;
        public bool HasHunter;     // final layer: the Market Maker hunts your position
        public double GapMin;      // event spacing, ticks
        public double GapVar;
        public string Lore;
        public int DisplayNumber { get { return 8 - Index; } }
    }

    public sealed class IndicatorDef
    {
        public string Id;
        public string Glyph;
        public string Name;
        public int Cost;           // alpha credits
        public bool Cursed;        // powerful but with a downside
        public string Description;
    }

    public sealed class ConsumableDef
    {
        public string Id;
        public string Glyph;
        public string Name;
        public int Cost;
        public string Description;
    }

    public static class GameData
    {
        public static readonly List<LevelDef> Levels = new List<LevelDef>
        {
            new LevelDef { Index = 0, Ticker = "$WAGMI", DisplayName = "THE BOTTOM", Gain = 0.25, Volatility = 1.0, FakeChance = 0.12, GapMin = 30, GapVar = 35,
                Lore = "Launched four minutes ago by a dev whose profile picture is a stock photo of a handshake. The roadmap is one PNG of a rocket. Liquidity is thin. Vibes are immaculate." },
            new LevelDef { Index = 1, Ticker = "$COPE", DisplayName = "THE BAGHOLDERS' FLOOR", Gain = 0.40, Volatility = 1.1, FakeChance = 0.15, GapMin = 30, GapVar = 35,
                Lore = "A token for people who bought the last token. The whitepaper is one sentence: \"It is coming back.\" The Telegram has 9,000 members. 8,994 are bots saying gm." },
            new LevelDef { Index = 2, Ticker = "$RUGDAO", DisplayName = "THE CARPET DISTRICT", Gain = 0.55, Volatility = 1.2, FakeChance = 0.15, HasRug = true, GapMin = 30, GapVar = 32,
                Lore = "A decentralized community of carpet enthusiasts. The dev promises the liquidity is locked. He will not say where. He will not say with what." },
            new LevelDef { Index = 3, Ticker = "$HOPIUM", DisplayName = "THE ECHO CHAMBER", Gain = 0.75, Volatility = 1.3, FakeChance = 0.33, GapMin = 28, GapVar = 30,
                Lore = "Endorsed by an influencer who was paid in $HOPIUM to say he was not paid. Every headline is \"huge if true.\" About two in three are true." },
            new LevelDef { Index = 4, Ticker = "$GRANDMA", DisplayName = "THE ACCIDENT", Gain = 1.00, Volatility = 1.4, FakeChance = 0.15, HasRug = true, GapMin = 28, GapVar = 30,
                Lore = "Somebody's grandmother tweeted the ticker by accident while searching for a casserole recipe. It now has a $40M market cap. She has not been told." },
            new LevelDef { Index = 5, Ticker = "$SOURCE", DisplayName = "TRUST ME BRO", Gain = 1.25, Volatility = 1.5, FakeChance = 0.45, GapMin = 26, GapVar = 28,
                Lore = "\"Trust me bro\" as a financial instrument. Half the news is invented by a guy named Kyle. Kyle is also the top holder." },
            new LevelDef { Index = 6, Ticker = "$LASTONE", DisplayName = "THE LAST COIN", Gain = 1.50, Volatility = 1.6, FakeChance = 0.20, HasRug = true, GapMin = 22, GapVar = 24,
                Lore = "The dev swears this is his last coin. It is his fourth last coin this week. His bags are packed. So is his actual bag." },
            new LevelDef { Index = 7, Ticker = "$REAL", DisplayName = "THE MARKET MAKER", Gain = 2.00, Volatility = 1.7, FakeChance = 0.20, HasHunter = true, GapMin = 24, GapVar = 26,
                Lore = "The final coin. No dev, no history, and exactly one other trader: the Market Maker. He can see your position. He does not like your position." },
        };

        // Headline templates by event type. {T} is replaced with the level ticker.
        public static readonly Dictionary<string, string[]> Headlines = new Dictionary<string, string[]>
        {
            { "pump", new[] { "Whale wallet is loading up on {T}", "Big streamer just said {T} on air", "{T} trending #1, buyers piling in", "Exchange listing rumor for {T}" } },
            { "dump", new[] { "Dev wallet is moving {T} to an exchange", "Top holder is unloading {T}", "Influencer deleted every {T} post", "Team tokens for {T} just unlocked" } },
            { "dip", new[] { "Fat finger sell on {T}, bids stacked below", "Leverage flush on {T}, nothing changed", "Panic seller dumping {T} into thick bids" } },
            { "spike", new[] { "Short squeeze on {T}, no real buyers", "Bot glitch is spiking {T}, it will fade", "One guy market bought {T} by mistake" } },
            { "rug", new[] { "WARNING: {T} liquidity lock just expired", "WARNING: dev is pulling {T} liquidity" } },
        };

        public static string HeadlineText(string type, int variant, string ticker)
        {
            var arr = Headlines[type];
            return arr[variant % arr.Length].Replace("{T}", ticker);
        }

        // Indicators (shop stock for Phase 1; the core math already honors all of them).
        public static readonly List<IndicatorDef> Indicators = new List<IndicatorDef>
        {
            new IndicatorDef { Id = "diamond", Glyph = "◆", Name = "Diamond Hands", Cost = 4, Description = "+0.05 mult per second you hold a winning trade (max +1.0)." },
            new IndicatorDef { Id = "paper", Glyph = "≈", Name = "Paper Hands", Cost = 3, Description = "Winning trades closed within 3 seconds get +0.5 mult." },
            new IndicatorDef { Id = "vwap", Glyph = "~", Name = "Fair Value", Cost = 3, Description = "Draws the true value line. Moves away from it snap back." },
            new IndicatorDef { Id = "insider", Glyph = "◉", Name = "Insider", Cost = 5, Description = "Headlines land twice as early and fake ones get flagged." },
            new IndicatorDef { Id = "stop", Glyph = "✖", Name = "Stop Loss", Cost = 3, Description = "Auto-closes any trade that drops 12% against you." },
            new IndicatorDef { Id = "lev2", Glyph = "×2", Name = "2x Lever", Cost = 4, Description = "Every trade wins or loses double." },
            new IndicatorDef { Id = "lev5", Glyph = "×5", Name = "5x Degen", Cost = 7, Description = "Every trade wins or loses 5x. A 20% move against you wipes it." },
            new IndicatorDef { Id = "short", Glyph = "▼", Name = "Short Seller", Cost = 5, Description = "Unlocks SHORT so you profit when the chart falls." },
            new IndicatorDef { Id = "mev", Glyph = "☂", Name = "MEV Shield", Cost = 3, Description = "Trading fees drop from 0.5% to zero." },
            new IndicatorDef { Id = "copium", Glyph = "☁", Name = "Copium Tank", Cost = 3, Description = "Your first losing trade each level keeps your streak." },
            new IndicatorDef { Id = "sniper", Glyph = "✚", Name = "Dip Sniper", Cost = 4, Description = "Buys made 6% under the average price get +0.75 mult." },
            new IndicatorDef { Id = "top", Glyph = "▲", Name = "Top Ticker", Cost = 4, Description = "Selling within 3% of the level high gives +1.0 mult." },
            new IndicatorDef { Id = "time", Glyph = "∞", Name = "Time Dilation", Cost = 4, Description = "+12 seconds on every level." },
            new IndicatorDef { Id = "airdrop", Glyph = "✦", Name = "Airdrop Farmer", Cost = 4, Description = "Start every level with a free 8% on your bankroll." },
            new IndicatorDef { Id = "compound", Glyph = "★", Name = "Compounder", Cost = 5, Description = "Each streak win adds +0.2 mult, up from +0.1." },
            new IndicatorDef { Id = "bag", Glyph = "$", Name = "Bag Holder", Cost = 5, Description = "Grows +0.1 mult forever each time a trade goes 15% red and still closes green." },
            new IndicatorDef { Id = "whale", Glyph = "◎", Name = "Whale Watcher", Cost = 5, Description = "Grows +0.15 mult forever each time you buy within 2s of a pump headline and close green." },
            new IndicatorDef { Id = "tax", Glyph = "%", Name = "Tax Harvest", Cost = 3, Description = "Losing trades pay 1 alpha each, up to 2 per level." },
            new IndicatorDef { Id = "martin", Glyph = "±", Name = "Martingale", Cost = 4, Description = "After a losing trade, your next win gets double mult." },
            new IndicatorDef { Id = "funding", Glyph = "÷", Name = "Funding Rate", Cost = 4, Description = "Shorts earn 0.4% per second held. Longs pay 0.2%." },
            new IndicatorDef { Id = "devwallet", Glyph = "♛", Name = "Dev Wallet", Cost = 6, Cursed = true, Description = "Trade double your bankroll on loan every level. Targets are 50% harder." },
            new IndicatorDef { Id = "sticky", Glyph = "#", Name = "Sticky Note Seed", Cost = 5, Cursed = true, Description = "+2 indicator slots. Each level, 10% chance one indicator gets drained." },
            new IndicatorDef { Id = "ape", Glyph = "!!", Name = "Ape Mode", Cost = 6, Cursed = true, Description = "+2.0 mult on every win. You cannot close a trade for 2 seconds after opening it." },
        };

        public static readonly List<ConsumableDef> Consumables = new List<ConsumableDef>
        {
            new ConsumableDef { Id = "inject", Glyph = "+$", Name = "Liquidity Injection", Cost = 2, Description = "Borrow 50% of your starting bankroll. It adds to your open trade at the current price, or to cash if flat. Repaid at level end." },
            new ConsumableDef { Id = "shill", Glyph = "♪", Name = "Paid Shill", Cost = 2, Description = "Trigger a pump on demand, half a second after you tap." },
            new ConsumableDef { Id = "fud", Glyph = "!?", Name = "FUD Post", Cost = 2, Description = "Trigger a sharp dip that bounces back. Buy your own dip." },
            new ConsumableDef { Id = "breaker", Glyph = "■", Name = "Circuit Breaker", Cost = 2, Description = "Cancel every move that is pending or in progress, rugs included." },
            new ConsumableDef { Id = "reorg", Glyph = "↺", Name = "Reorg", Cost = 2, Description = "Undo your last closed trade as if it never happened." },
        };

        public static IndicatorDef FindIndicator(string id)
        {
            foreach (var d in Indicators) if (d.Id == id) return d;
            return null;
        }

        public static ConsumableDef FindConsumable(string id)
        {
            foreach (var d in Consumables) if (d.Id == id) return d;
            return null;
        }
    }
}
