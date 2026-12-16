// Exit Liquidity v2 — Unity layer.
// Game feel effects (Balatro-feel brief, item 2), all on the UI canvas with
// no assets: screen shake, number pops that float up and fade, punch-scale
// on a text, a gold burst of sparks, and a quick full-column flash.
// Everything uses unscaled time and pools its objects.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ExitLiquidity.Unity
{
    public sealed class Juice : MonoBehaviour
    {
        private const float SparkLife = 0.75f;
        private const float SparkGravity = -900f; // canvas units per second squared
        private const float FloatLife = 0.85f;
        private const float FloatRise = 48f;
        private const float PunchTime = 0.22f;

        private sealed class Spark { public RectTransform Rt; public Image Img; public Vector2 Vel; public float Age; public float Size; public Color Col; }
        private sealed class Floater { public Text Txt; public Vector2 Start; public float Age; public Color Col; }
        private sealed class Punch { public Transform T; public float Amount; public float Age; }

        private RectTransform _root, _fx;
        private Image _flash;
        private Font _font;
        private readonly System.Random _rng = new System.Random(7);

        private float _shakeAmp, _shakeDur, _shakeAge = 1f;
        private float _flashAlpha, _flashAge = 1f, _flashDur = 0.25f;
        private Color _flashCol;

        private readonly List<Spark> _sparks = new List<Spark>();
        private readonly List<Floater> _floaters = new List<Floater>();
        private readonly List<Punch> _punches = new List<Punch>();

        public void Init(RectTransform root, RectTransform fx, Image flash, Font font)
        {
            _root = root;
            _fx = fx;
            _flash = flash;
            _font = font;
        }

        // Shake the whole column. A weaker shake never cuts a stronger one short.
        public void Shake(float amplitude, float seconds)
        {
            float remaining = _shakeAge < _shakeDur ? _shakeAmp * (1f - _shakeAge / _shakeDur) : 0f;
            if (amplitude < remaining) return;
            _shakeAmp = amplitude;
            _shakeDur = seconds;
            _shakeAge = 0f;
        }

        public void Flash(Color color, float alpha, float seconds)
        {
            _flashCol = color;
            _flashAlpha = alpha;
            _flashDur = seconds;
            _flashAge = 0f;
        }

        // Scale a text up and let it settle back, around its own pivot.
        public void PunchScale(Transform t, float amount)
        {
            for (int i = 0; i < _punches.Count; i++)
                if (_punches[i].T == t) { _punches[i].Age = 0f; _punches[i].Amount = Mathf.Max(amount, _punches[i].Amount); return; }
            _punches.Add(new Punch { T = t, Amount = amount });
        }

        // A number that rises from a point and fades out.
        public void FloatText(string text, Color color, Vector3 worldPos, int size)
        {
            Floater f = null;
            for (int i = 0; i < _floaters.Count; i++) if (_floaters[i].Age >= FloatLife) { f = _floaters[i]; break; }
            if (f == null)
            {
                var go = new GameObject("FloatText");
                go.transform.SetParent(_fx, false);
                var t = go.AddComponent<Text>();
                t.font = _font;
                t.fontStyle = FontStyle.Bold;
                t.alignment = TextAnchor.MiddleCenter;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                t.raycastTarget = false;
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0, 0, 0, 0.6f);
                sh.effectDistance = new Vector2(0, -2);
                var rt = t.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(200, 40);
                f = new Floater { Txt = t };
                _floaters.Add(f);
            }
            f.Txt.gameObject.SetActive(true);
            f.Txt.text = text;
            f.Txt.fontSize = size;
            f.Col = color;
            f.Txt.color = color;
            f.Txt.rectTransform.position = worldPos;
            f.Start = f.Txt.rectTransform.anchoredPosition;
            f.Age = 0f;
        }

        // Sparks fly out of a point, arc under gravity and fade.
        public void Burst(Vector3 worldPos, Color color, int count)
        {
            for (int n = 0; n < count; n++)
            {
                Spark s = null;
                for (int i = 0; i < _sparks.Count; i++) if (_sparks[i].Age >= SparkLife) { s = _sparks[i]; break; }
                if (s == null)
                {
                    var go = new GameObject("Spark");
                    go.transform.SetParent(_fx, false);
                    var img = go.AddComponent<Image>();
                    img.sprite = UiArt.Glow;
                    img.raycastTarget = false;
                    var rt = img.rectTransform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    s = new Spark { Rt = rt, Img = img };
                    _sparks.Add(s);
                }
                s.Img.gameObject.SetActive(true);
                s.Rt.position = worldPos;
                float ang = (float)(_rng.NextDouble() * Mathf.PI); // upper half: a fountain, not a ring
                float spd = 260f + (float)_rng.NextDouble() * 420f;
                s.Vel = new Vector2(Mathf.Cos(ang) * spd, Mathf.Sin(ang) * spd);
                s.Size = 8f + (float)_rng.NextDouble() * 14f;
                // mostly gold, a few eggshell glints
                s.Col = _rng.NextDouble() < 0.25 ? Palette.Cream : color;
                s.Age = 0f;
            }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);

            // shake
            if (_root != null)
            {
                if (_shakeAge < _shakeDur)
                {
                    _shakeAge += dt;
                    float k = 1f - Mathf.Clamp01(_shakeAge / _shakeDur);
                    float a = _shakeAmp * k * k;
                    float t = Time.unscaledTime * 38f;
                    _root.anchoredPosition = new Vector2((Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f * a, (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * a);
                }
                else _root.anchoredPosition = Vector2.zero;
            }

            // flash
            if (_flash != null)
            {
                if (_flashAge < _flashDur)
                {
                    _flashAge += dt;
                    float k = 1f - Mathf.Clamp01(_flashAge / _flashDur);
                    _flash.color = new Color(_flashCol.r, _flashCol.g, _flashCol.b, _flashAlpha * k);
                }
                else _flash.color = new Color(0, 0, 0, 0);
            }

            // punches
            for (int i = _punches.Count - 1; i >= 0; i--)
            {
                var p = _punches[i];
                p.Age += dt;
                if (p.T == null) { _punches.RemoveAt(i); continue; }
                float k = 1f - Mathf.Clamp01(p.Age / PunchTime);
                float sc = 1f + p.Amount * k * k;
                p.T.localScale = new Vector3(sc, sc, 1f);
                if (p.Age >= PunchTime) { p.T.localScale = Vector3.one; _punches.RemoveAt(i); }
            }

            // floating numbers
            for (int i = 0; i < _floaters.Count; i++)
            {
                var f = _floaters[i];
                if (f.Age >= FloatLife) continue;
                f.Age += dt;
                float p = Mathf.Clamp01(f.Age / FloatLife);
                float rise = 1f - (1f - p) * (1f - p);
                f.Txt.rectTransform.anchoredPosition = f.Start + new Vector2(0, FloatRise * rise);
                float pop = p < 0.15f ? 1f + 0.35f * (1f - p / 0.15f) : 1f; // lands big, settles
                f.Txt.rectTransform.localScale = new Vector3(pop, pop, 1f);
                f.Txt.color = new Color(f.Col.r, f.Col.g, f.Col.b, p < 0.6f ? 1f : 1f - (p - 0.6f) / 0.4f);
                if (f.Age >= FloatLife) f.Txt.gameObject.SetActive(false);
            }

            // sparks
            for (int i = 0; i < _sparks.Count; i++)
            {
                var s = _sparks[i];
                if (s.Age >= SparkLife) continue;
                s.Age += dt;
                s.Vel = new Vector2(s.Vel.x * (1f - 1.5f * dt), s.Vel.y + SparkGravity * dt);
                s.Rt.anchoredPosition = s.Rt.anchoredPosition + s.Vel * dt;
                float p = Mathf.Clamp01(s.Age / SparkLife);
                float sz = s.Size * (1f - 0.6f * p);
                s.Rt.sizeDelta = new Vector2(sz, sz);
                s.Img.color = new Color(s.Col.r, s.Col.g, s.Col.b, 1f - p * p);
                if (s.Age >= SparkLife) s.Img.gameObject.SetActive(false);
            }
        }
    }
}
