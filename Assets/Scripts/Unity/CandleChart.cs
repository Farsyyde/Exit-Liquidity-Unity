// Exit Liquidity v2 — Unity layer.
// Candlestick chart drawn as UI vertices (no textures, no assets).
// Mirrors the web game's draw(): last 46 candles, grid lines, entry line,
// current-price line, auto-scaling view range with easing.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ExitLiquidity.Core;

namespace ExitLiquidity.Unity
{
    public sealed class CandleChart : MaskableGraphic
    {
        private const int VisibleCandles = 46;
        private List<Candle> _candles = new List<Candle>();
        private Candle _cur;
        private double _entry;
        private bool _hasPos;
        private double _price;
        private double _vlo, _vhi;
        private bool _hasView;
        private int _easedFrame = -1;
        private float _ox, _oy; // mesh origin is rect center; drawing coords are top-left based
        private bool _showFair;  // Fair Value indicator owned: draw the true value line
        // Last drawn view, so fire tags can sit at the current price.
        private double _drawLo, _drawHi;
        private float _drawH, _drawTop = 8, _drawBot = 8, _drawGut = 58;
        private bool _drawn;

        // View-range easing. The web game eased 18% per drawn frame at 60fps;
        // this is the same feel expressed per second, so the chart glides the
        // same on a 60Hz or a 120Hz display instead of snapping faster on fast
        // screens. (1 - 0.82) per frame at 60fps = 1 - exp(-EaseRate / 60).
        private const double EaseRate = 11.9;

        // Grid hairlines in the palette's secondary-text green, very faint.
        private static readonly Color GridColor = new Color(Palette.Dim.r, Palette.Dim.g, Palette.Dim.b, 0.12f);

        public void SetData(List<Candle> candles, Candle cur, double entry, bool hasPos, double price, bool showFair = false)
        {
            _showFair = showFair;
            _candles = candles;
            _cur = cur;
            _entry = entry;
            _hasPos = hasPos;
            _price = price;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            float w = rect.width, h = rect.height;
            _ox = -w / 2f; _oy = h / 2f; // shift so (0,0) is top-left, y grows downward in drawing coords
            if (w <= 0 || h <= 0) return;

            // visible candles: last (N-1) closed + the forming one
            var cs = new List<Candle>();
            int start = System.Math.Max(0, _candles.Count - (VisibleCandles - 1));
            for (int k = start; k < _candles.Count; k++) cs.Add(_candles[k]);
            if (_cur != null) cs.Add(_cur);
            if (cs.Count == 0) return;

            double lo = double.MaxValue, hi = double.MinValue;
            foreach (var c in cs)
            {
                if (c.L < lo) lo = c.L;
                if (c.H > hi) hi = c.H;
            }
            if (_hasPos)
            {
                lo = System.Math.Min(lo, _entry);
                hi = System.Math.Max(hi, _entry);
            }
            double pad = (hi - lo) * 0.1;
            if (pad <= 0) pad = hi * 0.02;
            lo -= pad; hi += pad;
            if (!_hasView) { _vlo = lo; _vhi = hi; _hasView = true; _easedFrame = Time.frameCount; }
            else if (Time.frameCount != _easedFrame)
            {
                // Ease once per frame even if the mesh is rebuilt twice.
                _easedFrame = Time.frameCount;
                double k = 1.0 - System.Math.Exp(-EaseRate * Mathf.Min(Time.unscaledDeltaTime, 0.1f));
                _vlo += (lo - _vlo) * k; _vhi += (hi - _vhi) * k;
            }
            lo = System.Math.Min(_vlo, lo + pad * 0.5);
            hi = System.Math.Max(_vhi, hi - pad * 0.5);

            float top = 8, bot = 8;
            float gut = 58;
            float pw = w - gut;
            float cw = pw / VisibleCandles;
            System.Func<double, float> y = v => (float)(top + (hi - v) / (hi - lo) * (h - top - bot));
            _drawLo = lo; _drawHi = hi; _drawH = h; _drawTop = top; _drawBot = bot; _drawGut = gut; _drawn = true;

            // grid lines
            for (int g = 1; g <= 3; g++)
            {
                double v = lo + (hi - lo) * g / 4;
                float yy = y(v);
                Quad(vh, 0, yy - 0.5f, pw, 1, GridColor);
            }

            float x0 = pw - cs.Count * cw;
            // Glow pass first, so every candle sits in a soft halo of its own
            // colour and reads lit rather than drawn. The forming candle
            // glows brighter and breathes.
            float breathe = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            for (int k = 0; k < cs.Count; k++)
            {
                var c = cs[k];
                float x = x0 + k * cw;
                bool up = c.C >= c.O;
                bool live = k == cs.Count - 1 && _cur != null;
                float spread = live ? 4f + 2f * breathe : 2.5f;
                float a = live ? 0.30f + 0.15f * breathe : 0.16f;
                Color halo = WithAlpha(up ? Palette.Up : Palette.Down, a);
                float yt = y(System.Math.Max(c.O, c.C));
                float yb = y(System.Math.Min(c.O, c.C));
                Quad(vh, x + 1 - spread, yt - spread, System.Math.Max(2, cw - 2) + spread * 2, System.Math.Max(1.5f, yb - yt) + spread * 2, halo);
            }
            for (int k = 0; k < cs.Count; k++)
            {
                var c = cs[k];
                float x = x0 + k * cw;
                bool up = c.C >= c.O;
                Color col = up ? Palette.Up : Palette.Down;
                float mid = x + cw / 2;
                Quad(vh, mid - 0.5f, y(c.H), 1, System.Math.Max(1, y(c.L) - y(c.H)), col);
                float yt = y(System.Math.Max(c.O, c.C));
                float yb = y(System.Math.Min(c.O, c.C));
                Quad(vh, x + 1, yt, System.Math.Max(2, cw - 2), System.Math.Max(1.5f, yb - yt), col);
            }

            // Fair Value: a dashed eggshell line through each candle's true
            // value, so moves away from it read as stretched. Only inside the view.
            if (_showFair)
            {
                Color fc = WithAlpha(Palette.Cream, 0.5f);
                for (int k = 0; k < cs.Count; k++)
                {
                    double f = cs[k].F;
                    if (f <= lo || f >= hi) continue;
                    Quad(vh, x0 + k * cw + cw * 0.2f, y(f) - 0.75f, cw * 0.6f, 1.5f, fc);
                }
            }

            if (_hasPos)
            {
                float ye = y(_entry);
                GlowLine(vh, ye, pw, 7f, WithAlpha(Palette.Gold, 0.22f));
                Quad(vh, 0, ye - 0.75f, pw, 1.5f, Palette.Gold);
            }

            // current price line
            float yp = Mathf.Clamp(y(_price), top + 8, h - bot - 8);
            bool upNow = cs[cs.Count - 1].C >= cs[cs.Count - 1].O;
            Color pc = upNow ? Palette.Up : Palette.Down;
            GlowLine(vh, yp, pw, 9f, WithAlpha(pc, 0.30f));
            Quad(vh, 0, yp - 0.75f, pw, 1.5f, pc);
            Quad(vh, pw + 1, yp - 9, gut - 3, 18, pc);
        }

        // A soft horizontal glow: full colour on the line, fading to clear
        // `half` units above and below it.
        private void GlowLine(VertexHelper vh, float yLine, float w, float half, Color col)
        {
            Color clear = WithAlpha(col, 0f);
            QuadV(vh, 0, yLine - half, w, half, clear, col);
            QuadV(vh, 0, yLine, w, half, col, clear);
        }

        // Quad with a vertical colour gradient (top colour to bottom colour).
        private void QuadV(VertexHelper vh, float x, float y, float w, float h, Color top, Color bottom)
        {
            if (w <= 0 || h <= 0) return;
            int start = vh.currentVertCount;
            float x0 = _ox + x, y0 = _oy - y;
            vh.AddVert(new Vector3(x0, y0, 0), top, Vector2.zero);
            vh.AddVert(new Vector3(x0, y0 - h, 0), bottom, Vector2.zero);
            vh.AddVert(new Vector3(x0 + w, y0 - h, 0), bottom, Vector2.zero);
            vh.AddVert(new Vector3(x0 + w, y0, 0), top, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }

        private static Color WithAlpha(Color c, float a) { return new Color(c.r, c.g, c.b, a); }

        // Distance from the chart's top edge to a price in the last drawn view.
        public float PriceY(double price)
        {
            if (!_drawn || _drawHi <= _drawLo) return _drawH * 0.5f;
            float yy = (float)(_drawTop + (_drawHi - price) / (_drawHi - _drawLo) * (_drawH - _drawTop - _drawBot));
            return Mathf.Clamp(yy, _drawTop, _drawH - _drawBot);
        }

        // Width of the plot, left of the price gutter.
        public float PlotWidth { get { return rectTransform.rect.width - _drawGut; } }

        private void Quad(VertexHelper vh, float x, float y, float w, float h, Color col)
        {
            if (w <= 0 || h <= 0) return;
            int start = vh.currentVertCount;
            float x0 = _ox + x, y0 = _oy - y;
            vh.AddVert(new Vector3(x0, y0, 0), col, Vector2.zero);
            vh.AddVert(new Vector3(x0, y0 - h, 0), col, Vector2.zero);
            vh.AddVert(new Vector3(x0 + w, y0 - h, 0), col, Vector2.zero);
            vh.AddVert(new Vector3(x0 + w, y0, 0), col, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
