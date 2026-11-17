// Exit Liquidity v2 — pure core (no UnityEngine dependency).
// Run state (bankroll, streak, indicators, credits) and the trading formulas.
using System.Collections.Generic;

namespace ExitLiquidity.Core
{
    public struct PositionSnapshot
    {
        public double Cash;
        public double Debt;
        public int Streak;
        public bool Martin;
    }

    public sealed class Position
    {
        public int Dir;              // +1 long, -1 short
        public double Basis;         // cash committed at open (before fee)
        public double Margin;        // Basis minus open fee
        public double Entry;
        public int Lev;
        public int OpenedTick;
        public double Worst;         // worst (value/margin - 1) seen while open
        public bool Snipe;           // opened 6% under the 20-candle average
        public bool Whale;           // opened within 2s of a pump headline
        public PositionSnapshot Snap;
    }

    public struct LogEntry
    {
        public int Layer;
        public int Tick;
        public string Code;
    }

    public sealed class RunState
    {
        public int LevelIndex;
        public double Bank = 100;
        public int Credits;
        public HashSet<string> Indicators = new HashSet<string>();
        public string[] Consumables = new string[2];
        // Carry-over: the one indicator kept from the previous run (v2 rename of
        // the web game's "mint"). Persists for the next 3 runs. Steam wording:
        // "KEPT", never "mint"/"NFT".
        public string KeptIndicator;
        public int KeptRunsLeft;
        public int Streak;
        public uint Seed;
        public SeededRandom Rng;
        public SeededRandom ShopRng;
        public int Trades;
        public double Best;
        public double BagMult;
        public double WhaleMult;
        public bool Martin;
        public List<LogEntry> Log = new List<LogEntry>();

        public bool Has(string id)
        {
            return Indicators.Contains(id) || KeptIndicator == id;
        }

        public static RunState NewRun(uint seed)
        {
            return new RunState
            {
                LevelIndex = 0,
                Bank = 100,
                Seed = seed,
                Rng = new SeededRandom(seed),
                ShopRng = new SeededRandom(unchecked(seed ^ 0x9E3779B9u)),
            };
        }
    }

    // Pure trading formulas, shared by classic and (later) perps.
    public static class TradingEngine
    {
        public const double BaseFeeRate = 0.005;

        public static double FeeRate(RunState run)
        {
            return run.Has("mev") ? 0 : BaseFeeRate;
        }

        public static int LeverageNow(RunState run)
        {
            return (run.Has("lev2") ? 2 : 1) * (run.Has("lev5") ? 5 : 1);
        }

        public static double PositionValue(Position p, double price)
        {
            double v = p.Margin * (1 + p.Lev * p.Dir * (price / p.Entry - 1));
            return v > 0 ? v : 0;
        }

        public static double StreakMultiplier(RunState run)
        {
            return 1 + run.Streak * (run.Has("compound") ? 0.2 : 0.1);
        }
    }
}
