// Exit Liquidity v2 — pure core (no UnityEngine dependency).
// Classic-mode session: level setup, 100ms tick, trading, lock-in, layer flow.
// Ported from the web game; every rule is traceable to index (1).html.
// Perps and prediction live in PerpsSession.cs / PredictionSession.cs (Phase 1).
using System;
using System.Collections.Generic;

namespace ExitLiquidity.Core
{
    public enum SessionMode { Attract, Playing, Paused, Ended }

    public sealed class Candle
    {
        public double O, H, L, C, F; // open, high, low, close, fair value
        public int N;                 // ticks folded into this candle
    }

    public sealed class FeedItem
    {
        public string Text;
        public bool Fake;
        public bool Mine;
    }

    public sealed class LevelSession
    {
        public LevelDef Def;
        public double Start;       // bankroll at level start (after airdrop)
        public double Target;      // Start-bank-before-drop * (1 + gain)
        public double Cash;
        public double Debt;
        public Position Pos;
        public int DurationTicks;  // 450 (45s) + 120 with Time Dilation
        public List<Candle> Candles = new List<Candle>();
        public Candle Cur;
        public double? LastPrice;
        public double High;
        public bool CopiumAvailable;
        public List<FeedItem> Feed = new List<FeedItem>();
        public double Drop;
        public double Loan;
        public string Drained;
        public bool Done;
        public int TaxCount;
        public int PumpTick = -999;
        public int StartTick;      // market tick when the level clock starts
        public PositionSnapshot LastSnap;

        public double Equity(double price)
        {
            return Cash + (Pos != null ? TradingEngine.PositionValue(Pos, price) : 0) - Debt;
        }

        public void PushTick(double price, double fair)
        {
            if (Cur == null)
            {
                double o = LastPrice ?? price;
                Cur = new Candle { O = o, H = Math.Max(o, price), L = Math.Min(o, price), C = price, F = fair, N = 0 };
            }
            var c = Cur;
            c.H = Math.Max(c.H, price);
            c.L = Math.Min(c.L, price);
            c.C = price;
            c.F = fair;
            c.N++;
            LastPrice = price;
            if (c.N >= GameSession.TicksPerCandle)
            {
                Candles.Add(c);
                Cur = null;
                if (Candles.Count > 90) Candles.RemoveAt(0);
            }
        }

        public double MovingAverage20(double currentPrice)
        {
            double s = 0;
            int n = 0;
            int start = Math.Max(0, Candles.Count - 20);
            for (int k = start; k < Candles.Count; k++) { s += Candles[k].C; n++; }
            if (Cur != null) { s += Cur.C; n++; }
            return n > 0 ? s / n : currentPrice;
        }
    }

    public sealed class HeadlineEvent
    {
        public string Text;
        public bool Fake;
        public bool Mine;
    }

    public sealed class PopEvent
    {
        public string Title;
        public string Sub;
        public string Kind; // "up" | "down" | "gold" | "blue"
    }

    // One owned indicator that changed the outcome of a closed trade.
    // Mult is the multiplier it added on a win (its payout share is
    // Profit * Mult); 0 for effects that are not a multiplier (stop loss,
    // copium, tax). Grew is set when Bag Holder / Whale Watcher grew on it.
    public sealed class IndicatorFire
    {
        public string Id;
        public double Mult;
        public bool Grew;
    }

    public sealed class CloseResult
    {
        public double Profit;
        public double Added;      // streak/bonus payout on top of profit
        public double Multiplier;
        public List<string> Tags = new List<string>();
        public bool WasWin;
        public string Why;        // "stop loss", "time up" or null for a manual close
        public List<IndicatorFire> Fired = new List<IndicatorFire>(); // report only, never read by the math
    }

    public sealed class LevelClearedEvent
    {
        public int LevelIndex;    // index just cleared
        public double Bank;
        public double Target;
        public int CreditsEarned;
        public bool Locked;
        public int TicksLeft;
    }

    public sealed class RunEndedEvent
    {
        public bool Won;
        public int LayersCleared;
        public double Bank;
        public int Trades;
        public double Best;
        public uint Seed;
    }

    public sealed class GameSession
    {
        public const int TickMs = 100;
        public const int TicksPerCandle = 4;
        public const int WarmupCandles = 52;
        public const int BaseDurationTicks = 450; // 45 seconds

        public RunState Run;
        public LevelSession Level;
        public MarketSim Market;
        public SessionMode Mode = SessionMode.Attract;

        public int LevelTicks { get { return Market.T - Level.StartTick; } }
        public int TicksLeft { get { return Level.DurationTicks - LevelTicks; } }

        public event Action<HeadlineEvent> OnHeadline;
        public event Action<PopEvent> OnPop;
        public event Action<LevelClearedEvent> OnLevelCleared;
        public event Action<RunEndedEvent> OnRunEnded;
        // Every closed trade (manual, stop loss, time up), after the math.
        // Lets the UI show which owned indicators fired; changes nothing.
        public event Action<CloseResult> OnTradeClosed;

        public GameSession(uint seed)
        {
            Run = RunState.NewRun(seed);
        }

        // Title-screen market: ticks the chart behind the title, no trading.
        public void StartAttract()
        {
            Mode = SessionMode.Attract;
            PrepLevel(false);
        }

        // Fresh run. Stops at the layer intro (Paused); call BeginLevel to start the clock.
        public void StartRun()
        {
            Run = RunState.NewRun(NewSeed());
            Run.LevelIndex = 0;
            Mode = SessionMode.Paused;
            PrepLevel(true);
        }

        public void BeginLevel()
        {
            if (Mode == SessionMode.Paused) Mode = SessionMode.Playing;
        }

        // Called from the layer-cleared intermission to prep the next layer.
        public void AdvanceToNextLevel()
        {
            Mode = SessionMode.Paused;
            PrepLevel(true);
        }

        public void PrepLevel(bool live)
        {
            var L = GameData.Levels[Run.LevelIndex];
            double before = Run.Bank;
            double drop = 0, loan = 0, gain = L.Gain;
            string drained = null;

            if (live && Run.Has("sticky"))
            {
                var cands = new List<string>();
                foreach (var id in Run.Indicators) if (id != "sticky") cands.Add(id);
                if (cands.Count > 0 && Run.ShopRng.NextDouble() < 0.10)
                {
                    drained = cands[Run.ShopRng.NextInt(cands.Count)];
                    Run.Indicators.Remove(drained);
                }
            }
            if (live && Run.Has("airdrop")) { drop = Run.Bank * 0.08; Run.Bank += drop; }
            if (live && Run.Has("devwallet")) { loan = Run.Bank; gain *= 1.5; }

            Market = MarketSim.Create(L, Run.Rng);
            Level = new LevelSession
            {
                Def = L,
                Start = Run.Bank,
                Target = before * (1 + gain),
                Cash = Run.Bank + loan,
                Debt = loan,
                DurationTicks = BaseDurationTicks + (live && Run.Has("time") ? 120 : 0),
                CopiumAvailable = Run.Has("copium"),
                Drop = drop,
                Loan = loan,
                Drained = drained,
                PumpTick = -999,
            };
            for (int k = 0; k < WarmupCandles * TicksPerCandle; k++)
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
            if (Mode != SessionMode.Playing && Mode != SessionMode.Attract) return;

            int lead = (Mode == SessionMode.Playing && Run.Has("insider")) ? 24 : 12;
            var fresh = Market.Step(Level.Pos != null ? Level.Pos.Dir : 0, lead);
            Level.PushTick(Market.Price, Market.FairValue);
            if (Market.Price > Level.High) Level.High = Market.Price;

            if (fresh != null)
            {
                if (fresh.Type == MarketEventType.Pump) Level.PumpTick = Market.T;
                string text = GameData.HeadlineText(fresh.Type.ToString().ToLowerInvariant(), fresh.Variant, Level.Def.Ticker);
                Level.Feed.Insert(0, new FeedItem { Text = text, Fake = fresh.Fake, Mine = false });
                if (Level.Feed.Count > 2) Level.Feed.RemoveAt(2);
                if (OnHeadline != null) OnHeadline(new HeadlineEvent { Text = text, Fake = fresh.Fake });
            }

            if (Mode != SessionMode.Playing) return;

            if (Level.Pos != null)
            {
                var x = Level.Pos;
                if (Run.Has("funding")) x.Margin *= x.Dir == -1 ? 1.0004 : 0.9998;
                double v = TradingEngine.PositionValue(x, Market.Price);
                double r = v / x.Margin - 1;
                if (r < x.Worst) x.Worst = r;
                if (v <= 0)
                {
                    Level.Pos = null;
                    Run.Streak = 0;
                    Run.Martin = Run.Has("martin");
                    Run.Trades++;
                    if (OnPop != null) OnPop(new PopEvent { Title = "LIQUIDATED", Sub = "position wiped", Kind = "down" });
                }
                else if (Run.Has("stop") && r <= -0.12)
                {
                    ClosePosition("stop loss");
                }
            }

            int left = TicksLeft;
            double eq = Level.Equity(Market.Price);
            if (eq <= 0 || (Level.Pos == null && eq < 0.5)) { EndLevel(false); return; }
            if (left <= 0) EndLevel(false);
        }

        public bool OpenPosition(int dir)
        {
            if (Mode != SessionMode.Playing) return false;
            if (Level.Pos != null || Level.Cash <= 0) return false;
            if (dir == -1 && !Run.Has("short")) return false;

            double fee = Level.Cash * TradingEngine.FeeRate(Run);
            var pos = new Position
            {
                Dir = dir,
                Basis = Level.Cash,
                Margin = Level.Cash - fee,
                Entry = Market.Price,
                Lev = TradingEngine.LeverageNow(Run),
                OpenedTick = Market.T,
                Worst = 0,
                Snap = new PositionSnapshot { Cash = Level.Cash, Debt = Level.Debt, Streak = Run.Streak, Martin = Run.Martin },
                Snipe = dir == 1 && Run.Has("sniper") && Market.Price <= Level.MovingAverage20(Market.Price) * 0.94,
                Whale = dir == 1 && Market.T - Level.PumpTick <= 20,
            };
            Level.Pos = pos;
            Level.Cash = 0;
            Run.Log.Add(new LogEntry { Layer = Run.LevelIndex, Tick = LevelTicks, Code = dir == 1 ? "O+" : "O-" });
            if (pos.Snipe && OnPop != null) OnPop(new PopEvent { Title = "SNIPED", Sub = "dip entry, +0.75 mult", Kind = "blue" });
            return true;
        }

        public CloseResult ClosePosition(string why)
        {
            var x = Level.Pos;
            if (x == null) return null;
            double fee = TradingEngine.FeeRate(Run);
            double net = TradingEngine.PositionValue(x, Market.Price) * (1 - fee);
            double profit = net - x.Basis;
            double add = 0, mult = 1;
            var tags = new List<string>();
            var fired = new List<IndicatorFire>();

            if (profit > 0)
            {
                mult = TradingEngine.StreakMultiplier(Run);
                if (Run.Has("compound") && Run.Streak > 0) fired.Add(new IndicatorFire { Id = "compound", Mult = Run.Streak * 0.1 });
                double held = (Market.T - x.OpenedTick) / 10.0;
                if (Run.Has("diamond"))
                {
                    double b = Math.Min(1, held * 0.05);
                    if (b >= 0.05) { mult += b; tags.Add("diamond"); fired.Add(new IndicatorFire { Id = "diamond", Mult = b }); }
                }
                if (Run.Has("paper") && held <= 3) { mult += 0.5; tags.Add("paper"); fired.Add(new IndicatorFire { Id = "paper", Mult = 0.5 }); }
                if (x.Snipe) { mult += 0.75; tags.Add("sniped"); fired.Add(new IndicatorFire { Id = "sniper", Mult = 0.75 }); }
                if (Run.Has("top") && x.Dir == 1 && Market.Price >= Level.High * 0.97) { mult += 1; tags.Add("top tick"); fired.Add(new IndicatorFire { Id = "top", Mult = 1 }); }
                if (Run.Has("bag"))
                {
                    bool grew = x.Worst <= -0.15;
                    if (grew) { Run.BagMult += 0.1; tags.Add("bag grew"); }
                    mult += Run.BagMult;
                    if (Run.BagMult > 0) fired.Add(new IndicatorFire { Id = "bag", Mult = Run.BagMult, Grew = grew });
                }
                if (Run.Has("whale"))
                {
                    if (x.Whale) { Run.WhaleMult += 0.15; tags.Add("whale grew"); }
                    mult += Run.WhaleMult;
                    if (Run.WhaleMult > 0) fired.Add(new IndicatorFire { Id = "whale", Mult = Run.WhaleMult, Grew = x.Whale });
                }
                if (Run.Has("ape")) { mult += 2; tags.Add("ape"); fired.Add(new IndicatorFire { Id = "ape", Mult = 2 }); }
                if (Run.Martin)
                {
                    if (Run.Has("martin")) { fired.Add(new IndicatorFire { Id = "martin", Mult = mult }); mult *= 2; tags.Add("martingale"); }
                    Run.Martin = false;
                }
                add = profit * (mult - 1);
                if (profit >= x.Basis * 0.02) Run.Streak++;
                double total = profit + add;
                if (total > Run.Best) Run.Best = total;
                if (OnPop != null) OnPop(new PopEvent
                {
                    Title = "+" + Money.Format(total).Substring(1),
                    Sub = (mult > 1.001 ? "x" + mult.ToString("0.00") + " " : "") + string.Join(" + ", tags.ToArray()),
                    Kind = "up",
                });
            }
            else
            {
                var notes = new List<string>();
                if (!string.IsNullOrEmpty(why)) notes.Add(why);
                if (why == "stop loss") fired.Add(new IndicatorFire { Id = "stop" });
                if (Level.CopiumAvailable && Run.Streak > 0) { Level.CopiumAvailable = false; notes.Add("copium saved streak"); fired.Add(new IndicatorFire { Id = "copium" }); }
                else Run.Streak = 0;
                Run.Martin = Run.Has("martin");
                if (Run.Has("tax") && Level.TaxCount < 2) { Level.TaxCount++; Run.Credits++; notes.Add("+1 alpha harvested"); fired.Add(new IndicatorFire { Id = "tax" }); }
                if (OnPop != null) OnPop(new PopEvent { Title = "-" + Money.Format(-profit).Substring(1), Sub = string.Join(", ", notes.ToArray()), Kind = "down" });
            }

            Level.Cash += net + add;
            Level.Pos = null;
            Level.LastSnap = x.Snap;
            Run.Trades++;
            var result = new CloseResult { Profit = profit, Added = add, Multiplier = mult, Tags = tags, WasWin = profit > 0, Why = why, Fired = fired };
            if (OnTradeClosed != null) OnTradeClosed(result);
            return result;
        }

        public void ManualClose()
        {
            if (ApeLocked()) return;
            Run.Log.Add(new LogEntry { Layer = Run.LevelIndex, Tick = LevelTicks, Code = "X" });
            ClosePosition(null);
        }

        public bool ApeLocked()
        {
            return Level.Pos != null && Run.Has("ape") && Market.T - Level.Pos.OpenedTick < 20;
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
            EndLevel(true);
        }

        public void EndLevel(bool locked)
        {
            if (Level.Done) return;
            Level.Done = true;
            if (Level.Pos != null) ClosePosition("time up");
            int left = Math.Max(0, TicksLeft);
            double bank = Math.Max(0, Level.Cash - Level.Debt);
            Mode = SessionMode.Paused;

            if (bank >= Level.Target)
            {
                double sPct = (bank / Level.Target - 1) * 100;
                int a = 3;
                int b = Math.Min(6, (int)Math.Floor(sPct / 15));
                int c = locked ? left / 100 : 0;
                Run.Bank = bank;
                Run.Credits += a + b + c;
                if (OnLevelCleared != null) OnLevelCleared(new LevelClearedEvent
                {
                    LevelIndex = Run.LevelIndex,
                    Bank = bank,
                    Target = Level.Target,
                    CreditsEarned = a + b + c,
                    Locked = locked,
                    TicksLeft = left,
                });
                if (Run.LevelIndex >= GameData.Levels.Count - 1)
                {
                    EndRun(true);
                }
                else
                {
                    Run.LevelIndex++;
                    // Phase 1 adds the shop here. Phase 0: the UI intermission
                    // calls AdvanceToNextLevel() to prep the next layer.
                }
            }
            else
            {
                Run.Bank = bank;
                EndRun(false);
            }
        }

        public void EndRun(bool won)
        {
            Mode = SessionMode.Ended;
            if (OnRunEnded != null) OnRunEnded(new RunEndedEvent
            {
                Won = won,
                LayersCleared = won ? GameData.Levels.Count : Run.LevelIndex,
                Bank = Run.Bank,
                Trades = Run.Trades,
                Best = Run.Best,
                Seed = Run.Seed,
            });
        }

        public void QuitToTitle()
        {
            Run = RunState.NewRun(NewSeed());
            Mode = SessionMode.Attract;
            PrepLevel(false);
        }

        // Wall-clock seed for real runs. Tests pass fixed seeds to the constructor.
        public static uint NewSeed()
        {
            var r = new Random();
            return (uint)(r.NextDouble() * 4294967296.0);
        }
    }

    // Money formatting ported from the web game (fm()).
    public static class Money
    {
        public static string Format(double n)
        {
            double a = Math.Abs(n);
            if (a >= 1e9) return "$" + (n / 1e9).ToString("0.00") + "B";
            if (a >= 1e6) return "$" + (n / 1e6).ToString("0.00") + "M";
            if (a >= 1e4) return "$" + (n / 1e3).ToString("0.0") + "K";
            if (a >= 100) return "$" + Math.Round(n).ToString("#,##0");
            return "$" + n.ToString("0.00");
        }

        // Price formatting ported from fp().
        public static string FormatPrice(double p)
        {
            if (p >= 1) return p.ToString("0.000");
            if (p < 1e-6) return p.ToString("0.00E+00");
            return p.ToString("G3");
        }
    }
}
