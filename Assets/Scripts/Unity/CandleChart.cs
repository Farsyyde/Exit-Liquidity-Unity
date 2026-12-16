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
    // Declared on the concrete class, not only inherited from Graphic, so every
    // way of creating a chart gets its CanvasRenderer before any Graphic code
    // runs. If Graphic touches canvasRenderer before one exists, it can cache a
    // missing reference and every rebuild after that throws
    // MissingComponentException, even if a renderer is added later.
    [RequireComponent(typeof(RectTransform), typeof(CanvasRenderer))]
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

        // View-range easing. The web game eased 18% per drawn frame at 60fps;
        // this is the same feel expressed per second, so the chart glides the
        // same on a 60Hz or a 120Hz display instead of snapping faster on fast
        // screens. (1 - 0.82) per frame at 60fps = 1 - exp(-EaseRate / 60).
        private const double EaseRate = 11.9;

        // Grid hairlines in the palette's secondary-text green, very faint.
        private static readonly Color GridColor = new Color(Palette.Dim.r, Palette.Dim.g, Palette.Dim.b, 0.12f);

        public void SetData(List<Candle> candles, Candle cur, double entry, bool hasPos, double price)
        {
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

            // grid lines
            for (int g = 1; g <= 3; g++)
            {
                double v = lo + (hi - lo) * g / 4;
                float yy = y(v);
                Quad(vh, 0, yy - 0.5f, pw, 1, GridColor);
            }

            float x0 = pw - cs.Count * cw;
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

            if (_hasPos)
            {
                float ye = y(_entry);
                Quad(vh, 0, ye - 0.75f, pw, 1.5f, Palette.Gold);
            }

            // current price line
            float yp = Mathf.Clamp(y(_price), top + 8, h - bot - 8);
            bool upNow = cs[cs.Count - 1].C >= cs[cs.Count - 1].O;
            Color pc = upNow ? Palette.Up : Palette.Down;
            Quad(vh, 0, yp - 0.75f, pw, 1.5f, pc);
            Quad(vh, pw + 1, yp - 9, gut - 3, 18, pc);
        }

        private static void Quad(VertexHelper vh, float x, float y, float w, float h, Color col)
        {
            if (w <= 0 || h <= 0) return;
            int start = vh.currentVertCount;
            vh.AddVert(new Vector3(x, y, 0), col, Vector2.zero);
            vh.AddVert(new Vector3(x, y + h, 0), col, Vector2.zero);
            vh.AddVert(new Vector3(x + w, y + h, 0), col, Vector2.zero);
            vh.AddVert(new Vector3(x + w, y, 0), col, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
