// Exit Liquidity v2 — Unity layer.
// Short card sequences on an overlay (Balatro-feel brief, item 1): one big
// line per beat, a quick punch-in as each line lands, tap anywhere to
// advance, SKIP to jump out. Each beat also moves on by itself, so the
// whole sequence stays under the brief's time limit even with no taps.
// Used for the 3-beat intro before the first chart.
using UnityEngine;
using UnityEngine.UI;

namespace ExitLiquidity.Unity
{
    [DisallowMultipleComponent]
    public sealed class BeatCards : MonoBehaviour
    {
        private const float PunchTime = 0.18f;  // seconds for a line to settle
        private const float PunchScale = 1.12f; // how big a line lands before settling
        private const float TapGuard = 0.15f;   // ignore a tap this soon after a beat lands

        private Text _line;
        private Text _dots;
        private string[] _beats;
        private float _perBeat;
        private System.Action _done;
        private int _index;
        private float _t;

        public bool IsPlaying { get { return _beats != null; } }

        public void Init(Text line, Text dots)
        {
            _line = line;
            _dots = dots;
        }

        public void Play(string[] beats, float secondsPerBeat, System.Action done)
        {
            _beats = beats;
            _perBeat = secondsPerBeat;
            _done = done;
            _index = 0;
            ShowBeat();
        }

        // Tap anywhere on the card.
        public void Advance()
        {
            if (_beats == null || _t < TapGuard) return;
            Next();
        }

        // SKIP button, or Escape.
        public void Skip()
        {
            if (_beats == null) return;
            Finish();
        }

        // Leave without running the done callback (MENU mid-intro).
        public void Stop()
        {
            _beats = null;
            _done = null;
        }

        void Update()
        {
            if (_beats == null) return;
            _t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(_t / PunchTime);
            float ease = 1f - (1f - p) * (1f - p); // ease-out
            float s = Mathf.Lerp(PunchScale, 1f, ease);
            _line.rectTransform.localScale = new Vector3(s, s, 1f);
            var c = _line.color; c.a = ease; _line.color = c;
            if (_t >= _perBeat) Next();
        }

        private void Next()
        {
            _index++;
            if (_index >= _beats.Length) Finish();
            else ShowBeat();
        }

        private void ShowBeat()
        {
            _t = 0f;
            _line.text = _beats[_index];
            string d = "";
            for (int i = 0; i < _beats.Length; i++) d += (i == _index ? "●" : "○") + (i < _beats.Length - 1 ? "  " : "");
            _dots.text = d;
        }

        private void Finish()
        {
            var done = _done;
            _beats = null;
            _done = null;
            if (done != null) done();
        }
    }
}
