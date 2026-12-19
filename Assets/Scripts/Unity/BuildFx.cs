// Exit Liquidity v2: Unity layer.
// Build activation feedback (powerups/boons brief Dec 18, item 2).
// Decides when an owned indicator fired and plays it: the card on the build
// shelf lights and punches, a chip sound, and a tag on the chart naming what
// fired and what it paid ("DIP SNIPER +$12.40"). Fires from one trade play
// one after another, 0.18s apart, with the sound climbing, so a trade that
// sets off three cards counts up instead of landing as one blur.
//
// Sources, all read-only:
//   trade closes   GameSession.OnTradeClosed -> CloseResult.Fired (Core)
//   trade opens    the new Position (Snipe / Whale flags, leverage, fees)
//   headlines      Insider flagging a planted headline
//   layer start    Level.Drop / Loan / Drained, Time Dilation
//   Ape lock       a close pressed while Ape Mode holds the trade
// Always-on effects (leverage, MEV, funding, short) only light their card on
// open, with no sound or tag, so the chart doesn't fill with noise.
using System.Collections.Generic;
using UnityEngine;
using ExitLiquidity.Core;

namespace ExitLiquidity.Unity
{
    public sealed class BuildFx : MonoBehaviour
    {
        private const float Gap = 0.18f;        // between fires in one burst
        private const float StepReset = 0.45f;  // quiet time before the pitch climb restarts

        private struct Pending
        {
            public string Id;
            public string Label;
            public Color Col;
            public bool Bad;
            public bool Sparks;
            public float Delay;
        }

        private readonly Queue<Pending> _queue = new Queue<Pending>();
        private UiBootstrapper _ui;
        private AudioController _audio;
        private GameSession _session;
        private float _wait, _quiet;
        private int _step;

        public void Init(UiBootstrapper ui, AudioController audio)
        {
            _ui = ui;
            _audio = audio;
        }

        public void Clear()
        {
            _queue.Clear();
            _wait = 0f;
            _step = 0;
        }

        // ---- sources ----

        public void OnClosed(GameSession s, CloseResult r)
        {
            _session = s;
            if (r == null || r.Fired == null) return;
            foreach (var f in r.Fired)
            {
                string name = Name(f.Id);
                switch (f.Id)
                {
                    case "stop": Enqueue(f.Id, name + " GOT YOU OUT", Palette.Cream, false, false); break;
                    case "copium": Enqueue(f.Id, name + " KEPT YOUR STREAK", Palette.Cream, false, false); break;
                    case "tax": Enqueue(f.Id, name + " +1 ALPHA", Palette.Gold, false, true); break;
                    case "martin": Enqueue(f.Id, name + " x2 " + Plus(r.Profit * f.Mult), Palette.Up, false, true); break;
                    default:
                        string grew = f.Grew ? " GREW" : "";
                        Enqueue(f.Id, name + grew + " " + Plus(r.Profit * f.Mult), f.Grew ? Palette.Gold : Palette.Up, false, true);
                        break;
                }
            }
        }

        public void OnOpened(GameSession s, Position p)
        {
            _session = s;
            if (p == null) return;
            var run = s.Run;
            // always-on effects: a quiet light, no sound or tag
            if (run.Has("lev2")) _ui.FireSlot("lev2");
            if (run.Has("lev5")) _ui.FireSlot("lev5");
            if (run.Has("mev")) _ui.FireSlot("mev");
            if (run.Has("funding")) _ui.FireSlot("funding");
            if (p.Dir == -1 && run.Has("short")) _ui.FireSlot("short");
            if (run.Has("ape")) _ui.FireSlot("ape");
            // a bonus that will pay on a green close
            if (p.Snipe) Enqueue("sniper", Name("sniper") + " ARMED", Palette.Cream, false, false);
            if (p.Whale && run.Has("whale")) Enqueue("whale", Name("whale") + " ARMED", Palette.Cream, false, false);
        }

        public void OnApeLocked(GameSession s)
        {
            _session = s;
            Enqueue("ape", Name("ape") + " HOLDS IT 2s", Palette.Down, true, false);
        }

        public void OnHeadline(GameSession s, bool fake)
        {
            _session = s;
            if (s.Mode != SessionMode.Playing || !s.Run.Has("insider")) return;
            if (fake) Enqueue("insider", Name("insider") + ": PLANTED STORY", Palette.Gold, false, false);
            else _ui.FireSlot("insider"); // every headline came early: a quiet light
        }

        public void OnLevelBegin(GameSession s)
        {
            _session = s;
            var lv = s.Level;
            if (lv == null) return;
            const float afterFade = 0.3f; // let the layer card fade first
            float d = afterFade;
            if (lv.Drained != null)
            {
                Enqueue("sticky", Name("sticky") + " DRAINED " + Name(lv.Drained), Palette.Down, true, false, d);
                d = 0f;
            }
            if (lv.Drop > 0) { Enqueue("airdrop", Name("airdrop") + " " + Plus(lv.Drop), Palette.Up, false, true, d); d = 0f; }
            if (lv.Loan > 0) { Enqueue("devwallet", Name("devwallet") + " LOAN " + Money.Format(lv.Loan), Palette.Down, true, false, d); d = 0f; }
            if (s.Run.Has("time")) Enqueue("time", Name("time") + " +12s", Palette.Cream, false, false, d);
        }

        // ---- queue ----

        private void Enqueue(string id, string label, Color col, bool bad, bool sparks, float delay = 0f)
        {
            _queue.Enqueue(new Pending { Id = id, Label = label, Col = col, Bad = bad, Sparks = sparks, Delay = delay });
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_queue.Count == 0)
            {
                _quiet += dt;
                if (_quiet > StepReset) _step = 0;
                return;
            }
            _quiet = 0f;
            // Nothing to show once the layer is over: the card covers the chart.
            if (_session != null && _session.Mode != SessionMode.Playing) { Clear(); return; }
            _wait -= dt;
            if (_wait > 0f) return;
            var p = _queue.Peek();
            if (p.Delay > 0f) { _wait = p.Delay; p.Delay = 0f; _queue.Dequeue(); RequeueFront(p); return; }
            _queue.Dequeue();
            Play(p);
            _wait = Gap;
        }

        // Queue has no push-front; rebuild with p first (bursts are a handful long).
        private void RequeueFront(Pending p)
        {
            var rest = _queue.ToArray();
            _queue.Clear();
            _queue.Enqueue(p);
            foreach (var x in rest) _queue.Enqueue(x);
        }

        private void Play(Pending p)
        {
            bool onShelf = _ui.FireSlot(p.Id);
            double price = _session != null && _session.Market != null ? _session.Market.Price : 0;
            if (_ui.Tags != null) _ui.Tags.Show(p.Label, p.Col, price);
            _audio.FireSound(_step++, p.Bad);
            if (p.Sparks && onShelf && _ui.Juice != null)
            {
                var at = _ui.SlotPosition(p.Id);
                if (at.HasValue) _ui.Juice.Burst(at.Value, Palette.Gold, 6);
            }
        }

        // ---- text ----

        private static string Name(string id)
        {
            var d = GameData.FindIndicator(id);
            return d != null ? d.Name.ToUpperInvariant() : id.ToUpperInvariant();
        }

        private static string Plus(double amount)
        {
            if (amount < 0) amount = 0;
            return "+" + Money.Format(amount);
        }
    }
}
