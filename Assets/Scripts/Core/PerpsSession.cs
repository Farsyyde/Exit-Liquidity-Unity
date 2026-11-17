// Exit Liquidity v2 — pure core (no UnityEngine dependency).
// Perps mode: LONG/SHORT leveraged trading over the same 8 layers, 45s clock,
// 0.5% fee per side. Ported from the web game; every rule is traceable to
// index (1).html (perps section). The classic session's formulas are shared
// via TradingEngine; the perps-only rules live here.
//
// Liquidation: the price where the position has lost 80% of its margin.
// The player keeps the other 20%. HARDCORE ends the whole run on a
// liquidation; STANDARD ends just that layer and carries what is left.
// Funding: while a position is open, one side pays 0.1% of margin every
// 5 seconds (50 ticks). Price above the 20-candle average: longs pay.
// Price below it: shorts pay.
//
// Differences from classic, all from the web game:
//  - short is always unlocked (no 'short' indicator needed in perps);
//  - no streak multiplier, no indicators, no shop: closes pay net only;
//  - no classic wipe at value <= 0 and no stop loss; liquidation is the
//    only forced exit, plus the clock and the equity floor;
//  - the clock running out ends the layer as a loss even if the bank is
//    above target: only LOCK IN clears a layer.
//
// Security: leverage is validated to 2/5/10, direction to +/-1, and the
// market price is checked finite every tick. Results are client-side and
// never authoritative (see RunReceipt); the Unity layer must not trust a
// perps bankroll or liquidation count for rewards or leaderboards without
// a server-side replay.
using System;

namespace ExitLiquidity.Core
{
    public enum LiquidationRule { Hardcore, Standard }

    public sealed class PerpsLayerEvent
    {
        public int LayerIndex;   // index just ended
        public bool Won;
        public string Reason;    // raw reason: "liquidated" or null (timeout / equity floor)
    }

    public sealed class PerpsRunEndedEvent
    {
        public bool Won;
        public string Reason;    // "liquidated" | "target" | null when won
        public int LayersCleared;
        public double Bank;
        public int Trades;
        public double Best;
        public int Liquidations;
        public uint Seed;
    }

    public sealed class PerpsSession
    {
        public const int FundingTicks = 50;          // 5 seconds at 100ms/tick
        public const double FundingRate = 0.001;     // 0.1% of margin
        public const double LiquidationLoss = 0.8;   // liq at 80% of margin lost

        public RunState Run;
        public LevelSession Level;
        public MarketSim Market;
        public int Leverage;                         // validated: 2, 5, 10
        public LiquidationRule Rule;
        public int LayersCleared;
        public int Trades;
        public double Best;
        public int Liquidations;
        public SessionMode Mode = SessionMode.Paused;
        public bool Won;
        public string EndReason;                     // "liquidated" | "target" | null

        public int LevelTicks { get { return Market.T - Level.StartTick; } }
        public int TicksLeft { get { return Level.DurationTicks - LevelTicks; } }

        public event Action<HeadlineEvent> OnHeadline;
        public event Action<PopEvent> OnPop;
        public event Action<PerpsLayerEvent> OnLayerEnded;
        public event Action<PerpsRunEndedEvent> OnRunEnded;

        // Liquidation price: entry * (1 - dir * 0.8 / lev). 2x long: entry x0.60.
        // 5x long: x0.84. 10x long: x0.92. Mirrored for shorts.
        public static double LiquidationPrice(Position x)
        {
            Guard.NotNull(x, "position");
            Guard.Finite(x.Entry, "position.Entry");
            if (x.Dir != 1 && x.Dir != -1) throw new ArgumentException("Position direction must be +1 or -1.");
            if (x.Lev <= 0) throw new ArgumentException("Position leverage must be > 0.");
            return x.Entry * (1 - x.Dir * LiquidationLoss / x.Lev);
        }

        public static bool LiquidationHit(Position x, double price)
        {
            Guard.Finite(price, "price");
            double liq = LiquidationPrice(x);
            return x.Dir == 1 ? price <= liq : price >= liq;
        }

        // Funding delta for one 5s tick. hot = price above the 20-candle average.
        public static double FundingDelta(Position x, bool priceAboveFair)
        {
            Guard.NotNull(x, "position");
            Guard.Finite(x.Margin, "position.Margin");
            if (x.Dir != 1 && x.Dir != -1) throw new ArgumentException("Position direction must be +1 or -1.");
            double d = x.Margin * FundingRate;
            bool longPays = priceAboveFair;
            if (x.Dir == 1) return longPays ? -d : d;
            return longPays ? d : -d;
        }

        public void StartRun(uint seed, int leverage, LiquidationRule rule)
        {
            Guard.InSet(leverage, "leverage", 2, 5, 10);
            Guard.DefinedEnum(rule, "rule");
            Leverage = leverage;
            Rule = rule;
            Run = RunState.NewRun(seed);
            Run.LevelIndex = 0;
            LayersCleared = 0;
            Trades = 0;
            Best = 0;
            Liquidations = 0;
            Won = false;
            EndReason = null;
            Mode = SessionMode.Paused;
            PrepLevel();
        }

        public void BeginLevel()
        {
            if (Mode == SessionMode.Paused) Mode = SessionMode.Playing;
        }

        // Called from the layer-cleared / liquidation-advance intermission.
        public void AdvanceToNextLevel()
        {
            Mode = SessionMode.Paused;
            PrepLevel();
        }

        // Level setup. Must stay in lock-step with GameSession.PrepLevel
        // (live run) and prepLevel() in the web game. Perps runs carry no
        // indicators, so the sticky/airdrop/devwallet/time branches are dead
        // here; the math below is the no-indicator path of both.
        public void PrepLevel()
        {
            var L = GameData.Levels[Run.LevelIndex];
            Guard.LevelDefSane(L, "level");
            double before = Run.Bank;
            Guard.Finite(before, "Run.Bank");
            Market = MarketSim.Create(L, Run.Rng);
            Level = new LevelSession
            {
                Def = L,
                Start = Run.Bank,
                Target = before * (1 + L.Gain),
                Cash = Run.Bank,
                Debt = 0,
                DurationTicks = GameSession.BaseDurationTicks,
                CopiumAvailable = false,
                Drop = 0,
                Loan = 0,
                PumpTick = -999,
            };
            for (int k = 0; k < GameSession.WarmupCandles * GameSession.TicksPerCandle; k++)
            {
                Market.Step(0, 12);
                Level.PushTick(Market.Price, Market.FairValue);
            }
            Market.NextEventTick = Market.T + 12;
            Level.StartTick = Market.T;
            Level.High = Market.Price;
        }

        public void Tick()
        {
            if (Mode != SessionMode.Playing) return;

            var fresh = Market.Step(Level.Pos != null ? Level.Pos.Dir : 0, 12);
            Level.PushTick(Market.Price, Market.FairValue);
            if (Market.Price > Level.High) Level.High = Market.Price;
            Guard.Finite(Market.Price, "Market.Price");

            if (fresh != null)
            {
                if (fresh.Type == MarketEventType.Pump) Level.PumpTick = Market.T;
                string text = GameData.HeadlineText(fresh.Type.ToString().ToLowerInvariant(), fresh.Variant, Level.Def.Ticker);
                Level.Feed.Insert(0, new FeedItem { Text = text, Fake = fresh.Fake, Mine = false });
                if (Level.Feed.Count > 2) Level.Feed.RemoveAt(2);
                if (OnHeadline != null) OnHeadline(new HeadlineEvent { Text = text, Fake = fresh.Fake });
            }

            var x = Level.Pos;
            if (x != null)
            {
                if (Market.T % FundingTicks == 0)
                {
                    x.Margin += FundingDelta(x, Market.Price > Level.MovingAverage20(Market.Price));
                    Guard.Finite(x.Margin, "Position.Margin");
                    if (x.Margin <= 0) { Liquidate(); return; }
                }
                if (LiquidationHit(x, Market.Price)) { Liquidate(); return; }
            }

            double eq = Level.Equity(Market.Price);
            Guard.Finite(eq, "equity");
            if (eq <= 0) { EndLayer(false, null); return; }
            if (TicksLeft <= 0) EndLayer(false, null);
        }

        public bool OpenPosition(int dir)
        {
            if (dir != 1 && dir != -1) throw new ArgumentException("Direction must be +1 (long) or -1 (short).");
            if (Mode != SessionMode.Playing) return false;
            if (Level.Pos != null || Level.Cash <= 0) return false;
            // Perps: short is always unlocked, no 'short' indicator needed.

            double fee = Level.Cash * TradingEngine.FeeRate(Run);
            var pos = new Position
            {
                Dir = dir,
                Basis = Level.Cash,
                Margin = Level.Cash - fee,
                Entry = Market.Price,
                Lev = Leverage,
                OpenedTick = Market.T,
                Worst = 0,
                Snap = new PositionSnapshot { Cash = Level.Cash, Debt = Level.Debt, Streak = Run.Streak, Martin = Run.Martin },
                Snipe = false,
                // Whale flag is tracked by the web game (open within 2s of a pump
                // headline) but has no effect in perps: closes pay net only.
                Whale = dir == 1 && Market.T - Level.PumpTick <= 20,
            };
            Level.Pos = pos;
            Level.Cash = 0;
            Run.Log.Add(new LogEntry { Layer = Run.LevelIndex, Tick = LevelTicks, Code = dir == 1 ? "O+" : "O-" });
            return true;
        }

        // Perps close: net only, no streak multiplier, no indicator bonuses.
        public CloseResult ClosePosition(string why)
        {
            var x = Level.Pos;
            if (x == null) return null;
            double fee = TradingEngine.FeeRate(Run);
            double net = TradingEngine.PositionValue(x, Market.Price) * (1 - fee);
            double profit = net - x.Basis;
            Level.Cash += net;
            Level.Pos = null;
            Level.LastSnap = x.Snap;
            Trades++;
            if (profit > 0 && profit > Best) Best = profit;
            if (OnPop != null) OnPop(new PopEvent
            {
                Title = (profit > 0 ? "+" : "-") + Money.Format(Math.Abs(profit)).Substring(1),
                Sub = why ?? "",
                Kind = profit > 0 ? "up" : "down",
            });
            return new CloseResult { Profit = profit, Added = 0, Multiplier = 1, WasWin = profit > 0 };
        }

        public void ManualClose()
        {
            Run.Log.Add(new LogEntry { Layer = Run.LevelIndex, Tick = LevelTicks, Code = "X" });
            ClosePosition(null);
        }

        public void PressBuy()
        {
            if (Mode != SessionMode.Playing) return;
            if (Level.Pos != null) { if (Level.Pos.Dir == -1) ManualClose(); }
            else OpenPosition(1);
        }

        public void PressSell()
        {
            if (Mode != SessionMode.Playing) return;
            if (Level.Pos != null) { if (Level.Pos.Dir == 1) ManualClose(); }
            else OpenPosition(-1);
        }

        public bool CanLockIn()
        {
            return Mode == SessionMode.Playing && Level.Pos == null && Level.Cash - Level.Debt >= Level.Target;
        }

        public void PressLock()
        {
            if (!CanLockIn()) return;
            Run.Log.Add(new LogEntry { Layer = Run.LevelIndex, Tick = LevelTicks, Code = "L" });
            EndLayer(true, null);
        }

        public void Liquidate()
        {
            var x = Level.Pos;
            if (x == null) return;
            double keep = Math.Max(0, TradingEngine.PositionValue(x, Market.Price) * (1 - TradingEngine.FeeRate(Run)));
            Guard.Finite(keep, "liquidation keep");
            Level.Cash += keep;
            Level.Pos = null;
            Liquidations++;
            Run.Trades++;
            if (OnPop != null) OnPop(new PopEvent { Title = "LIQUIDATED", Sub = "kept " + Money.Format(keep) + " of margin", Kind = "down" });
            EndLayer(false, "liquidated");
        }

        public void EndLayer(bool won, string reason)
        {
            if (Level.Done) return;
            Level.Done = true;
            if (OnLayerEnded != null) OnLayerEnded(new PerpsLayerEvent { LayerIndex = Run.LevelIndex, Won = won, Reason = reason });
            if (Level.Pos != null) ClosePosition("time up");
            double bank = Math.Max(0, Level.Cash - Level.Debt);
            Guard.Finite(bank, "PerpsSession.bank");
            Mode = SessionMode.Paused;

            if (won)
            {
                Run.Bank = bank;
                LayersCleared++;
                if (Run.LevelIndex >= GameData.Levels.Count - 1)
                {
                    EndRun(true, null);
                }
                else
                {
                    Run.LevelIndex++;
                    // The UI intermission calls AdvanceToNextLevel() to prep it.
                }
            }
            else
            {
                Run.Bank = bank;
                if (reason == "liquidated" && Rule == LiquidationRule.Standard && Run.LevelIndex < GameData.Levels.Count - 1)
                {
                    Run.LevelIndex++;
                    // The UI intermission calls AdvanceToNextLevel() to prep it.
                }
                else EndRun(false, reason ?? "target");
            }
        }

        public void EndRun(bool won, string reason)
        {
            Mode = SessionMode.Ended;
            Won = won;
            EndReason = reason;
            if (OnRunEnded != null) OnRunEnded(new PerpsRunEndedEvent
            {
                Won = won,
                Reason = reason,
                LayersCleared = LayersCleared,
                Bank = Run.Bank,
                Trades = Trades,
                Best = Best,
                Liquidations = Liquidations,
                Seed = Run.Seed,
            });
        }

        public void QuitToTitle()
        {
            Run = RunState.NewRun(GameSession.NewSeed());
            Mode = SessionMode.Paused;
            PrepLevel();
        }
    }
}
