// Exit Liquidity v2 — Unity layer.
// Chunky, tactile buttons (Balatro-feel brief, item 2). Each button is a
// coloured face sitting on a darker lip, like a physical key:
//   enabled  : face raised on its lip, full colour, a touch brighter on hover
//   pressed  : face drops onto the lip and the whole key squashes (wider,
//              shorter), then springs back with a little overshoot on release
//   disabled : face sunk flat, dark panel fill, faded label, no response
// The spring is frame-rate independent and uses unscaled time.
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ExitLiquidity.Unity
{
    [DisallowMultipleComponent]
    public sealed class ButtonFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public const float LipHeight = 6f;      // canvas units of lip under a raised face
        private const float SquashX = 1.05f;    // pressed width
        private const float SquashY = 0.90f;    // pressed height
        private const float Stiffness = 700f;   // spring pull
        private const float Damping = 24f;      // under critical (~53) so it overshoots a little
        private const float ColorTime = 0.10f;  // seconds for a full colour change
        private const float SinkTime = 0.05f;   // seconds for the face to drop onto the lip

        private Button _button;
        private Image _face, _lip;
        private RectTransform _faceRt;
        private Text _label;
        private Color _base;
        private Color _labelColor;
        private bool _hover, _down;
        private Vector2 _scale = new Vector2(1, 1), _vel;
        private float _sink; // 0 raised, 1 flat on the lip
        private Color _faceNow, _lipNow, _labelNow;
        private bool _snapped;

        public void Init(Button button, Image face, Image lip, Text label, Color baseColor, Color labelColor)
        {
            _button = button;
            _face = face;
            _faceRt = face.rectTransform;
            _lip = lip;
            _label = label;
            _base = baseColor;
            _labelColor = labelColor;
            _button.transition = Selectable.Transition.None; // colours handled here
            _snapped = false;
        }

        // Play the press-and-release once without a pointer (keyboard B / S / L).
        public void Pulse()
        {
            if (_button == null || !_button.interactable) return;
            _scale = new Vector2(SquashX, SquashY);
            _sink = 1f;
        }

        void Update()
        {
            if (_button == null) return;
            bool on = _button.interactable;
            if (!on) _down = false;

            Color faceTarget, lipTarget, labelTarget;
            float sinkTarget;
            if (!on)
            {
                faceTarget = Palette.Panel;
                lipTarget = Palette.Panel;
                labelTarget = new Color(Palette.Dim.r, Palette.Dim.g, Palette.Dim.b, 0.45f);
                sinkTarget = 1f;
            }
            else
            {
                faceTarget = _down ? Shade(_base, 0.86f) : (_hover ? Brighten(_base, 0.10f) : _base);
                lipTarget = Shade(_base, 0.50f);
                labelTarget = _labelColor;
                sinkTarget = _down ? 1f : 0f;
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            if (!_snapped)
            {
                _faceNow = faceTarget; _lipNow = lipTarget; _labelNow = labelTarget; _sink = sinkTarget; _snapped = true;
            }
            else
            {
                float k = Mathf.Clamp01(dt / ColorTime);
                _faceNow = Color.Lerp(_faceNow, faceTarget, k);
                _lipNow = Color.Lerp(_lipNow, lipTarget, k);
                _labelNow = Color.Lerp(_labelNow, labelTarget, k);
                _sink = Mathf.MoveTowards(_sink, sinkTarget, dt / SinkTime);
            }
            _face.color = _faceNow;
            _lip.color = _lipNow;
            if (_label != null) _label.color = _labelNow;

            // Face sits LipHeight above the bottom edge; sinking drops it onto the lip.
            float drop = _sink * (LipHeight - 1f);
            _faceRt.offsetMin = new Vector2(0, LipHeight - drop);
            _faceRt.offsetMax = new Vector2(0, -drop);

            // Squash and spring back.
            var target = _down ? new Vector2(SquashX, SquashY) : new Vector2(1, 1);
            _vel = _vel + (new Vector2(target.x - _scale.x, target.y - _scale.y) * Stiffness - _vel * Damping) * dt;
            _scale = _scale + _vel * dt;
            transform.localScale = new Vector3(_scale.x, _scale.y, 1f);
        }

        void OnDisable()
        {
            // Overlay buttons get hidden mid-press; come back clean.
            _down = false; _hover = false; _snapped = false;
            _scale = new Vector2(1, 1); _vel = Vector2.zero;
            transform.localScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData e) { if (_button != null && _button.interactable) _down = true; }
        public void OnPointerUp(PointerEventData e) { _down = false; }
        public void OnPointerEnter(PointerEventData e) { _hover = true; }
        public void OnPointerExit(PointerEventData e) { _hover = false; _down = false; }

        private static Color Shade(Color c, float f) { return new Color(c.r * f, c.g * f, c.b * f, c.a); }
        private static Color Brighten(Color c, float f) { return new Color(c.r + (1 - c.r) * f, c.g + (1 - c.g) * f, c.b + (1 - c.b) * f, c.a); }
    }
}
