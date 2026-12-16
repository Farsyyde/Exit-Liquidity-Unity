// Exit Liquidity v2 — Unity layer.
// Types a line out a few characters at a time (story cards, item 3).
// Tap to finish it at once. Fast enough that a two-line card is fully on
// screen in about a second and a half.
using UnityEngine;
using UnityEngine.UI;

namespace ExitLiquidity.Unity
{
    [DisallowMultipleComponent]
    public sealed class TypeLine : MonoBehaviour
    {
        private const float CharsPerSecond = 48f;

        private Text _text;
        private string _full = "";
        private float _shown;

        public bool IsTyping { get { return _shown < _full.Length; } }

        public void Init(Text text) { _text = text; }

        public void Play(string line)
        {
            _full = line ?? "";
            _shown = 0f;
            _text.text = "";
        }

        public void Complete()
        {
            _shown = _full.Length;
            _text.text = _full;
        }

        void Update()
        {
            if (_text == null || !IsTyping) return;
            _shown = Mathf.Min(_full.Length, _shown + CharsPerSecond * Time.unscaledDeltaTime);
            _text.text = _full.Substring(0, (int)_shown);
        }
    }
}
