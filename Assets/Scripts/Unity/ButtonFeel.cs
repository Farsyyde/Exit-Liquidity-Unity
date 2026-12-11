// Exit Liquidity v2 — Unity layer.
// Button states + press feedback (super-premium brief, prompt 3).
// Owns the button's fill and label color so every state reads clearly:
//   enabled  : its own color, a touch dimmed at rest
//   hover    : full brightness
//   pressed  : darker fill and a quick scale to 96%
//   disabled : quiet panel fill, faded label, no hover or press response
// Motion is fast and subtle (about 80-120ms), never bouncy.
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ExitLiquidity.Unity
{
    [DisallowMultipleComponent]
    public sealed class ButtonFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private const float PressedScale = 0.96f;
        private const float ScaleTime = 0.08f;  // seconds for a full press / release
        private const float ColorTime = 0.12f;  // seconds for a full color change

        private Button _button;
        private Image _fill;
        private Text _label;
        private Color _base;
        private Color _labelColor;
        private bool _hover, _down;
        private float _scale = 1f;
        private Color _fillNow, _labelNow;
        private bool _snapped;

        public void Init(Button button, Image fill, Text label, Color baseColor, Color labelColor)
        {
            _button = button;
            _fill = fill;
            _label = label;
            _base = baseColor;
            _labelColor = labelColor;
            _button.transition = Selectable.Transition.None; // colors handled here
            _snapped = false;
        }

        void Update()
        {
            if (_button == null) return;
            bool on = _button.interactable;
            if (!on) _down = false;

            Color fillTarget, labelTarget;
            if (!on)
            {
                fillTarget = Palette.PanelEdge;
                labelTarget = new Color(_labelColor.r, _labelColor.g, _labelColor.b, 0.4f);
                if (_labelColor.r < 0.5f) labelTarget = new Color(Palette.Dim.r, Palette.Dim.g, Palette.Dim.b, 0.55f); // dark ink is unreadable on the quiet fill
            }
            else if (_down)
            {
                fillTarget = Shade(_base, 0.80f);
                labelTarget = _labelColor;
            }
            else
            {
                fillTarget = _hover ? _base : Shade(_base, 0.92f);
                labelTarget = _labelColor;
            }

            float dt = Time.unscaledDeltaTime;
            if (!_snapped)
            {
                _fillNow = fillTarget; _labelNow = labelTarget; _snapped = true;
            }
            else
            {
                float k = Mathf.Clamp01(dt / ColorTime);
                _fillNow = Color.Lerp(_fillNow, fillTarget, k);
                _labelNow = Color.Lerp(_labelNow, labelTarget, k);
            }
            _fill.color = _fillNow;
            if (_label != null) _label.color = _labelNow;

            float target = _down ? PressedScale : 1f;
            _scale = Mathf.MoveTowards(_scale, target, dt * (1f - PressedScale) / ScaleTime);
            transform.localScale = new Vector3(_scale, _scale, 1f);
        }

        void OnDisable()
        {
            // Overlay buttons get hidden mid-press; come back clean.
            _down = false; _hover = false; _scale = 1f; _snapped = false;
            transform.localScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData e) { if (_button != null && _button.interactable) _down = true; }
        public void OnPointerUp(PointerEventData e) { _down = false; }
        public void OnPointerEnter(PointerEventData e) { _hover = true; }
        public void OnPointerExit(PointerEventData e) { _hover = false; _down = false; }

        private static Color Shade(Color c, float f) { return new Color(c.r * f, c.g * f, c.b * f, c.a); }
    }
}
