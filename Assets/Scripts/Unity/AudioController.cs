// Exit Liquidity v2 — Unity layer.
// Procedural beeps (no audio assets needed yet). Square/sine tones generated
// at runtime and cached. Mirrors the web game's beep() sounds.
using System.Collections.Generic;
using UnityEngine;

namespace ExitLiquidity.Unity
{
    public sealed class AudioController : MonoBehaviour
    {
        private AudioSource _source;
        private readonly Dictionary<string, AudioClip> _cache = new Dictionary<string, AudioClip>();
        public bool Muted;

        void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
        }

        public void Beep(float freq, float dur, bool square = true, float vol = 0.05f)
        {
            if (Muted || _source == null) return;
            string key = freq + "|" + dur + "|" + square;
            AudioClip clip;
            if (!_cache.TryGetValue(key, out clip))
            {
                int rate = 44100;
                int n = Mathf.Max(1, (int)(rate * dur));
                float[] data = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / rate;
                    float s = Mathf.Sin(2 * Mathf.PI * freq * t);
                    if (square) s = s >= 0 ? 1f : -1f;
                    // quick decay so it sounds like a blip, not a drone
                    data[i] = s * vol * (1f - (float)i / n);
                }
                clip = AudioClip.Create("beep" + key, n, 1, rate, false);
                clip.SetData(data, 0);
                _cache[key] = clip;
            }
            _source.PlayOneShot(clip);
        }

        public void BuySound() { Beep(520, 0.07f); }
        public void SellSound() { Beep(300, 0.07f); }
        public void LockSound() { Beep(740, 0.08f); }
        public void HeadlineSound(bool rug) { Beep(rug ? 180 : 880, 0.05f, false, 0.04f); }
        public void TickSound() { Beep(660, 0.04f); }
        public void WinSound(int streak)
        {
            float b = 440 * Mathf.Pow(1.06f, Mathf.Min(streak, 14));
            Beep(b, 0.09f); Beep(b * 1.26f, 0.09f); Beep(b * 1.5f, 0.14f);
        }
        public void LoseSound() { Beep(196, 0.25f); Beep(130, 0.5f); }
        public void ClearSound() { Beep(523, 0.1f); Beep(659, 0.1f); Beep(784, 0.2f); }
    }
}
