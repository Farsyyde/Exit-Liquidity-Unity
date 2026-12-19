// Exit Liquidity v2 — core test harness (dotnet console, no Unity needed).
// Compares the pure C# core against reference vectors generated from the
// REAL web game script (Tools/ref/reference.json). Run: dotnet run
// Exit code 0 = all pass, 1 = any failure.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using ExitLiquidity.Core;

static class T
{
    public static int Pass = 0;
    public static int Fail = 0;
    public static List<string> Failures = new List<string>();

    public static void Check(bool cond, string name)
    {
        if (cond) Pass++;
        else { Fail++; Failures.Add(name); Console.WriteLine("FAIL: " + name); }
    }

    public static void Eq(double got, double want, double tol, string name)
    {
        double d = Math.Abs(got - want);
        double scale = Math.Max(1.0, Math.Abs(want));
        Check(d <= tol * scale, name + " (got " + got + ", want " + want + ")");
    }

    public static void EqInt(long got, long want, string name)
    {
        Check(got == want, name + " (got " + got + ", want " + want + ")");
    }

    public static void EqStr(string got, string want, string name)
    {
        Check(got == want, name + " (got '" + got + "', want '" + want + "')");
    }

    public static void Throws<TEx>(Action f, string name) where TEx : Exception
    {
        try { f(); Check(false, name + " (no exception thrown)"); }
        catch (TEx) { Pass++; }
        catch (Exception ex) { Fail++; Failures.Add(name + " (wrong exception: " + ex.GetType().Name + ")"); Console.WriteLine("FAIL: " + name + " (wrong exception: " + ex.GetType().Name + ")"); }
    }
}

class Program
{
    static JsonElement Ref;

    static void Main()
    {
        string refPath = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "ref", "reference.json");
        // Also try the source-tree location when run from the project dir.
        if (!File.Exists(refPath)) refPath = "/home/hatch/workspace/exit-liquidity-unity/Tools/ref/reference.json";
        Ref = JsonDocument.Parse(File.ReadAllText(refPath)).RootElement;

        RngTests();
        MarketTests();
        PerpsUnitTests();
        PredResolveTests();
        PredQueueTests();
        PredSessionTests();
        PerpsSessionTests();
        SecurityTests();
        ClassicSmokeTest();
        IndicatorFireTests();

        Console.WriteLine();
        Console.WriteLine("PASS " + T.Pass + " / FAIL " + T.Fail + " (total " + (T.Pass + T.Fail) + ")");
        if (T.Fail > 0)
        {
            Console.WriteLine("Failures:");
            foreach (var f in T.Failures) Console.WriteLine(" - " + f);
            Environment.Exit(1);
        }
    }

    // ---------- RNG ----------
    static void RngTests()
    {
        foreach (var prop in Ref.GetProperty("rng").EnumerateObject())
        {
            uint seed = uint.Parse(prop.Name);
            var r = new SeededRandom(seed);
            var doubles = prop.Value.GetProperty("doubles");
            int i = 0;
            foreach (var d in doubles.EnumerateArray())
            {
                double got = r.NextDouble();
                T.Check(got == d.GetDouble(), "rng seed " + seed + " double[" + i + "] bit-identical");
                i++;
            }
            var g = new SeededRandom(seed);
            foreach (var v in prop.Value.GetProperty("gauss").EnumerateArray())
            {
                double got = SeededRandom.Gauss(g);
                T.Eq(got, v.GetDouble(), 1e-9, "rng seed " + seed + " gauss");
            }
        }
    }

    // ---------- Market ----------
    static void MarketTests()
    {
        var m = MarketSim.Create(GameData.Levels[0], new SeededRandom(42));
        var heads = new List<Headline>();
        for (int k = 0; k < GameSession.WarmupCandles * GameSession.TicksPerCandle; k++) m.Step(0, 12);
        m.NextEventTick = m.T + 12;
        var prices = new List<double>();
        for (int k = 0; k < 500; k++)
        {
            var f = m.Step(0, 12);
            if (f != null) heads.Add(f);
            prices.Add(m.Price);
        }
        var want = Ref.GetProperty("market");
        var wp = want.GetProperty("prices");
        T.EqInt(prices.Count, wp.GetArrayLength(), "market price count");
        int i = 0;
        foreach (var p in wp.EnumerateArray())
        {
            T.Eq(prices[i], p.GetDouble(), 1e-9, "market price tick " + i);
            i++;
        }
        var wh = want.GetProperty("heads");
        T.EqInt(Math.Min(8, heads.Count), wh.GetArrayLength(), "market headline count (first 8)");
        i = 0;
        foreach (var h in wh.EnumerateArray())
        {
            T.EqInt(heads[i].Tick, h.GetProperty("t").GetInt32(), "market headline[" + i + "] tick");
            T.EqStr(heads[i].Type.ToString().ToLowerInvariant(), h.GetProperty("type").GetString(), "market headline[" + i + "] type");
            T.Check(heads[i].Fake == h.GetProperty("fake").GetBoolean(), "market headline[" + i + "] fake");
            T.EqInt(heads[i].Variant, h.GetProperty("n").GetInt32(), "market headline[" + i + "] variant");
            i++;
        }
    }

    // ---------- Perps unit tables ----------
    static void PerpsUnitTests()
    {
        foreach (var row in Ref.GetProperty("perpsLiq").EnumerateArray())
        {
            var pos = new Position
            {
                Entry = row.GetProperty("entry").GetDouble(),
                Dir = row.GetProperty("dir").GetInt32(),
                Lev = row.GetProperty("lev").GetInt32(),
            };
            T.Eq(PerpsSession.LiquidationPrice(pos), row.GetProperty("liq").GetDouble(), 1e-12,
                "liq price lev " + pos.Lev + " dir " + pos.Dir + " entry " + pos.Entry);
        }
        foreach (var row in Ref.GetProperty("perpsFunding").EnumerateArray())
        {
            var pos = new Position { Margin = 100, Dir = row.GetProperty("dir").GetInt32() };
            T.Eq(PerpsSession.FundingDelta(pos, row.GetProperty("hot").GetBoolean()),
                row.GetProperty("delta").GetDouble(), 1e-12,
                "funding dir " + pos.Dir + " hot " + row.GetProperty("hot").GetBoolean());
        }
    }

    // ---------- predResolve table ----------
    static void PredResolveTests()
    {
        foreach (var row in Ref.GetProperty("predResolve").EnumerateArray())
        {
            var m = new PredictionMarket
            {
                Planted = row.GetProperty("planted").GetBoolean(),
                Outcome = row.GetProperty("outcome").GetString(),
            };
            PredictionCall? call = null;
            var c = row.GetProperty("call");
            if (c.ValueKind == JsonValueKind.String)
                call = c.GetString() == "yes" ? PredictionCall.Yes : c.GetString() == "no" ? PredictionCall.No : PredictionCall.Fake;
            var r = PredictionScoring.Resolve(m, call);
            var w = row.GetProperty("r");
            string name = "predResolve planted=" + m.Planted + " outcome=" + m.Outcome + " call=" + (call == null ? "null" : call.ToString());
            T.EqInt(r.Points, w.GetProperty("pts").GetInt32(), name + " pts");
            T.Check(r.Correct == w.GetProperty("correct").GetBoolean(), name + " correct");
            T.Check(r.Fakes == w.GetProperty("fakes").GetBoolean(), name + " fakes");
            T.Check(r.ResetStreak == w.GetProperty("reset").GetBoolean(), name + " reset");
        }
    }

    // ---------- Prediction queue ----------
    static void PredQueueTests()
    {
        var q = Ref.GetProperty("predQueue");
        uint seed = (uint)q.GetProperty("seed").GetInt64();
        var s = new PredictionSession();
        s.Start(seed);
        T.EqInt(s.Queue.Count, 10, "pred queue length");
        int i = 0;
        foreach (var m in q.GetProperty("queue").EnumerateArray())
        {
            var got = s.Queue[i];
            string name = "pred queue[" + i + "] ";
            T.EqStr(got.Category, m.GetProperty("cat").GetString(), name + "cat");
            T.EqStr(got.Question, m.GetProperty("q").GetString(), name + "q");
            T.EqStr(got.Outcome, m.GetProperty("outcome").GetString(), name + "outcome");
            T.Check(got.Planted == m.GetProperty("planted").GetBoolean(), name + "planted");
            i++;
        }
        // Bank sanity: 24 markets, 12 NEWS + 12 SPORTS, 8 planted.
        int news = 0, sports = 0, planted = 0;
        foreach (var m in PredictionData.Markets)
        {
            if (m.Category == "NEWS") news++;
            if (m.Category == "SPORTS") sports++;
            if (m.Planted) planted++;
        }
        T.EqInt(PredictionData.Markets.Count, 24, "pred bank size");
        T.EqInt(news, 12, "pred bank NEWS count");
        T.EqInt(sports, 12, "pred bank SPORTS count");
        T.EqInt(planted, 8, "pred bank planted count");
    }

    // ---------- Prediction sessions ----------
    static void PredSessionTests()
    {
        foreach (var sess in Ref.GetProperty("predSessions").EnumerateArray())
        {
            string pattern = sess.GetProperty("pattern").GetString();
            uint seed = (uint)sess.GetProperty("seed").GetInt64();
            var s = new PredictionSession();
            s.Start(seed);
            var rounds = new List<PredictionRoundEvent>();
            s.OnResolved += e => rounds.Add(e);
            int guard = 0;
            while (s.Mode == SessionMode.Playing && guard++ < 30000)
            {
                s.Tick();
                if (s.Mode != SessionMode.Playing) break;
                if (s.PendingMarket != null && s.PendingCall == null && pattern != "none")
                {
                    var m = s.PendingMarket;
                    PredictionCall call;
                    if (pattern == "correct") call = m.Planted ? PredictionCall.Fake : (m.Outcome == "yes" ? PredictionCall.Yes : PredictionCall.No);
                    else if (pattern == "yes") call = PredictionCall.Yes;
                    else call = PredictionCall.Fake;
                    s.Call(call);
                }
            }
            string name = "pred session '" + pattern + "' ";
            T.EqInt(s.Played, sess.GetProperty("played").GetInt32(), name + "played");
            T.EqInt(s.Correct, sess.GetProperty("correct").GetInt32(), name + "correct");
            T.EqInt(s.Fakes, sess.GetProperty("fakes").GetInt32(), name + "fakes");
            T.EqInt(s.BestStreak, sess.GetProperty("best").GetInt32(), name + "best streak");
            T.EqInt(s.Score, sess.GetProperty("score").GetInt32(), name + "score");
            T.EqInt(s.Streak, sess.GetProperty("streak").GetInt32(), name + "final streak");
            var wr = sess.GetProperty("rounds");
            T.EqInt(rounds.Count, wr.GetArrayLength(), name + "round count");
            int i = 0;
            foreach (var r in wr.EnumerateArray())
            {
                T.EqInt(rounds[i].Round, r.GetProperty("round").GetInt32(), name + "round[" + i + "] number");
                T.EqInt(rounds[i].Score, r.GetProperty("score").GetInt32(), name + "round[" + i + "] score");
                T.EqInt(rounds[i].Streak, r.GetProperty("streak").GetInt32(), name + "round[" + i + "] streak");
                T.EqStr(rounds[i].Result, r.GetProperty("lastResult").GetString(), name + "round[" + i + "] result");
                i++;
            }
        }
    }

    // ---------- Perps sessions ----------
    sealed class LayerSnap
    {
        public int LayerIndex; public double Bank; public int Layers; public int Trades; public int Liqs; public double Best;
    }
    sealed class Snap0
    {
        public int Lt; public double Price; public double Equity; public double? Margin; public double? Liq; public int? Dir;
    }

    static void PerpsSessionTests()
    {
        foreach (var sess in Ref.GetProperty("perpsSessions").EnumerateArray())
        {
            int lev = sess.GetProperty("lev").GetInt32();
            var rule = sess.GetProperty("rule").GetString() == "hardcore" ? LiquidationRule.Hardcore : LiquidationRule.Standard;
            uint seed = (uint)sess.GetProperty("seed").GetInt64();
            var plan = sess.GetProperty("plan");
            int? openAt = plan.GetProperty("openAt").ValueKind == JsonValueKind.Null ? (int?)null : plan.GetProperty("openAt").GetInt32();
            int openDir = plan.GetProperty("openDir").GetInt32();
            int? closeAt = plan.GetProperty("closeAt").ValueKind == JsonValueKind.Null ? (int?)null : plan.GetProperty("closeAt").GetInt32();
            bool lockWhenReady = plan.GetProperty("lockWhenReady").GetBoolean();

            var s = new PerpsSession();
            s.StartRun(seed, lev, rule);
            var layers = new List<LayerSnap>();
            var events = new List<Tuple<int, bool, string>>();
            bool endWon = false; string endReason = null;
            s.OnLayerEnded += e => events.Add(Tuple.Create(e.LayerIndex, e.Won, e.Reason));
            s.OnRunEnded += e => { endWon = e.Won; endReason = e.Reason; };
            var snaps0 = new List<Snap0>();
            s.BeginLevel();
            int guard = 0;
            var snapTicks = new HashSet<int> { 0, 50, 100, 150, 200, 300, 449 };
            while (guard++ < 60000)
            {
                if (s.Mode == SessionMode.Ended) break;
                if (s.Mode == SessionMode.Paused)
                {
                    layers.Add(new LayerSnap
                    {
                        LayerIndex = s.Run.LevelIndex - 1, Bank = s.Run.Bank, Layers = s.LayersCleared,
                        Trades = s.Trades, Liqs = s.Liquidations, Best = s.Best,
                    });
                    s.AdvanceToNextLevel();
                    s.BeginLevel();
                    continue;
                }
                int lt = s.LevelTicks;
                if (s.Run.LevelIndex == 0 && snapTicks.Contains(lt))
                {
                    var pos = s.Level.Pos;
                    snaps0.Add(new Snap0
                    {
                        Lt = lt, Price = s.Market.Price, Equity = s.Level.Equity(s.Market.Price),
                        Margin = pos == null ? (double?)null : pos.Margin,
                        Liq = pos == null ? (double?)null : PerpsSession.LiquidationPrice(pos),
                        Dir = pos == null ? (int?)null : pos.Dir,
                    });
                }
                if (openAt != null && lt == openAt.Value && s.Level.Pos == null)
                {
                    if (openDir == 1) s.PressBuy(); else s.PressSell();
                }
                if (closeAt != null && lt == closeAt.Value && s.Level.Pos != null)
                {
                    if (s.Level.Pos.Dir == 1) s.PressSell(); else s.PressBuy();
                }
                if (lockWhenReady && s.CanLockIn()) s.PressLock();
                s.Tick();
            }

            string name = "perps " + lev + "x " + rule + " ";
            var fin = sess.GetProperty("final");
            T.Check(endWon == fin.GetProperty("won").GetBoolean(), name + "won");
            T.EqInt(s.LayersCleared, fin.GetProperty("layers").GetInt32(), name + "layers cleared");
            T.Eq(s.Run.Bank, fin.GetProperty("bank").GetDouble(), 1e-9, name + "final bank");
            T.EqInt(s.Trades, fin.GetProperty("trades").GetInt32(), name + "trades");
            T.Eq(s.Best, fin.GetProperty("best").GetDouble(), 1e-9, name + "best");
            T.EqInt(s.Liquidations, fin.GetProperty("liqs").GetInt32(), name + "liquidations");
            T.EqInt(s.Run.LevelIndex, fin.GetProperty("levelIndex").GetInt32(), name + "level index");
            T.Check(s.Mode == SessionMode.Ended, name + "mode ended");

            var wEvents = sess.GetProperty("events");
            T.EqInt(events.Count, wEvents.GetArrayLength(), name + "event count");
            int ei = 0;
            foreach (var ev in wEvents.EnumerateArray())
            {
                string ename = name + "event[" + ei + "] ";
                T.EqInt(events[ei].Item1, ev.GetProperty("layer").GetInt32(), ename + "layer");
                T.Check(events[ei].Item2 == ev.GetProperty("won").GetBoolean(), ename + "won");
                string wr = ev.GetProperty("reason").ValueKind == JsonValueKind.Null ? null : ev.GetProperty("reason").GetString();
                T.EqStr(events[ei].Item3, wr, ename + "reason");
                ei++;
            }
            var wEnd = sess.GetProperty("end");
            string wEndReason = wEnd.ValueKind == JsonValueKind.Null ? null :
                (wEnd.GetProperty("reason").ValueKind == JsonValueKind.Null ? null : wEnd.GetProperty("reason").GetString());
            if (endWon) T.Check(endReason == null, name + "end reason null on win");
            else T.EqStr(endReason, wEndReason, name + "end reason");

            var wLayers = sess.GetProperty("layers");
            T.EqInt(layers.Count, wLayers.GetArrayLength(), name + "layer snapshot count");
            int li = 0;
            foreach (var l in wLayers.EnumerateArray())
            {
                string lname = name + "layerSnap[" + li + "] ";
                T.EqInt(layers[li].LayerIndex, l.GetProperty("layerIndex").GetInt32(), lname + "index");
                T.Eq(layers[li].Bank, l.GetProperty("bank").GetDouble(), 1e-9, lname + "bank");
                T.EqInt(layers[li].Layers, l.GetProperty("ppLayers").GetInt32(), lname + "layers");
                T.EqInt(layers[li].Trades, l.GetProperty("trades").GetInt32(), lname + "trades");
                T.EqInt(layers[li].Liqs, l.GetProperty("liqs").GetInt32(), lname + "liqs");
                T.Eq(layers[li].Best, l.GetProperty("best").GetDouble(), 1e-9, lname + "best");
                li++;
            }

            var wSnaps = sess.GetProperty("snaps0");
            T.EqInt(snaps0.Count, wSnaps.GetArrayLength(), name + "layer-0 snapshot count");
            int si = 0;
            foreach (var sn in wSnaps.EnumerateArray())
            {
                string sname = name + "snap0[" + si + "] ";
                T.EqInt(snaps0[si].Lt, sn.GetProperty("lt").GetInt32(), sname + "lt");
                T.Eq(snaps0[si].Price, sn.GetProperty("price").GetDouble(), 1e-9, sname + "price");
                T.Eq(snaps0[si].Equity, sn.GetProperty("equity").GetDouble(), 1e-9, sname + "equity");
                var wm = sn.GetProperty("margin");
                if (wm.ValueKind == JsonValueKind.Null) T.Check(snaps0[si].Margin == null, sname + "margin null");
                else T.Eq(snaps0[si].Margin.Value, wm.GetDouble(), 1e-9, sname + "margin");
                var wl = sn.GetProperty("liq");
                if (wl.ValueKind == JsonValueKind.Null) T.Check(snaps0[si].Liq == null, sname + "liq null");
                else T.Eq(snaps0[si].Liq.Value, wl.GetDouble(), 1e-9, sname + "liq");
                var wd = sn.GetProperty("posDir");
                if (wd.ValueKind == JsonValueKind.Null) T.Check(snaps0[si].Dir == null, sname + "dir null");
                else T.EqInt(snaps0[si].Dir.Value, wd.GetInt32(), sname + "dir");
                si++;
            }
        }
    }

    // ---------- Security ----------
    static void SecurityTests()
    {
        // Invalid inputs are rejected, never silently accepted.
        T.Throws<ArgumentOutOfRangeException>(() => new PerpsSession().StartRun(1, 1, LiquidationRule.Standard), "perps leverage 1 rejected");
        T.Throws<ArgumentOutOfRangeException>(() => new PerpsSession().StartRun(1, 3, LiquidationRule.Standard), "perps leverage 3 rejected");
        T.Throws<ArgumentOutOfRangeException>(() => new PerpsSession().StartRun(1, 20, LiquidationRule.Standard), "perps leverage 20 rejected");
        T.Throws<ArgumentException>(() => new PerpsSession().StartRun(1, 2, (LiquidationRule)99), "perps rule 99 rejected");
        var ps = new PerpsSession();
        ps.StartRun(7, 2, LiquidationRule.Standard);
        ps.BeginLevel();
        T.Throws<ArgumentException>(() => ps.OpenPosition(0), "perps dir 0 rejected");
        T.Throws<ArgumentException>(() => ps.OpenPosition(2), "perps dir 2 rejected");
        T.Throws<ArgumentNullException>(() => PerpsSession.LiquidationPrice(null), "liq price null position rejected");
        T.Throws<ArgumentNullException>(() => PerpsSession.FundingDelta(null, true), "funding null position rejected");
        T.Throws<ArgumentException>(() => new PredictionSession().Call((PredictionCall)99), "prediction call 99 rejected");
        T.Throws<ArgumentNullException>(() => PredictionScoring.Resolve(null, PredictionCall.Yes), "predResolve null market rejected");
        T.Throws<ArgumentException>(() => PredictionScoring.Resolve(new PredictionMarket { Outcome = "maybe" }, PredictionCall.Yes), "predResolve bad outcome rejected");
        T.Throws<ArgumentException>(() => PredictionSession.ShuffleQueue(new List<PredictionMarket>(), new SeededRandom(1)), "pred shuffle empty bank rejected");
        T.Throws<InvalidOperationException>(() => Guard.Finite(double.NaN, "test"), "guard rejects NaN");
        T.Throws<InvalidOperationException>(() => Guard.Finite(double.PositiveInfinity, "test"), "guard rejects Infinity");
        T.Throws<ArgumentOutOfRangeException>(() => Guard.LevelDefSane(new LevelDef { Gain = 0.25, Volatility = 0, GapMin = 30, GapVar = 35, FakeChance = 0.1 }, "level"), "guard rejects zero volatility");
        T.Throws<ArgumentOutOfRangeException>(() => Guard.LevelDefSane(new LevelDef { Gain = 0.25, Volatility = 1, GapMin = 0, GapVar = 35, FakeChance = 0.1 }, "level"), "guard rejects zero gapMin");
        T.Throws<ArgumentOutOfRangeException>(() => Guard.LevelDefSane(new LevelDef { Gain = 0.25, Volatility = 1, GapMin = 30, GapVar = 35, FakeChance = 1.5 }, "level"), "guard rejects fakeChance > 1");

        // Receipt checksum: deterministic, and any change to the log or the
        // bank changes it (tamper-evident; verification is by replay).
        var run = RunState.NewRun(4242);
        run.Log.Add(new LogEntry { Layer = 0, Tick = 10, Code = "O+" });
        run.Log.Add(new LogEntry { Layer = 0, Tick = 100, Code = "X" });
        run.Trades = 1;
        string h1 = RunReceipt.ChecksumHex(run, 124.05866232954581);
        string h2 = RunReceipt.ChecksumHex(run, 124.05866232954581);
        T.EqStr(h1, h2, "receipt checksum deterministic");
        T.Check(h1.Length == 16, "receipt checksum hex length");
        run.Log.Add(new LogEntry { Layer = 0, Tick = 200, Code = "L" });
        T.Check(RunReceipt.ChecksumHex(run, 124.05866232954581) != h1, "receipt checksum changes when log changes");
        run.Log.RemoveAt(run.Log.Count - 1);
        T.Check(RunReceipt.ChecksumHex(run, 124.05866232954582) != h1, "receipt checksum changes when bank changes");
        T.Throws<ArgumentNullException>(() => RunReceipt.Checksum(null, 100), "receipt rejects null run");
        T.Throws<InvalidOperationException>(() => RunReceipt.Checksum(run, double.NaN), "receipt rejects NaN bank");

        // Score floor: an all-wrong prediction session never goes negative.
        var pr = new PredictionSession();
        pr.Start(777);
        int g = 0;
        while (pr.Mode == SessionMode.Playing && g++ < 30000)
        {
            pr.Tick();
            if (pr.Mode != SessionMode.Playing) break;
            if (pr.PendingMarket != null && pr.PendingCall == null)
            {
                var m = pr.PendingMarket;
                var wrong = m.Planted ? PredictionCall.Yes : (m.Outcome == "yes" ? PredictionCall.No : PredictionCall.Yes);
                pr.Call(wrong);
            }
        }
        T.EqInt(pr.Score, 0, "all-wrong prediction score stays 0");
        T.EqInt(pr.Streak, 0, "all-wrong prediction streak stays 0");
        T.EqInt(pr.Correct, 0, "all-wrong prediction correct stays 0");
        T.Check(pr.Score >= 0, "prediction score never negative");
    }

    // ---------- Classic smoke (regression guard for the shared code) ----------
    static void ClassicSmokeTest()
    {
        var s = new GameSession(42);
        s.StartRun();
        s.BeginLevel();
        int guard = 0;
        bool ended = false;
        s.OnRunEnded += e => { ended = true; };
        while (!ended && guard++ < 60000)
        {
            if (s.Mode == SessionMode.Paused)
            {
                s.AdvanceToNextLevel();
                s.BeginLevel();
                continue;
            }
            if (s.Mode != SessionMode.Playing) break;
            int lt = s.LevelTicks;
            if (lt == 10 && s.Level.Pos == null) s.PressBuy();
            if (lt == 100 && s.Level.Pos != null) s.PressSell();
            if (s.CanLockIn()) s.PressLock();
            s.Tick();
        }
        T.Check(ended, "classic smoke run ends");
        T.Check(s.Run.Bank >= 0, "classic smoke bank non-negative");
        T.Check(s.Run.Log.Count > 0, "classic smoke log non-empty");
        string hex = RunReceipt.ChecksumHex(s.Run, s.Run.Bank);
        T.Check(hex.Length == 16, "classic smoke receipt checksum");
    }
    // ---------- Indicator fire report (build shelf feedback) ----------
    // CloseResult.Fired and OnTradeClosed only report what the math did;
    // these check the report matches the payout and fires on every close.
    static GameSession LiveSession(uint seed, params string[] ids)
    {
        var s = new GameSession(seed);
        s.StartRun();
        s.BeginLevel();
        foreach (var id in ids) s.Run.Indicators.Add(id);
        return s;
    }

    static IndicatorFire Find(CloseResult r, string id)
    {
        foreach (var f in r.Fired) if (f.Id == id) return f;
        return null;
    }

    static void IndicatorFireTests()
    {
        // Dip Sniper alone: one fire, payout share is the whole bonus.
        {
            var s = LiveSession(7, "sniper");
            CloseResult got = null; int events = 0;
            s.OnTradeClosed += r => { got = r; events++; };
            s.Market.Price = s.Level.MovingAverage20(s.Market.Price) * 0.9;
            s.PressBuy();
            T.Check(s.Level.Pos != null && s.Level.Pos.Snipe, "fire: sniper entry flagged");
            s.Market.Price = s.Level.Pos.Entry * 1.2;
            s.PressSell();
            T.EqInt(events, 1, "fire: sniper close raises one event");
            T.Check(got != null && got.WasWin, "fire: sniper close is a win");
            T.EqInt(got.Fired.Count, 1, "fire: sniper only fire");
            T.Check(Find(got, "sniper") != null, "fire: sniper id");
            T.Eq(Find(got, "sniper").Mult, 0.75, 1e-12, "fire: sniper mult");
            T.Eq(got.Added, got.Profit * 0.75, 1e-9, "fire: sniper share equals added");
            T.Check(got.Why == null, "fire: manual close has no reason");
        }
        // Ape + Martingale: martingale reports the multiplier it doubled.
        {
            var s = LiveSession(8, "ape", "martin");
            CloseResult got = null;
            s.OnTradeClosed += r => got = r;
            s.Run.Martin = true;
            s.PressBuy();
            s.Market.Price = s.Level.Pos.Entry * 1.1;
            s.Market.T += 25; // past the 2s Ape lock
            s.PressSell();
            T.Check(got != null && got.WasWin, "fire: ape+martin win");
            T.Eq(Find(got, "ape").Mult, 2, 1e-12, "fire: ape mult");
            T.Eq(Find(got, "martin").Mult, 3, 1e-12, "fire: martin reports doubled mult");
            T.Eq(got.Multiplier, 6, 1e-12, "fire: ape+martin total mult");
            T.Eq(got.Added, got.Profit * (2 + 3), 1e-9, "fire: ape+martin shares sum to added");
        }
        // Bag Holder grows on a red-to-green trade.
        {
            var s = LiveSession(9, "bag");
            CloseResult got = null;
            s.OnTradeClosed += r => got = r;
            s.PressBuy();
            s.Level.Pos.Worst = -0.2;
            s.Market.Price = s.Level.Pos.Entry * 1.1;
            s.PressSell();
            var f = Find(got, "bag");
            T.Check(f != null && f.Grew, "fire: bag grew");
            T.Eq(f.Mult, 0.1, 1e-12, "fire: bag mult after growth");
        }
        // Copium + Tax on a loss: no multiplier, both reported.
        {
            var s = LiveSession(10, "copium", "tax");
            CloseResult got = null;
            s.OnTradeClosed += r => got = r;
            s.Run.Streak = 2;
            s.Level.CopiumAvailable = true;
            int credits = s.Run.Credits;
            s.PressBuy();
            s.Market.Price = s.Level.Pos.Entry * 0.9;
            s.PressSell();
            T.Check(got != null && !got.WasWin, "fire: loss close");
            T.Check(Find(got, "copium") != null, "fire: copium reported");
            T.Check(Find(got, "tax") != null, "fire: tax reported");
            T.EqInt(s.Run.Streak, 2, "fire: copium kept streak");
            T.EqInt(s.Run.Credits, credits + 1, "fire: tax paid alpha");
        }
        // Stop Loss closes inside Tick and still raises the event.
        {
            var s = LiveSession(11, "stop");
            CloseResult got = null;
            s.OnTradeClosed += r => got = r;
            s.PressBuy();
            s.Market.Dev -= 0.5; // about 40% down on the next step
            s.Tick();
            T.Check(got != null, "fire: stop loss raises event");
            T.Check(got != null && got.Why == "stop loss", "fire: stop loss reason");
            T.Check(got != null && Find(got, "stop") != null, "fire: stop reported");
            T.Check(s.Level.Pos == null, "fire: stop loss closed the trade");
        }
        // Time up closes once through EndLevel.
        {
            var s = LiveSession(12);
            int events = 0; string why = null;
            s.OnTradeClosed += r => { events++; why = r.Why; };
            s.PressBuy();
            s.EndLevel(false);
            T.EqInt(events, 1, "fire: time up raises one event");
            T.EqStr(why, "time up", "fire: time up reason");
        }
        // No owned indicators: nothing reported on a win.
        {
            var s = LiveSession(13);
            CloseResult got = null;
            s.OnTradeClosed += r => got = r;
            s.PressBuy();
            s.Market.Price = s.Level.Pos.Entry * 1.1;
            s.PressSell();
            T.EqInt(got.Fired.Count, 0, "fire: no indicators, no fires");
        }
    }
}
