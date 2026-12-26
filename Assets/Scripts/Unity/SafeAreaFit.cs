// Exit Liquidity v2 — Unity layer.
// Keeps the 480-wide phone column inside the screen's safe area on real phones.
//
// The UI is laid out for a 480x960 column and the CanvasScaler matches height,
// so the column always fits vertically at 9:16. Modern phones are taller than
// that (about 9:19.5), which leaves the canvas only about 440 units wide, so the
// column's sides would be cut off. Notches, camera holes and the home bar would
// also sit on top of the top bar and the BUY / LOCK / SELL keys.
//
// This sits between the Canvas and the column's Root. It scales the whole
// column down (never up) until it fits inside Screen.safeArea, and centres it
// there. The felt background stays full screen behind it. At 9:16 with no
// insets (desktop, WebGL, the Fellowship recording) the scale is exactly 1 and
// nothing moves. Juice shakes Root's own position, which is untouched here.
//
// It also asks for 60 fps on phones: Android and iOS default to 30, which
// makes the chart glide and the juice look choppy.
using UnityEngine;

namespace ExitLiquidity.Unity
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFit : MonoBehaviour
    {
        // The layout's design size, in canvas units.
        public float ColumnWidth = 480f;

        private RectTransform _rt;
        private Canvas _canvas;
        private Rect _lastSafe;
        private Vector2Int _lastScreen;
        private float _lastCanvasScale = -1f;

        void Awake()
        {
            _rt = GetComponent<RectTransform>();
            _canvas = GetComponentInParent<Canvas>();
            if (Application.isMobilePlatform) Application.targetFrameRate = 60;
        }

        void Start() { Apply(true); }

        void Update() { Apply(false); }

        private void Apply(bool force)
        {
            if (_rt == null) return;
            float cs = _canvas != null ? _canvas.scaleFactor : 1f;
            if (cs <= 0f) return;
            Rect safe = Screen.safeArea;
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (!force && safe == _lastSafe && screen == _lastScreen && Mathf.Approximately(cs, _lastCanvasScale)) return;
            _lastSafe = safe; _lastScreen = screen; _lastCanvasScale = cs;
            if (screen.x <= 0 || screen.y <= 0) return;

            // Everything below is in canvas units.
            float canvasW = screen.x / cs, canvasH = screen.y / cs;
            float left = safe.xMin / cs;
            float right = (screen.x - safe.xMax) / cs;
            float bottom = safe.yMin / cs;
            float top = (screen.y - safe.yMax) / cs;
            float safeW = Mathf.Max(1f, canvasW - left - right);
            float safeH = Mathf.Max(1f, canvasH - top - bottom);

            float s = Mathf.Min(1f, safeW / ColumnWidth, safeH / canvasH);

            // Stretch over the whole canvas, then scale about the centre and
            // move the centre to the middle of the safe area.
            _rt.anchorMin = Vector2.zero;
            _rt.anchorMax = Vector2.one;
            _rt.pivot = new Vector2(0.5f, 0.5f);
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
            _rt.localScale = new Vector3(s, s, 1f);
            _rt.anchoredPosition = new Vector2((left - right) * 0.5f, (bottom - top) * 0.5f);
        }
    }
}
