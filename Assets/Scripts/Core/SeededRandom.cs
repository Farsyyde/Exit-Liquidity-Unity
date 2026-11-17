// Exit Liquidity v2 — pure core (no UnityEngine dependency).
// Seeded RNG ported bit-for-bit from the web game (mulberry32 + Box-Muller gauss).
// Reference vectors: /tmp/el-ref/reference.json (generated from the real game script).
using System;

namespace ExitLiquidity.Core
{
    public sealed class SeededRandom
    {
        private uint _a;

        public SeededRandom(uint seed)
        {
            _a = seed;
        }

        // mulberry32: returns a double in [0, 1).
        // JS: a|=0; a=a+0x6D2B79F5|0; t=Math.imul(a^a>>>15,1|a);
        //     t=t+Math.imul(t^t>>>7,61|t)^t; return ((t^t>>>14)>>>0)/4294967296
        public double NextDouble()
        {
            _a = unchecked(_a + 0x6D2B79F5u);
            uint t = unchecked((_a ^ (_a >> 15)) * (1u | _a));
            t = unchecked(t + unchecked((t ^ (t >> 7)) * (61u | t)) ^ t);
            return (t ^ (t >> 14)) / 4294967296.0;
        }

        public int NextInt(int max)
        {
            return (int)(NextDouble() * max);
        }

        // Box-Muller gauss, exactly as in the web game (draws u, then a second
        // draw inside the cos argument; order matters for determinism).
        public static double Gauss(SeededRandom rng)
        {
            double u = 0;
            while (u == 0) u = rng.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u)) * Math.Cos(6.283185307 * rng.NextDouble());
        }
    }
}
