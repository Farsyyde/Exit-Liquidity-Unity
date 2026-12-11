// Exit Liquidity v2 — Unity layer.
// Screen transitions (super-premium brief, prompt 4): overlays fade in over
// 0.2s and out over 0.15s instead of cutting. A hiding overlay stops taking
// clicks at once, so the HUD under it is usable the moment it starts fading.
using UnityEngine;

namespace ExitLiquidity.Unity
{
    [DisallowMultipleComponent]
    public sealed class OverlayFader : MonoBehaviour
    {
        public const float FadeInTime = 0.20f;
        public const float FadeOutTime = 0.15f;

        private CanvasGroup _group;
        private float _target;

        private CanvasGroup Group
        {
            get
            {
                if (_group == null)
                {
                    _group = GetComponent<CanvasGroup>();
                    if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
                }
                return _group;
            }
        }

        public bool IsShowing { get { return gameObject.activeSelf && _target > 0f; } }

        public void Show()
        {
            if (!gameObject.activeSelf)
            {
                Group.alpha = 0f;
                gameObject.SetActive(true);
            }
            _target = 1f;
            Group.interactable = true;
            Group.blocksRaycasts = true;
        }

        public void Hide()
        {
            _target = 0f;
            Group.interactable = false;
            Group.blocksRaycasts = false;
            if (!gameObject.activeSelf) Group.alpha = 0f;
        }

        public void HideImmediate()
        {
            Hide();
            Group.alpha = 0f;
            gameObject.SetActive(false);
        }

        void Update()
        {
            var g = Group;
            float time = _target > g.alpha ? FadeInTime : FadeOutTime;
            g.alpha = Mathf.MoveTowards(g.alpha, _target, Time.unscaledDeltaTime / time);
            if (_target <= 0f && g.alpha <= 0f) gameObject.SetActive(false);
        }
    }
}
