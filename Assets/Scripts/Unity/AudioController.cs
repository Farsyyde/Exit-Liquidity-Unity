// Exit Liquidity v2: Unity layer.
// Synth-only sound (Balatro-feel brief, item 4). Every sound is generated
// at runtime from code: oscillators with pitch sweeps and envelopes, mixed
// into a clip once and cached. No audio assets to license or download.
//   BUY         rising two-step blip
//   SELL        falling two-step blip
//   LOCK IN     bright arpeggio sting with a soft low punch under it
//   timer       ticks in the last 10s that climb in pitch and get louder
//   layer clear bell chime
//   margin call low thud with a crunch
//   win         four-note fanfare into a held chord
//   ambient     low hum loop under a live layer, quiet enough to forget
//   music       synth-metal loop (MetalLoop.cs) under a live layer, low in
//               the mix, speeding up as the timer dies; silent on cards
using System.Collections.Generic;
using UnityEngine;

namespace ExitLiquidity.Unity
{
    public sealed class AudioController : MonoBehaviour
    {
        private const int Rate = 44100;
        private const float HumVolume = 0.05f;
        private const float HumFade = 1.5f; // seconds to fade the hum in or out
        // Music sits under the trade sounds. Tune these three if it reads too
        // loud or too quiet on the recording.
        private const float MusicVolume = 0.20f;     // from layer start
        private const float MusicPanicVolume = 0.28f; // at 0s left
        private const float MusicPanicPitch = 1.15f;  // speed at 0s left (15% faster)
        private const float MusicPanicFrom = 20f;     // seconds left when it starts to tighten

        private enum Wave { Sine, Square, Triangle, Saw, Noise }

        // One oscillator note inside a sound: starts `at` seconds in, sweeps
        // from f0 to f1 Hz over its length, with a short attack and an
        // exponential decay.
        private struct Note
        {
            public Wave W; public float At, Len, F0, F1, Vol, Attack, Decay;
            public Note(Wave w, float at, float len, float f0, float f1, float vol, float attack = 0.004f, float decay = 6f)
            { W = w; At = at; Len = len; F0 = f0; F1 = f1; Vol = vol; Attack = attack; Decay = decay; }
        }

        private AudioSource _source, _hum, _music;
        private readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();
        private float _humTarget, _musicTarget;
        private uint _noise = 22222;
        public bool Muted;

        void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _hum = gameObject.AddComponent<AudioSource>();
            _hum.playOnAwake = false;
            _hum.loop = true;
            _hum.volume = 0f;
            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.volume = 0f;
            _music.clip = MusicClip(); // render up front so the first layer doesn't hitch
        }

        void Update()
        {
            if (_hum == null) return;
            float target = Muted ? 0f : _humTarget;
            _hum.volume = Mathf.MoveTowards(_hum.volume, target, HumVolume * Time.unscaledDeltaTime / HumFade);
            if (_hum.volume <= 0f && target <= 0f && _hum.isPlaying) _hum.Stop();
            if (_music == null) return;
            float mt = Muted ? 0f : _musicTarget;
            // fade in over ~1s, cut out in ~0.3s so story cards go quiet fast
            float rate = mt > _music.volume ? MusicPanicVolume : MusicPanicVolume * 3f;
            _music.volume = Mathf.MoveTowards(_music.volume, mt, rate * Time.unscaledDeltaTime);
            if (_music.volume <= 0f && mt <= 0f && _music.isPlaying) _music.Stop();
        }

        // ---- the sounds ----

        public void BuySound()
        {
            Play("buy", new[] {
                new Note(Wave.Square, 0f, 0.05f, 520, 620, 0.10f, 0.002f, 18f),
                new Note(Wave.Square, 0.045f, 0.07f, 780, 900, 0.10f, 0.002f, 14f),
                new Note(Wave.Sine, 0f, 0.12f, 260, 300, 0.12f, 0.002f, 12f),
            });
        }

        public void SellSound()
        {
            Play("sell", new[] {
                new Note(Wave.Square, 0f, 0.05f, 620, 520, 0.10f, 0.002f, 18f),
                new Note(Wave.Square, 0.045f, 0.08f, 400, 330, 0.10f, 0.002f, 14f),
                new Note(Wave.Sine, 0f, 0.12f, 200, 160, 0.12f, 0.002f, 12f),
            });
        }

        public void LockSound()
        {
            Play("lock", new[] {
                new Note(Wave.Sine, 0f, 0.18f, 150, 60, 0.30f, 0.002f, 14f),      // low punch
                new Note(Wave.Triangle, 0.00f, 0.30f, 1047, 1047, 0.12f, 0.003f, 7f), // C6
                new Note(Wave.Triangle, 0.06f, 0.30f, 1319, 1319, 0.12f, 0.003f, 7f), // E6
                new Note(Wave.Triangle, 0.12f, 0.30f, 1568, 1568, 0.12f, 0.003f, 7f), // G6
                new Note(Wave.Triangle, 0.18f, 0.60f, 2093, 2093, 0.13f, 0.003f, 4f), // C7, rings out
                new Note(Wave.Sine, 0.18f, 0.60f, 1047, 1047, 0.10f, 0.003f, 4f),
                new Note(Wave.Noise, 0.18f, 0.25f, 0, 0, 0.03f, 0.002f, 16f),       // sparkle
            });
        }

        public void HeadlineSound(bool rug)
        {
            if (rug)
                Play("headline-rug", new[] {
                    new Note(Wave.Saw, 0f, 0.18f, 220, 140, 0.08f, 0.003f, 10f),
                    new Note(Wave.Saw, 0.08f, 0.22f, 165, 100, 0.08f, 0.003f, 9f),
                });
            else
                Play("headline", new[] {
                    new Note(Wave.Sine, 0f, 0.08f, 1175, 1175, 0.08f, 0.002f, 20f),
                    new Note(Wave.Sine, 0.06f, 0.12f, 1568, 1568, 0.08f, 0.002f, 16f),
                });
        }

        // Kept for older call sites: a plain tick.
        public void TickSound() { TensionTick(5); }

        // Timer ticks for the last 10 seconds: each one higher and louder,
        // with a rising tail, so the end of a layer gets tense.
        public void TensionTick(int secondsLeft)
        {
            int s = System.Math.Max(1, System.Math.Min(10, secondsLeft));
            float urgency = (10 - s) / 9f;  // 0 at 10s, 1 at 1s
            float f = 440f * Mathf.Pow(1.0595f, (10 - s) * 2); // up a whole tone each second
            float vol = 0.06f + 0.08f * urgency;
            Play("tick" + s, new[] {
                new Note(Wave.Square, 0f, 0.05f, f, f, vol, 0.001f, 30f),
                new Note(Wave.Sine, 0f, 0.35f, f * 0.5f, f, 0.05f * urgency, 0.02f, 4f),
            });
        }

        // An owned indicator fired. A bright chip tick with a soft glassy
        // tail; each fire in the same burst climbs two semitones, so a trade
        // that sets off three cards counts up like chips. A cursed or harmful
        // fire (drain, loan, Ape lock) is a low dry knock instead.
        public void FireSound(int step, bool bad)
        {
            if (bad)
            {
                Play("fire-bad", new[] {
                    new Note(Wave.Square, 0f, 0.07f, 196, 165, 0.07f, 0.001f, 22f),
                    new Note(Wave.Sine, 0f, 0.14f, 110, 82, 0.12f, 0.002f, 14f),
                });
                return;
            }
            int n = System.Math.Max(0, System.Math.Min(7, step));
            float f = 988f * Mathf.Pow(1.1225f, n); // B5, up a whole tone per fire
            Play("fire" + n, new[] {
                new Note(Wave.Square, 0f, 0.035f, f, f, 0.06f, 0.001f, 30f),
                new Note(Wave.Triangle, 0.02f, 0.22f, f * 2f, f * 2f, 0.05f, 0.002f, 10f),
                new Note(Wave.Sine, 0f, 0.10f, f * 0.5f, f * 0.5f, 0.05f, 0.002f, 18f),
            });
        }

        // Shop purchase: a two-coin clink.
        public void ShopBuySound()
        {
            Play("buy-item", new[] {
                new Note(Wave.Square, 0f, 0.06f, 1319, 1319, 0.07f, 0.001f, 20f),
                new Note(Wave.Square, 0.06f, 0.22f, 1976, 1976, 0.07f, 0.001f, 9f),
                new Note(Wave.Sine, 0.06f, 0.30f, 3951, 3951, 0.03f, 0.001f, 12f),
            });
        }

        public void ClearSound()
        {
            Play("clear", Bell(new[] { 523f, 659f, 784f, 1047f }, 0.09f, 0.10f));
        }

        public void LoseSound()
        {
            Play("lose", new[] {
                new Note(Wave.Sine, 0f, 0.70f, 110, 38, 0.40f, 0.002f, 4f),    // thud
                new Note(Wave.Square, 0f, 0.30f, 55, 40, 0.10f, 0.002f, 7f),
                new Note(Wave.Noise, 0f, 0.20f, 0, 0, 0.10f, 0.001f, 18f),     // crunch
                new Note(Wave.Saw, 0.20f, 0.60f, 196, 147, 0.05f, 0.01f, 3f), // sour tail
            });
        }

        public void WinSound(int streak)
        {
            Play("win", new[] {
                new Note(Wave.Saw, 0.00f, 0.14f, 523, 523, 0.07f, 0.004f, 8f),
                new Note(Wave.Saw, 0.12f, 0.14f, 659, 659, 0.07f, 0.004f, 8f),
                new Note(Wave.Saw, 0.24f, 0.14f, 784, 784, 0.07f, 0.004f, 8f),
                new Note(Wave.Saw, 0.36f, 0.90f, 1047, 1047, 0.08f, 0.004f, 2.5f),
                new Note(Wave.Triangle, 0.36f, 0.90f, 659, 659, 0.08f, 0.004f, 2.5f),
                new Note(Wave.Triangle, 0.36f, 0.90f, 784, 784, 0.08f, 0.004f, 2.5f),
                new Note(Wave.Sine, 0.36f, 0.90f, 262, 262, 0.10f, 0.004f, 2.5f),
            });
        }

        // Low ambient hum while a layer is live.
        public void SetHum(bool on)
        {
            _humTarget = on ? HumVolume : 0f;
            if (on && _hum != null && !_hum.isPlaying)
            {
                if (_hum.clip == null) _hum.clip = HumClip();
                _hum.Play();
            }
        }

        // Panic music while a layer is live. secondsLeft drives the squeeze:
        // from MusicPanicFrom seconds left it speeds up and gets a touch
        // louder, reaching MusicPanicPitch / MusicPanicVolume at zero.
        public void SetMusic(bool on, float secondsLeft)
        {
            if (_music == null) return;
            float panic = Mathf.Clamp01(1f - secondsLeft / MusicPanicFrom);
            _musicTarget = on ? Mathf.Lerp(MusicVolume, MusicPanicVolume, panic) : 0f;
            if (on)
            {
                _music.pitch = Mathf.Lerp(1f, MusicPanicPitch, panic);
                if (!_music.isPlaying)
                {
                    if (_music.clip == null) _music.clip = MusicClip();
                    _music.pitch = 1f;
                    _music.Play();
                }
            }
        }

        private static AudioClip MusicClip()
        {
            var data = MetalLoop.Render();
            var clip = AudioClip.Create("synth-metal", data.Length, 1, MetalLoop.Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---- synth ----

        private void Play(string key, Note[] notes)
        {
            if (Muted || _source == null) return;
            AudioClip clip;
            if (!_cache.TryGetValue(key, out clip))
            {
                clip = Render(key, notes);
                _cache[key] = clip;
            }
            _source.PlayOneShot(clip);
        }

        private AudioClip Render(string key, Note[] notes)
        {
            float total = 0f;
            foreach (var n in notes) total = Mathf.Max(total, n.At + n.Len);
            int len = Mathf.Max(1, (int)(Rate * total) + 64);
            var data = new float[len];
            foreach (var n in notes)
            {
                int start = (int)(n.At * Rate);
                int count = (int)(n.Len * Rate);
                double phase = 0;
                for (int i = 0; i < count && start + i < len; i++)
                {
                    float t = (float)i / Rate;
                    float p = (float)i / count;
                    float f = n.F0 + (n.F1 - n.F0) * p;
                    phase += f / Rate;
                    float env = Mathf.Min(1f, t / Mathf.Max(0.0005f, n.Attack)) * Mathf.Exp(-n.Decay * t);
                    env *= Mathf.Clamp01((1f - p) * 40f); // tiny release so notes never click off
                    data[start + i] += Osc(n.W, phase) * n.Vol * env;
                }
            }
            // soft clip so stacked notes never crackle
            for (int i = 0; i < len; i++) { float x = data[i]; data[i] = x / (1f + Mathf.Abs(x)); }
            var clip = AudioClip.Create("synth-" + key, len, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private float Osc(Wave w, double phase)
        {
            float ph = (float)(phase - System.Math.Floor(phase));
            switch (w)
            {
                case Wave.Square: return ph < 0.5f ? 0.8f : -0.8f;
                case Wave.Triangle: return 1f - 4f * Mathf.Abs(ph - 0.5f);
                case Wave.Saw: return (2f * ph - 1f) * 0.8f;
                case Wave.Noise:
                    _noise ^= _noise << 13; _noise ^= _noise >> 17; _noise ^= _noise << 5;
                    return (_noise & 0xFFFF) / 32767.5f - 1f;
                default: return Mathf.Sin(2f * Mathf.PI * ph);
            }
        }

        // Bell partials for each pitch, played as a quick arpeggio.
        private static Note[] Bell(float[] pitches, float gap, float vol)
        {
            var list = new List<Note>();
            for (int i = 0; i < pitches.Length; i++)
            {
                float at = i * gap, f = pitches[i];
                bool last = i == pitches.Length - 1;
                float len = last ? 0.9f : 0.45f, decay = last ? 3.5f : 6f;
                list.Add(new Note(Wave.Sine, at, len, f, f, vol, 0.002f, decay));
                list.Add(new Note(Wave.Sine, at, len, f * 2.76f, f * 2.76f, vol * 0.35f, 0.002f, decay * 1.8f));
                list.Add(new Note(Wave.Sine, at, len, f * 5.40f, f * 5.40f, vol * 0.15f, 0.002f, decay * 3f));
            }
            return list.ToArray();
        }

        // A 2-second loop: a low 55 Hz drone and its overtones with a slow
        // swell. Every component fits a whole number of cycles in 2s, so the
        // loop has no seam.
        private AudioClip HumClip()
        {
            const float seconds = 2f;
            int len = (int)(Rate * seconds);
            var data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / Rate;
                float swell = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
                // 55 Hz alone vanishes on laptop speakers, so the octaves
                // above carry it there.
                float s = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.45f
                        + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.30f
                        + Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.15f
                        + Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.10f;
                data[i] = s * swell * 0.8f;
            }
            var clip = AudioClip.Create("synth-hum", len, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
