// Exit Liquidity v2 — pure core (no UnityEngine dependency).
// Deterministic, tamper-evident receipt checksum for a run.
//
// FNV-1a 64-bit over: the run seed, every trade-log entry (layer, tick,
// code), the trade count, and the final bank. A verifier replays the seed
// and the log and recomputes the checksum; any edit to the seed, the log,
// or the bank changes it.
//
// This is evidence, not proof: the client computes the checksum, so it
// must never be trusted alone. The future global leaderboard verifies by
// server-side replay of the receipt (see the rebuild plan); the local board
// stays forgeable by design and display-only.
using System;
using System.Text;

namespace ExitLiquidity.Core
{
    public static class RunReceipt
    {
        private const ulong FnvOffset = 14695981039346656037ul;
        private const ulong FnvPrime = 1099511628211ul;

        public static ulong Checksum(RunState run, double finalBank)
        {
            Guard.NotNull(run, "run");
            Guard.Finite(finalBank, "finalBank");
            Guard.NonNegative(run.Trades, "run.Trades");
            ulong h = FnvOffset;
            h = Mix(h, BitConverter.GetBytes(run.Seed));
            foreach (var e in run.Log)
            {
                h = Mix(h, BitConverter.GetBytes(e.Layer));
                h = Mix(h, BitConverter.GetBytes(e.Tick));
                h = Mix(h, Encoding.UTF8.GetBytes(e.Code ?? ""));
            }
            h = Mix(h, BitConverter.GetBytes(run.Trades));
            h = Mix(h, BitConverter.GetBytes(finalBank));
            return h;
        }

        public static string ChecksumHex(RunState run, double finalBank)
        {
            return Checksum(run, finalBank).ToString("x16");
        }

        private static ulong Mix(ulong h, byte[] bytes)
        {
            unchecked
            {
                foreach (var b in bytes) { h ^= b; h *= FnvPrime; }
                return h;
            }
        }
    }
}
