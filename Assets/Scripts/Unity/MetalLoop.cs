// Exit Liquidity v2: Unity layer.
// Panic music (Dec 16 music direction): an original synth-metal loop,
// generated in code, no licensed audio. Two bars at 140 BPM in E: a
// palm-muted low-E chug through a saturating low-pass (the "guitar"), a
// kick with double-kick runs, and a snare on 2 and 4. The bar ends on a
// tritone stab for menace. AudioController plays it quietly under a live
// layer and speeds it up as the timer dies, so it tightens without getting
// louder than the trades.
//
// Pure System math (no UnityEngine) so it can be rendered and level-checked
// outside the editor. Tails that run past the end wrap to the start, so the
// loop has no seam.
namespace ExitLiquidity.Unity
{
    public static class MetalLoop
    {
        public const int Rate = 44100;
        public const double Bpm = 140;

        // 32 sixteenths over two bars. 'x' chug on low E, 'o' open accent
        // on low E (longer, louder), 'f' chug a half step up (F), 'b' the
        // tritone stab (B flat power chord), '.' rest.
        private const string Riff = "x.xxo.x.x.xxo.f." + "x.xxo.x.xxxxb...";
        // Kick per sixteenth: 'k' hit. Bar 2 ends in a double-kick run.
        private const string Kick = "k...k...k.k.k..." + "k...k...kkkkkkkk";
        // Snare on beats 2 and 4 of both bars.
        private const string Snare = "....s.......s..." + "....s.......s...";

        public static float[] Render()
        {
            double step = 60.0 / Bpm / 4.0; // seconds per sixteenth
            int len = (int)System.Math.Round(Rate * step * 32);
            var gtr = new double[len];
            var drums = new double[len];
            uint noise = 1234567;

            for (int i = 0; i < 32; i++)
            {
                int at = (int)System.Math.Round(i * step * Rate);
                char r = Riff[i];
                if (r != '.')
                {
                    double root = r == 'f' ? 87.31 : r == 'b' ? 116.54 : 82.41;
                    double dur = r == 'o' ? step * 2.2 : r == 'b' ? step * 3.5 : step * 0.85;
                    double vol = r == 'o' || r == 'b' ? 1.0 : 0.75;
                    double decay = r == 'o' || r == 'b' ? 5.0 : 22.0; // palm mute = fast decay
                    AddChord(gtr, at, dur, root, vol, decay);
                }
                if (Kick[i] == 'k') AddKick(drums, at, i >= 24 && i % 2 == 1 ? 0.7 : 1.0);
                if (Snare[i] == 's') AddSnare(drums, at, ref noise);
            }

            // "Amp": one-pole low-pass, then hard-ish saturation, then a
            // second low-pass to take the fizz off. Run twice around the
            // loop so the filter state is settled at the seam.
            var outBuf = new float[len];
            double lp1 = 0, lp2 = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < len; i++)
                {
                    lp1 += (gtr[i] - lp1) * 0.18;
                    double sat = System.Math.Tanh(lp1 * 4.0) * 0.55;
                    lp2 += (sat - lp2) * 0.35;
                    if (pass == 1)
                    {
                        double x = lp2 * 0.7 + drums[i] * 0.8;
                        outBuf[i] = (float)(x / (1.0 + System.Math.Abs(x))); // soft clip
                    }
                }
            return outBuf;
        }

        // Power chord: root, fifth, octave, two saws each, slightly detuned.
        private static void AddChord(double[] buf, int at, double dur, double root, double vol, double decay)
        {
            int n = (int)(dur * Rate);
            double[] f = { root, root * 1.4983, root * 2.0 };
            double[] amp = { 0.5, 0.35, 0.25 };
            for (int k = 0; k < f.Length; k++)
                for (int d = -1; d <= 1; d += 2)
                {
                    double hz = f[k] * (1.0 + d * 0.003);
                    double ph = 0;
                    for (int i = 0; i < n; i++)
                    {
                        double t = (double)i / Rate;
                        ph += hz / Rate;
                        double saw = 2.0 * (ph - System.Math.Floor(ph)) - 1.0;
                        double env = System.Math.Min(1.0, t / 0.002) * System.Math.Exp(-decay * t) * System.Math.Min(1.0, (n - i) / 120.0);
                        buf[(at + i) % buf.Length] += saw * amp[k] * 0.5 * vol * env;
                    }
                }
        }

        private static void AddKick(double[] buf, int at, double vol)
        {
            int n = (int)(0.16 * Rate);
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / Rate;
                double hz = 45 + 110 * System.Math.Exp(-t * 40);
                ph += hz / Rate;
                double env = System.Math.Exp(-t * 22) * System.Math.Min(1.0, (n - i) / 120.0);
                buf[(at + i) % buf.Length] += System.Math.Sin(2 * System.Math.PI * ph) * 0.9 * vol * env;
            }
        }

        private static void AddSnare(double[] buf, int at, ref uint noise)
        {
            int n = (int)(0.14 * Rate);
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / Rate;
                noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5;
                double w = (noise & 0xFFFF) / 32767.5 - 1.0;
                ph += 190.0 / Rate;
                double body = System.Math.Sin(2 * System.Math.PI * ph) * System.Math.Exp(-t * 30);
                double env = System.Math.Exp(-t * 26) * System.Math.Min(1.0, (n - i) / 120.0);
                buf[(at + i) % buf.Length] += (w * 0.45 + body * 0.35) * env;
            }
        }
    }
}
