// Exit Liquidity v2: Unity layer.
// Shop card feel (powerups/boons brief Dec 18, item 3): a card you can buy
// sits on the table with a slow, slight sway, each card out of step with the
// others. Point at it and it straightens and lifts 8px; leave and it settles.
// Cards you can't afford or already own lie still. Exponential easing only,
// so nothing overshoots or bounces. ButtonFeel still owns the press squash
// (scale); this only touches rotation and position.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ExitLiquidity.Unity
{
    public sealed class ShopCardFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float SwayDeg = 1.2f;
        private const float BobPx = 1.5f;
        private const float LiftPx = 8f;
        private const float Settle = 0.06f; // seconds, exponential time constant

        private RectTransform _rt;
        private Button _button;
        private Vector2 _home;
        private float _phase, _rot, _lift;
        private bool _hover;
        public bool Still; // set by the shop: owned or out of reach

        public void Init(Button button, float phase)
        {
            _button = button;
            _rt = button.GetComponent<RectTransform>();
            _home = _rt.anchoredPosition;
            _phase = phase;
        }

        void Update()
        {
            if (_rt == null) return;
            float t = Time.unscaledTime;
            bool live = !Still && _button != null && _button.interactable;
            float rotTarget = live && !_hover ? SwayDeg * Mathf.Sin(t * 1.6f + _phase) : 0f;
            float liftTarget = live ? (_hover ? LiftPx : BobPx * Mathf.Sin(t * 1.3f + _phase)) : 0f;
            float k = 1f - Mathf.Exp(-Mathf.Min(Time.unscaledDeltaTime, 0.05f) / Settle);
            _rot += (rotTarget - _rot) * k;
            _lift += (liftTarget - _lift) * k;
            _rt.localEulerAngles = new Vector3(0f, 0f, _rot);
            _rt.anchoredPosition = _home + new Vector2(0f, _lift);
        }

        public void OnPointerEnter(PointerEventData e) { _hover = true; }
        public void OnPointerExit(PointerEventData e) { _hover = false; }

        void OnDisable()
        {
            _hover = false;
            _rot = 0f; _lift = 0f;
            if (_rt != null)
            {
                _rt.localEulerAngles = Vector3.zero;
                _rt.anchoredPosition = _home;
            }
        }
    }
}
