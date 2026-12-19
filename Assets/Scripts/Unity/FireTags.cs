// Exit Liquidity v2: Unity layer.
// Fire tags (powerups/boons brief Dec 18, item 2): when an owned indicator
// fires, a small pill lands on the chart next to the current price naming
// what fired, for example "DIP SNIPER +$12". It eases in over 0.2s, holds,
// then lifts and fades. Several fires in one trade stack downward so they
// never sit on top of each other. Pooled, unscaled time, no assets.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ExitLiquidity.Unity
{
    public sealed class FireTags : MonoBehaviour
    {
        private const float InTime = 0.2f;    // motion rules: 0.15 to 0.25s, ease out, no overshoot
        private const float HoldTime = 1.1f;
        private const float OutTime = 0.25f;
        private const float RowStep = 26f;    // stack spacing for fires close together
        private const float StackWindow = 0.6f;

        private sealed class Tag
        {
            public RectTransform Rt;
            public Image Bg;
            public Text Txt;
            public Color Col;
            public float Age = 99f;
            public float Y;
        }

        private readonly List<Tag> _tags = new List<Tag>();
        private RectTransform _panel;
        private CandleChart _chart;
        private Font _font;
        private float _inset;

        public void Init(RectTransform panel, CandleChart chart, Font font, float inset)
        {
            _panel = panel;
            _chart = chart;
            _font = font;
            _inset = inset;
        }

        private float Life { get { return InTime + HoldTime + OutTime; } }

        public void Show(string text, Color color, double price)
        {
            if (_panel == null) return;
            Tag t = null;
            foreach (var x in _tags) if (x.Age >= Life) { t = x; break; }
            if (t == null)
            {
                t = MakeTag();
                _tags.Add(t);
            }

            // Stack under any tag that landed a moment ago.
            int young = 0;
            foreach (var x in _tags) if (x != t && x.Age < StackWindow) young++;
            float panelH = _panel.rect.height > 0 ? _panel.rect.height : 400f;
            float baseY = _inset + (_chart != null ? _chart.PriceY(price) : panelH * 0.5f) - 34f;
            t.Y = Mathf.Clamp(baseY + young * RowStep, 34f, panelH - 34f);

            t.Txt.text = text;
            t.Col = color;
            float w = Mathf.Min(t.Txt.preferredWidth + 20f, 300f);
            t.Rt.sizeDelta = new Vector2(w, 24f);
            t.Rt.SetAsLastSibling();
            t.Rt.gameObject.SetActive(true);
            t.Age = 0f;
            Apply(t);
        }

        private Tag MakeTag()
        {
            var go = new GameObject("FireTag");
            go.transform.SetParent(_panel, false);
            var bg = go.AddComponent<Image>();
            bg.sprite = UiArt.RoundedCard;
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 2f;
            bg.raycastTarget = false;
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(1f, 0.5f); // right edge sits just left of the price gutter

            var tgo = new GameObject("Text");
            tgo.transform.SetParent(go.transform, false);
            var txt = tgo.AddComponent<Text>();
            txt.font = _font;
            txt.fontSize = 14;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            var trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var sh = tgo.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.6f);
            sh.effectDistance = new Vector2(0, -1);

            go.SetActive(false);
            return new Tag { Rt = rt, Bg = bg, Txt = txt };
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 20f);
            foreach (var t in _tags)
            {
                if (t.Age >= Life) continue;
                t.Age += dt;
                if (t.Age >= Life) { t.Rt.gameObject.SetActive(false); continue; }
                Apply(t);
            }
        }

        private void Apply(Tag t)
        {
            float a, scale, rise;
            if (t.Age < InTime)
            {
                float p = t.Age / InTime;
                float e = 1f - (1f - p) * (1f - p); // ease out
                a = e;
                scale = 0.85f + 0.15f * e;
                rise = 8f * (1f - e);
            }
            else if (t.Age < InTime + HoldTime)
            {
                a = 1f; scale = 1f; rise = 0f;
            }
            else
            {
                float p = Mathf.Clamp01((t.Age - InTime - HoldTime) / OutTime);
                a = 1f - p;
                scale = 1f;
                rise = -10f * p; // lifts away as it fades
            }
            float plotRight = _inset + (_chart != null ? _chart.PlotWidth : 340f) - 6f;
            t.Rt.anchoredPosition = new Vector2(plotRight, -(t.Y + rise));
            t.Rt.localScale = new Vector3(scale, scale, 1f);
            t.Txt.color = new Color(t.Col.r, t.Col.g, t.Col.b, a);
            t.Bg.color = new Color(Palette.Felt.r, Palette.Felt.g, Palette.Felt.b, 0.92f * a);
        }
    }
}
