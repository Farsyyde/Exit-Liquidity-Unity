// Exit Liquidity v2 — Unity layer.
// GameManager: owns the GameSession, drives the 100ms tick accumulator,
// wires session events to the UI and audio, and exposes the button actions.
using UnityEngine;
using ExitLiquidity.Core;

namespace ExitLiquidity.Unity
{
    public sealed class GameManager : MonoBehaviour
    {
        private GameSession _session;
        private UiBootstrapper _ui;
        private AudioController _audio;
        private BuildFx _fx;
        private float _accMs;
        private int _lastTickBeepLeft = -1;
        private bool _started;

        // 3-beat intro before the first chart (Balatro-feel brief, item 1).
        // Copy is Dom's, word for word. Each beat moves on after 3.2s if
        // nobody taps, so the whole thing is under 10s.
        private static readonly string[] IntroBeats =
        {
            "You start at Layer 8, <color=#fe5f55>THE BOTTOM</color>.\nEight layers between you and <color=#4bc292>REALITY</color>.",
            "45 seconds a layer.\n<color=#4bc292>BUY</color> low, <color=#fe5f55>SELL</color> high,\n<color=#f5b83d>LOCK IN</color> to keep what you made.",
            "Clear the target to climb.\nMiss it and the market keeps you.",
        };
        private const float IntroSecondsPerBeat = 3.2f;

        void Awake()
        {
            _audio = gameObject.AddComponent<AudioController>();
            _ui = gameObject.AddComponent<UiBootstrapper>();
            try
            {
                _ui.Build(this);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[ExitLiquidity] UiBootstrapper.Build threw — UI is incomplete. See exception below.");
                Debug.LogException(e);
                throw;
            }
            _fx = gameObject.AddComponent<BuildFx>();
            _fx.Init(_ui, _audio);
            _ui.OnIndicatorBought = (d, at) =>
            {
                // Unlock-style win: coin sound, gold sparks off the card, the name floats up.
                _audio.ShopBuySound();
                _ui.Juice.Burst(at, Palette.Gold, 24);
                _ui.Juice.FloatText("UNLOCKED: " + d.Name.ToUpperInvariant(), Palette.Gold, at, 24);
            };
            NewAttractSession();
            _started = true;
        }

        private void NewAttractSession()
        {
            _session = new GameSession(GameSession.NewSeed());
            Subscribe(_session);
            _session.StartAttract();
            _ui.ShowTitle(LocalBoard.Read());
            _ui.AddNews("The wire is quiet. Headlines land here before the chart moves.", false);
        }

        private void Subscribe(GameSession s)
        {
            s.OnHeadline += h =>
            {
                _ui.AddNews(ParodyHeadlines.Rewrite(h.Text, s.Level != null ? s.Level.Def.Ticker : null), h.Fake);
                _audio.HeadlineSound(false);
                _fx.OnHeadline(s, h.Fake);
            };
            s.OnTradeClosed += r => _fx.OnClosed(s, r);
            s.OnPop += p =>
            {
                _ui.ShowPop(p.Title, p.Sub, p.Kind);
                if (p.Title == "LIQUIDATED")
                {
                    _ui.Juice.Shake(16f, 0.5f);
                    _ui.Juice.Flash(Palette.Down, 0.25f, 0.4f);
                }
            };
            s.OnLevelCleared += e =>
            {
                if (!e.Locked) _audio.ClearSound(); // LOCK IN already played its sting
                _ui.ShowIntermission(e, s);
            };
            s.OnRunEnded += e =>
            {
                if (e.Won) _audio.WinSound(s.Run.Streak); else _audio.LoseSound();
                if (!e.Won)
                {
                    // Margin called: the hardest hit in the game.
                    _ui.Juice.Shake(18f, 0.6f);
                    _ui.Juice.Flash(Palette.Down, 0.3f, 0.45f);
                }
                int rank = LocalBoard.Record(e.Won, e.LayersCleared, e.Bank, e.Trades, e.Best, e.Seed);
                _ui.ShowEnd(e, rank);
            };
        }

        void Update()
        {
            if (_session == null) return;
            // 100ms ticks, capped accumulator like the web game (max 400ms catch-up).
            _accMs += Mathf.Min(Time.unscaledDeltaTime * 1000f, 400f);
            while (_accMs >= GameSession.TickMs)
            {
                _accMs -= GameSession.TickMs;
                _session.Tick();
            }

            // Timer tension: a tick every second for the last 10s, climbing in
            // pitch and volume. The ambient hum runs only while a layer is live.
            bool live = _session.Mode == SessionMode.Playing;
            _audio.SetHum(live);
            _audio.SetMusic(live, live ? _session.TicksLeft / 10f : 0f);
            if (live)
            {
                int left = _session.TicksLeft;
                if (left <= 100 && left > 0 && left % 10 == 0 && left != _lastTickBeepLeft)
                {
                    _lastTickBeepLeft = left;
                    _audio.TensionTick(left / 10);
                }
            }

            _ui.Refresh(_session);
        }

        // ---- button actions (also called from InputController) ----
        // START RUN on the title screen: the 3-beat intro, then the layer card.
        // PLAY AGAIN on the end screen goes straight to the layer card.
        public void OnStartRunFromTitle()
        {
            _fx.Clear();
            _session.StartRun();
            _audio.BuySound();
            _ui.ShowStory(IntroBeats, IntroSecondsPerBeat, ShowIntroForCurrentLevel);
        }

        // Tap / Space on a story card, Escape to skip it.
        public void OnAdvanceStory()
        {
            if (_ui.Story != null) _ui.Story.Advance();
            if (_ui.StoryType != null) _ui.StoryType.Complete();
        }
        public void OnSkipStory() { if (_ui.Story != null) _ui.Story.Skip(); }

        public void OnStartRun()
        {
            _fx.Clear();
            _session.StartRun();
            ShowIntroForCurrentLevel();
            _audio.BuySound();
        }

        public void OnBeginLevel()
        {
            _ui.HideOverlays();
            _session.BeginLevel();
            _fx.OnLevelBegin(_session);
        }

        // Every press that does something answers with its sound: BUY while
        // flat or short, SELL while flat or long (same rule as the keys' live state).
        public void OnBuy() { Press(1); }
        public void OnSell() { Press(-1); }

        private void Press(int dir)
        {
            // Ape Mode holds a fresh trade for 2s: the close does nothing, so
            // say why on the build shelf instead of playing the trade sound.
            if (_session.Mode == SessionMode.Playing && _session.Level != null && _session.Level.Pos != null
                && _session.Level.Pos.Dir != dir && _session.ApeLocked())
            {
                _fx.OnApeLocked(_session);
                return;
            }
            if (PressDoesSomething(dir)) { if (dir == 1) _audio.BuySound(); else _audio.SellSound(); }
            bool wasFlat = _session.Level != null && _session.Level.Pos == null;
            if (dir == 1) _session.PressBuy(); else _session.PressSell();
            if (wasFlat && _session.Level != null && _session.Level.Pos != null) _fx.OnOpened(_session, _session.Level.Pos);
        }

        private bool PressDoesSomething(int dir)
        {
            if (_session.Mode != SessionMode.Playing || _session.Level == null) return false;
            if (_session.Level.Pos == null) return dir == 1 || _session.Run.Has("short"); // SELL while flat opens a short only with Short Seller
            return _session.Level.Pos.Dir != dir;
        }

        public void OnLock()
        {
            if (_session.CanLockIn())
            {
                _session.PressLock();
                _audio.LockSound();
                // LOCK IN should feel like a win: gold sparks, a warm flash, a nudge.
                _ui.Juice.Burst(_ui.LockButton.transform.position, Palette.Gold, 40);
                _ui.Juice.Flash(Palette.Gold, 0.22f, 0.35f);
                _ui.Juice.Shake(5f, 0.2f);
            }
        }

        // Keyboard versions also play the key's press animation.
        public void KeyBuy() { UiBootstrapper.Pulse(_ui.BuyButton); OnBuy(); }
        public void KeySell() { UiBootstrapper.Pulse(_ui.SellButton); OnSell(); }
        public void KeyLock() { UiBootstrapper.Pulse(_ui.LockButton); OnLock(); }

        public void OnContinue()
        {
            _session.AdvanceToNextLevel();
            ShowIntroForCurrentLevel();
        }

        public void OnMenu()
        {
            if (_ui.Story != null) _ui.Story.Stop(); // drop a running intro without opening the layer card
            _fx.Clear();
            _session.QuitToTitle();
            _ui.ShowTitle(LocalBoard.Read());
            _ui.AddNews("The wire is quiet. Headlines land here before the chart moves.", false);
        }

        public void OnTitle()
        {
            OnMenu();
        }

        private void ShowIntroForCurrentLevel()
        {
            var def = _session.Level.Def;
            string chips = "";
            if (def.HasRug) chips += "[RUGS ENABLED] ";
            if (def.FakeChance >= 0.3) chips += "[FAKE NEWS " + Mathf.RoundToInt((float)(def.FakeChance * 100)) + "%] ";
            if (def.HasHunter) chips += "[BOSS: THE MARKET MAKER] ";
            _ui.ShowIntro(def, _session.Level.Start, _session.Level.Target, def.DisplayNumber, chips, _session.Level.DurationTicks / 10);
        }
    }
}
