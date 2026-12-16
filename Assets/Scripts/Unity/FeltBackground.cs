// Exit Liquidity v2 — Unity layer.
// Animated table background (Balatro-feel brief, item 2): felt grain that
// drifts very slowly, faint scanlines that roll down like an old CRT, and a
// vignette that darkens the corners. All three sit behind the HUD cards and
// never take clicks.
using UnityEngine;
using UnityEngine.UI;

namespace ExitLiquidity.Unity
{
    public sealed class FeltBackground : MonoBehaviour
    {
        private const float GrainTile = 96f;     // canvas units per grain tile
        private const float ScanPitch = 3f;      // canvas units per scanline
        private const float DriftSpeed = 0.012f; // grain tiles per second
        private const float RollSpeed = 0.35f;   // scanlines per second

        private RawImage _grain, _scan;
        private RectTransform _rt;

        public void Init(RawImage grain, RawImage scan)
        {
            _grain = grain;
            _scan = scan;
            _rt = GetComponent<RectTransform>();
        }

        void Update()
        {
            if (_grain == null || _rt == null) return;
            var size = _rt.rect;
            float w = Mathf.Max(1f, size.width), h = Mathf.Max(1f, size.height);
            float t = Time.unscaledTime;
            // slow diagonal drift with a gentle sway, so the felt breathes
            float ox = t * DriftSpeed + Mathf.Sin(t * 0.21f) * 0.03f;
            float oy = t * DriftSpeed * 0.6f;
            _grain.uvRect = new Rect(ox, oy, w / GrainTile, h / GrainTile);
            _scan.uvRect = new Rect(0, -t * RollSpeed, 1, h / ScanPitch);
        }
    }
}
