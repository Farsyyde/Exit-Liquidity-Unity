// Exit Liquidity v2 — pure core (no UnityEngine dependency).
// Input and boundary validation for the core simulation.
//
// Security standing rule (Dom, 2026-11-17): keep the game iron-gated.
// Complete safety is impossible, but aim for top notch. Concretely:
//  - every input and boundary in the core is validated here, no unchecked
//    assumptions about market data, calls, or scores;
//  - client-side values are never authoritative: scores, banks, and board
//    entries computed here are display-only until a server replays the run
//    and verifies them (see RunReceipt);
//  - no secrets or credentials anywhere in code (there are none to keep);
//  - the simulation stays deterministic: the only entropy is SeededRandom.
using System;

namespace ExitLiquidity.Core
{
    public static class Guard
    {
        public static void NotNull(object value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
        }

        // Rejects NaN and +/-Infinity. A non-finite price, bank, margin, or
        // score means the simulation has left its valid domain; fail loudly
        // instead of letting a NaN bankroll or score propagate to the UI,
        // the board, or a receipt.
        public static void Finite(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new InvalidOperationException("Non-finite value: " + name);
        }

        public static void NonNegative(double value, string name)
        {
            Finite(value, name);
            if (value < 0) throw new ArgumentOutOfRangeException(name, "must be >= 0");
        }

        public static void Positive(double value, string name)
        {
            Finite(value, name);
            if (value <= 0) throw new ArgumentOutOfRangeException(name, "must be > 0");
        }

        public static void InSet(int value, string name, params int[] allowed)
        {
            foreach (var a in allowed) if (value == a) return;
            throw new ArgumentOutOfRangeException(name, "must be one of: " + string.Join(",", allowed));
        }

        public static void DefinedEnum<T>(T value, string name)
        {
            if (!Enum.IsDefined(typeof(T), value))
                throw new ArgumentException("Undefined enum value for " + name + ": " + value);
        }

        public static void Outcome(string outcome, string name)
        {
            if (outcome != "yes" && outcome != "no")
                throw new ArgumentException("Outcome must be 'yes' or 'no': " + name);
        }

        // Market data is never trusted blindly: a level def with a zero or
        // negative volatility, gain, or event gap would divide by zero or
        // freeze the event queue.
        public static void LevelDefSane(LevelDef def, string name)
        {
            NotNull(def, name);
            Finite(def.Gain, name + ".Gain");
            if (def.Gain < 0) throw new ArgumentOutOfRangeException(name + ".Gain", "must be >= 0");
            Positive(def.Volatility, name + ".Volatility");
            if (def.GapMin <= 0) throw new ArgumentOutOfRangeException(name + ".GapMin", "must be > 0");
            if (def.GapVar < 0) throw new ArgumentOutOfRangeException(name + ".GapVar", "must be >= 0");
            if (def.FakeChance < 0 || def.FakeChance > 1) throw new ArgumentOutOfRangeException(name + ".FakeChance", "must be in [0, 1]");
        }
    }
}
