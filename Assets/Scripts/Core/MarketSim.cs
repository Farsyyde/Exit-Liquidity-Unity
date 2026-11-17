// Exit Liquidity v2 — pure core (no UnityEngine dependency).
// Market simulation ported from the web game: one 100ms step, event queue,
// mean-reverting deviation + drift, headlines announced `lead` ticks early.
using System;
using System.Collections.Generic;

namespace ExitLiquidity.Core
{
    public enum MarketEventType { Pump, Dump, Dip, Spike, Rug }

    public sealed class MarketEventDef
    {
        public MarketEventType Type;
        public double Mag;
        public int Dur;
        public int Start; // tick the move starts (headline lands `lead` ticks earlier)
        public int End;
    }

    public sealed class Headline
    {
        public int Tick;
        public MarketEventType Type;
        public bool Fake;
        public int Variant; // 0..7, picks the headline template
    }

    public sealed class MarketSim
    {
        public const double MeanReversionK = 0.03;

        public int T;            // ticks since market creation
        public double Lf;        // log-fair drift component
        public double Dev;       // mean-reverting deviation component
        public double P0;        // base price
        public double Price;     // current price = P0 * exp(Lf + Dev)
        public List<MarketEventDef> Queue = new List<MarketEventDef>();
        public double NextEventTick = double.PositiveInfinity;
        public LevelDef Level;
        public SeededRandom Rng;

        public double FairValue { get { return P0 * Math.Exp(Lf); } }

        public static MarketSim Create(LevelDef level, SeededRandom rng)
        {
            return new MarketSim
            {
                Level = level,
                Rng = rng,
                T = 0,
                Lf = 0,
                Dev = 0,
                P0 = 0.01 + rng.NextDouble() * 0.4,
                Price = 0,
            };
        }

        private MarketEventDef PickEvent()
        {
            var L = Level;
            var r = Rng;
            // Weights exactly as in the web game.
            var weights = new List<KeyValuePair<MarketEventType, double>>
            {
                new KeyValuePair<MarketEventType, double>(MarketEventType.Pump, 3.4),
                new KeyValuePair<MarketEventType, double>(MarketEventType.Dump, 2.2),
                new KeyValuePair<MarketEventType, double>(MarketEventType.Dip, 3.0),
                new KeyValuePair<MarketEventType, double>(MarketEventType.Spike, 2.0),
            };
            if (L.HasRug) weights.Add(new KeyValuePair<MarketEventType, double>(MarketEventType.Rug, 0.6));

            double tot = 0;
            foreach (var w in weights) tot += w.Value;
            double z = r.NextDouble() * tot;
            MarketEventType type = MarketEventType.Pump;
            foreach (var w in weights)
            {
                z -= w.Value;
                if (z <= 0) { type = w.Key; break; }
            }

            double v = Math.Sqrt(L.Volatility);
            if (type == MarketEventType.Pump || type == MarketEventType.Dump)
                return new MarketEventDef { Type = type, Mag = (0.16 + r.NextDouble() * 0.14) * v, Dur = 25 + (int)(r.NextDouble() * 20) };
            if (type == MarketEventType.Dip || type == MarketEventType.Spike)
                return new MarketEventDef { Type = type, Mag = (0.15 + r.NextDouble() * 0.10) * v, Dur = 3 };
            return new MarketEventDef { Type = type, Mag = 0.55 + r.NextDouble() * 0.25, Dur = 8 };
        }

        // One 100ms step. Returns a headline when one fires, else null.
        // posDir: +1 long, -1 short, 0 flat (final layer hunts the position).
        // lead: ticks between the headline and the move starting (12, or 24 with Insider).
        public Headline Step(int posDir, int lead)
        {
            var L = Level;
            var r = Rng;
            T++;
            Headline fresh = null;
            if (T >= NextEventTick)
            {
                var ev = PickEvent();
                bool fake = r.NextDouble() < L.FakeChance;
                fresh = new Headline { Tick = T, Type = ev.Type, Fake = fake, Variant = (int)(r.NextDouble() * 8) };
                if (!fake)
                {
                    ev.Start = T + lead;
                    ev.End = ev.Start + ev.Dur;
                    Queue.Add(ev);
                }
                NextEventTick = T + L.GapMin + r.NextDouble() * L.GapVar;
            }

            double drift = 0, shock = 0;
            foreach (var e in Queue)
            {
                if (T > e.Start && T <= e.End)
                {
                    double s = e.Mag / e.Dur;
                    switch (e.Type)
                    {
                        case MarketEventType.Pump: drift += s; break;
                        case MarketEventType.Dump:
                        case MarketEventType.Rug: drift -= s; break;
                        case MarketEventType.Dip: shock -= s; break;
                        case MarketEventType.Spike: shock += s; break;
                    }
                }
            }
            Queue.RemoveAll(e => T > e.End);
            if (L.HasHunter && posDir != 0) shock -= 0.002 * posDir;

            Lf += drift + 0.0025 * L.Volatility * SeededRandom.Gauss(r);
            Dev = Dev * (1 - MeanReversionK) + 0.008 * L.Volatility * SeededRandom.Gauss(r) + shock;
            Price = P0 * Math.Exp(Lf + Dev);
            return fresh;
        }
    }
}
