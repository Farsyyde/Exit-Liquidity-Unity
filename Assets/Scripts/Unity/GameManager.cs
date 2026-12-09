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
        private float _accMs;
        private int _lastTickBeepLeft = -1;
        private bool _started;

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
                _ui.AddNews(h.Text, h.Fake);
                _audio.HeadlineSound(false);
            };
            s.OnPop += p => _ui.ShowPop(p.Title, p.Sub, p.Kind);
            s.OnLevelCleared += e =>
            {
                _audio.ClearSound();
                _ui.ShowIntermission(e, s.Run.Credits);
            };
            s.OnRunEnded += e =>
            {
                if (e.Won) _audio.WinSound(s.Run.Streak); else _audio.LoseSound();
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

            // Low-time warning beeps (last 5s, every second), like the web game.
            if (_session.Mode == SessionMode.Playing)
            {
                int left = _session.TicksLeft;
                if (left <= 50 && left > 0 && left % 10 == 0 && left != _lastTickBeepLeft)
                {
                    _lastTickBeepLeft = left;
                    _audio.TickSound();
                }
            }

            _ui.Refresh(_session);
        }

        // ---- button actions (also called from InputController) ----
        public void OnStartRun()
        {
            _session.StartRun();
            ShowIntroForCurrentLevel();
            _audio.BuySound();
        }

        public void OnBeginLevel()
        {
            _ui.HideOverlays();
            _session.BeginLevel();
        }

        public void OnBuy()
        {
            if (_session.Level.Pos == null) _audio.BuySound();
            _session.PressBuy();
        }

        public void OnSell()
        {
            if (_session.Level.Pos == null) _audio.SellSound();
            _session.PressSell();
        }

        public void OnLock()
        {
            if (_session.CanLockIn())
            {
                _session.PressLock();
                _audio.LockSound();
            }
        }

        public void OnContinue()
        {
            _session.AdvanceToNextLevel();
            ShowIntroForCurrentLevel();
        }

        public void OnMenu()
        {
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
