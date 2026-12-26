// Exit Liquidity v2 — Unity layer.
// Builds the entire UI in code (no scene authoring needed): 480px phone column,
// HUD, candlestick chart, news wire, BUY / LOCK / SELL buttons, and overlays
// for title / layer intro / layer cleared / run end.
// Font: the built-in legacy runtime font (no font assets needed for Phase 0).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using ExitLiquidity.Core;

namespace ExitLiquidity.Unity
{
    public sealed partial class UiBootstrapper : MonoBehaviour
    {
        public CandleChart Chart;
        public Text LayerText, PriceText, EquityText, TargetText, MultText, TimerText, NewsText, InfoText, PopText, PosText;
        public Image TimerFill;
        public Button BuyButton, SellButton, LockButton, MenuButton;
        public GameObject TitleOverlay, IntroOverlay, IntermissionOverlay, EndOverlay, StoryOverlay;
        public BeatCards Story;
        public Juice Juice;
        public Text StoryCardText;
        public TypeLine StoryType;
        private GameObject _storyCard, _storyCardShadow, _lastCardShadow;
        public Text TitleBoardText, IntroTitleText, IntroBodyText, IntermissionText, EndTitleText, EndBodyText;
        public Button IntroGoButton, IntermissionContinueButton, EndAgainButton, EndTitleButton, TitleStartButton;

        private const float TimerWidth = 464f; // timer track width inside the column margins

        private Font _font;
        private Transform _root;
        private float _popTimer;

        public Font Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    if (_font == null)
                    {
                        var fonts = Resources.FindObjectsOfTypeAll<Font>();
                        if (fonts.Length > 0) _font = fonts[0];
                    }
                }
                return _font;
            }
        }

        public void Build(GameManager gm)
        {
            // EventSystem (needed for buttons) if the scene has none.
            if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<GraphicRaycaster>();
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(480, 960);
            scaler.matchWidthOrHeight = 1f; // match height: column always fits vertically

            // Background: animated felt table, faint scanlines, vignette.
            var bg = new GameObject("Background");
            bg.transform.SetParent(canvasGo.transform, false);
            var bgRt = bg.AddComponent<RectTransform>();
            Stretch(bgRt);
            var grain = FullScreenRaw(bg.transform, "FeltGrain", UiArt.FeltGrain, Palette.Felt2);
            var scan = FullScreenRaw(bg.transform, "Scanlines", UiArt.Scanlines, new Color(1, 1, 1, 0.07f));
            FullScreenRaw(bg.transform, "Vignette", UiArt.Vignette, new Color(1, 1, 1, 0.85f));
            bg.AddComponent<FeltBackground>().Init(grain, scan);

            // Safe area: scales the column to fit tall phones, notches and the
            // home bar. Scale 1 at 9:16, so nothing changes on desktop.
            var safe = new GameObject("SafeArea");
            safe.transform.SetParent(canvasGo.transform, false);
            safe.AddComponent<RectTransform>();
            safe.AddComponent<SafeAreaFit>();

            // Centered 480px column
            var root = new GameObject("Root");
            root.transform.SetParent(safe.transform, false);
            var rt = root.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0);
            rt.anchorMax = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(480, 0);
            rt.anchoredPosition = Vector2.zero;
            _root = root.transform;

            // Raised cards on the felt, 8px in from the column edge, with
            // small gaps so each one reads as its own object.
            const float M = 8, W = 480 - 2 * M;
            float y = M; // cursor from top
            // Top bar
            var topBar = Card(root.transform, M, y, W, 52, Palette.Felt);
            LayerText = MakeText(topBar.transform, "LAYER 8", 24, Palette.Cream, TextAnchor.MiddleLeft, new Vector2(14, 0), new Vector2(160, 52), FontStyle.Bold);
            PriceText = MakeText(topBar.transform, "$WAGMI", 24, Palette.Gold, TextAnchor.MiddleLeft, new Vector2(176, 0), new Vector2(210, 52), FontStyle.Bold);
            Lift(LayerText); Lift(PriceText);
            Fit(LayerText, 16); Fit(PriceText, 16); // long tickers and prices shrink rather than wrap
            MenuButton = MakeButton(topBar.transform, "MENU", new Vector2(W - 72, 8), new Vector2(64, 36), Palette.PanelEdge, gm.OnMenu, 16);
            y += 52 + 8;
            // Timer bar
            var timerBg = Panel(root.transform, M, y, W, 10, Palette.Felt2);
            TimerFill = new GameObject("TimerFill").AddComponent<Image>();
            TimerFill.transform.SetParent(timerBg.transform, false);
            TimerFill.color = Palette.Up;
            var tfRt = TimerFill.rectTransform;
            tfRt.anchorMin = new Vector2(0, 0); tfRt.anchorMax = new Vector2(0, 1);
            tfRt.offsetMin = Vector2.zero; tfRt.offsetMax = new Vector2(TimerWidth, 0);
            y += 10 + 8;
            // Score row: bank / target / streak / timer as one glanceable card.
            var score = Card(root.transform, M, y, W, 66, Palette.Panel);
            EquityText = ScoreCell(score.transform, 14, 120, "EQUITY", "$100.00");
            TargetText = ScoreCell(score.transform, 138, 112, "TARGET", "$125.00");
            MultText = ScoreCell(score.transform, 254, 92, "STREAK MULT", "x1.0");
            TimerText = MakeText(score.transform, "45s", 30, Palette.Dim, TextAnchor.MiddleRight, new Vector2(346, 14), new Vector2(104, 38), FontStyle.Bold);
            Lift(TimerText);
            y += 66 + 10;
            // Chart
            var chartPanel = Card(root.transform, M, y, W, 400, Palette.Panel);
            var chartGo = new GameObject("Chart");
            chartGo.transform.SetParent(chartPanel.transform, false);
            // Explicit CanvasRenderer: MaskableGraphic normally requires one,
            // but in Unity 6 the auto-add did not happen and Play flooded
            // MissingComponentException (found in Dom's Dec 16 playtest).
            chartGo.AddComponent<CanvasRenderer>();
            Chart = chartGo.AddComponent<CandleChart>();
            var cRt = Chart.rectTransform;
            cRt.anchorMin = Vector2.zero; cRt.anchorMax = Vector2.one;
            cRt.offsetMin = new Vector2(8, 8); cRt.offsetMax = new Vector2(-8, -8);
            PosText = MakeText(chartPanel.transform, "", 18, Palette.Gold, TextAnchor.UpperLeft, new Vector2(12, 8), new Vector2(320, 26), FontStyle.Bold);
            y += 400 + 10;
            // News wire
            var newsPanel = Card(root.transform, M, y, W, 72, Palette.Panel);
            NewsText = MakeText(newsPanel.transform, "The wire is quiet. Headlines land here before the chart moves.", 18, Palette.Dim, TextAnchor.UpperLeft, new Vector2(12, 8), new Vector2(W - 24, 56));
            Fit(NewsText, 14); // the longest parody headlines shrink a little rather than clip
            y += 72 + 8;
            // Info + pop line, straight on the felt
            InfoText = MakeText(root.transform, "Indicators you buy between layers show up here.", 15, Palette.Dim, TextAnchor.MiddleLeft, new Vector2(16, y), new Vector2(448, 26));
            BuildOwnedRow(root.transform, y);
            y += 26;
            PopText = MakeText(root.transform, "", 24, Palette.Up, TextAnchor.MiddleCenter, new Vector2(0, y), new Vector2(480, 34), FontStyle.Bold);
            y += 34;
            // Buttons
            var btnRow = Container(root.transform, 0, y, 480, 104);
            BuyButton = MakeButton(btnRow.transform, "BUY\nALL IN", new Vector2(8, 4), new Vector2(144, 96), Palette.Up, gm.OnBuy, 26);
            LockButton = MakeButton(btnRow.transform, "LOCK IN", new Vector2(168, 4), new Vector2(144, 96), Palette.Gold, gm.OnLock, 28);
            SellButton = MakeButton(btnRow.transform, "SELL\nALL OUT", new Vector2(328, 4), new Vector2(144, 96), Palette.Down, gm.OnSell, 26);
            y += 104 + 6;
            var foot = MakeText(root.transform, "EXIT LIQUIDITY v2 — Unity rebuild · Phase 0", 13, Palette.Dim, TextAnchor.MiddleCenter, new Vector2(0, y), new Vector2(480, 24));

            // Overlays (children of the 480px column so modals stay centered)
            TitleOverlay = MakeOverlay(_root, "TitleOverlay");
            MakeText(TitleOverlay.transform, "EXIT\nLIQUIDITY", 64, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0, 70), new Vector2(480, 170), FontStyle.Bold);
            MakeText(TitleOverlay.transform, "TRADE THE CHARTS. ESCAPE THE SIMULATION.", 17, Palette.Gold, TextAnchor.MiddleCenter, new Vector2(0, 258), new Vector2(480, 26));
            MakeText(TitleOverlay.transform, "8 LAYERS · 45-SECOND RUNS", 14, Palette.Dim, TextAnchor.MiddleCenter, new Vector2(0, 286), new Vector2(480, 22));
            MakeText(TitleOverlay.transform, "BUY ALL IN to go long. SELL ALL OUT to close.\nHit the equity target before time runs out, then LOCK IN.\nEscape all 8 layers.", 16, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0, 340), new Vector2(480, 90));
            TitleStartButton = MakeButton(TitleOverlay.transform, "START RUN", new Vector2(130, 460), new Vector2(220, 60), Palette.Up, gm.OnStartRunFromTitle, 28);
            TitleBoardText = MakeText(TitleOverlay.transform, "", 15, Palette.Dim, TextAnchor.UpperCenter, new Vector2(0, 560), new Vector2(480, 220));

            // Story cards (3-beat intro). The whole card is one tap target;
            // SKIP sits on top of it in the corner.
            StoryOverlay = MakeOverlay(_root, "StoryOverlay");
            var tapGo = new GameObject("TapToAdvance");
            tapGo.transform.SetParent(StoryOverlay.transform, false);
            var tapImg = tapGo.AddComponent<Image>();
            tapImg.color = new Color(0, 0, 0, 0); // invisible, still takes clicks
            Stretch(tapImg.rectTransform);
            var tapBtn = tapGo.AddComponent<Button>();
            tapBtn.transition = Selectable.Transition.None;
            var storyLine = MakeText(StoryOverlay.transform, "", 38, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(30, 300), new Vector2(420, 260), FontStyle.Bold);
            storyLine.raycastTarget = false;
            storyLine.rectTransform.pivot = new Vector2(0.5f, 0.5f); // punch-in scales from the middle
            storyLine.rectTransform.anchoredPosition = new Vector2(30 + 210, -(300 + 130));
            var shadow = storyLine.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.6f);
            shadow.effectDistance = new Vector2(0, -3);
            var dots = MakeText(StoryOverlay.transform, "", 22, Palette.Dim, TextAnchor.MiddleCenter, new Vector2(0, 600), new Vector2(480, 30));
            dots.raycastTarget = false;
            var hint = MakeText(StoryOverlay.transform, "TAP TO CONTINUE", 16, Palette.Dim, TextAnchor.MiddleCenter, new Vector2(0, 640), new Vector2(480, 24));
            hint.raycastTarget = false;
            Story = StoryOverlay.AddComponent<BeatCards>();
            Story.Init(storyLine, dots);
            tapBtn.onClick.AddListener(Story.Advance);
            MakeButton(StoryOverlay.transform, "SKIP", new Vector2(384, 16), new Vector2(80, 40), Palette.PanelEdge, Story.Skip, 18, FontStyle.Bold);

            IntroOverlay = MakeOverlay(_root, "IntroOverlay");
            IntroTitleText = MakeText(IntroOverlay.transform, "", 36, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0, 110), new Vector2(480, 100), FontStyle.Bold);
            IntroBodyText = MakeText(IntroOverlay.transform, "", 19, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0, 260), new Vector2(480, 180));
            IntroGoButton = MakeButton(IntroOverlay.transform, "OPEN THE CHART", new Vector2(110, 520), new Vector2(260, 64), Palette.Up, gm.OnBeginLevel, 24);

            IntermissionOverlay = MakeOverlay(_root, "IntermissionOverlay");
            // Story card on top of the cleared stats: types out, tap to finish.
            var interTap = new GameObject("TapToFinish");
            interTap.transform.SetParent(IntermissionOverlay.transform, false);
            var interTapImg = interTap.AddComponent<Image>();
            interTapImg.color = new Color(0, 0, 0, 0);
            Stretch(interTapImg.rectTransform);
            var interTapBtn = interTap.AddComponent<Button>();
            interTapBtn.transition = Selectable.Transition.None;
            var storyCard = Card(IntermissionOverlay.transform, 24, 56, 432, 118, Palette.Panel);
            storyCard.GetComponent<Image>().raycastTarget = false;
            _storyCard = storyCard;
            _storyCardShadow = _lastCardShadow;
            StoryCardText = MakeText(storyCard.transform, "", 23, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(16, 8), new Vector2(400, 102), FontStyle.Bold);
            StoryCardText.raycastTarget = false;
            Lift(StoryCardText);
            StoryType = StoryCardText.gameObject.AddComponent<TypeLine>();
            StoryType.Init(StoryCardText);
            interTapBtn.onClick.AddListener(StoryType.Complete);
            IntermissionText = MakeText(IntermissionOverlay.transform, "", 18, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0, 186), new Vector2(480, 110));
            IntermissionText.raycastTarget = false;
            BuildShop(IntermissionOverlay.transform, 306);
            IntermissionContinueButton = MakeButton(IntermissionOverlay.transform, "NEXT LAYER", new Vector2(120, 584), new Vector2(240, 64), Palette.Up, gm.OnContinue, 24);

            EndOverlay = MakeOverlay(_root, "EndOverlay");
            EndTitleText = MakeText(EndOverlay.transform, "", 54, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0, 110), new Vector2(480, 90), FontStyle.Bold);
            EndBodyText = MakeText(EndOverlay.transform, "", 19, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0, 260), new Vector2(480, 220));
            EndAgainButton = MakeButton(EndOverlay.transform, "PLAY AGAIN", new Vector2(70, 540), new Vector2(170, 60), Palette.Up, gm.OnStartRun, 22);
            EndTitleButton = MakeButton(EndOverlay.transform, "TITLE", new Vector2(260, 540), new Vector2(150, 60), Palette.PanelEdge, gm.OnTitle, 22);

            // Effects layer on top of everything, overlays included, so a
            // LOCK IN burst plays over the layer-cleared card as it fades in.
            var fxGo = new GameObject("Fx");
            fxGo.transform.SetParent(_root, false);
            var fxRt = fxGo.AddComponent<RectTransform>();
            Stretch(fxRt);
            var flashGo = new GameObject("Flash");
            flashGo.transform.SetParent(fxGo.transform, false);
            var flash = flashGo.AddComponent<Image>();
            flash.color = new Color(0, 0, 0, 0);
            flash.raycastTarget = false;
            Stretch(flash.rectTransform);
            Juice = root.AddComponent<Juice>();
            Juice.Init(rt, fxRt, flash, Font);

            // Texts that get punched scale around a sensible point.
            RePivot(EquityText.rectTransform, new Vector2(0f, 0.5f));
            RePivot(PopText.rectTransform, new Vector2(0.5f, 0.5f));
        }

        public void Refresh(GameSession s)
        {
            if (s == null || s.Level == null) return;
            var def = s.Level.Def;
            LayerText.text = "LAYER " + def.DisplayNumber + " OF 8";
            PriceText.text = def.Ticker + " " + Core.Money.FormatPrice(s.Market.Price);
            double eq = s.Level.Equity(s.Market.Price);
            EquityText.text = Core.Money.Format(eq);
            EquityText.color = eq >= s.Level.Target ? Palette.Up : (eq < s.Level.Start * 0.999 ? Palette.Down : Palette.Cream);
            EquityJuice(s, eq);
            TargetText.text = Core.Money.Format(s.Level.Target);
            MultText.text = "x" + Core.TradingEngine.StreakMultiplier(s.Run).ToString("0.0");
            int left = System.Math.Max(0, s.TicksLeft);
            TimerText.text = (left / 10) + "s";
            TimerFill.rectTransform.offsetMax = new Vector2(TimerWidth * left / s.Level.DurationTicks, 0);
            TimerFill.color = left <= 50 ? Palette.Down : Palette.Up;

            PosText.text = s.Level.Pos != null
                ? (s.Level.Pos.Dir == 1 ? "LONG " : "SHORT ") + s.Level.Pos.Lev + "x @ " + Core.Money.FormatPrice(s.Level.Pos.Entry)
                : "";
            // A button only looks live when pressing it does something:
            // BUY does nothing while already long, SELL nothing while already short.
            bool playing = s.Mode == SessionMode.Playing;
            int dir = s.Level.Pos != null ? s.Level.Pos.Dir : 0;
            LockButton.interactable = s.CanLockIn(); // ButtonFeel shows the quiet fill when off
            BuyButton.interactable = playing && dir != 1;
            SellButton.interactable = playing && dir != -1;

            RefreshOwned(s);

            Chart.SetData(s.Level.Candles, s.Level.Cur,
                s.Level.Pos != null ? s.Level.Pos.Entry : 0, s.Level.Pos != null, s.Market.Price);

            if (_popTimer > 0)
            {
                _popTimer -= Time.unscaledDeltaTime;
                if (_popTimer <= 0) PopText.text = "";
            }
        }

        public void ShowPop(string title, string sub, string kind)
        {
            PopText.text = title + (string.IsNullOrEmpty(sub) ? "" : "  " + sub);
            PopText.color = kind == "down" ? Palette.Down : kind == "blue" ? Palette.Blue : kind == "gold" ? Palette.Gold : Palette.Up;
            _popTimer = 1.6f;
            if (Juice != null) Juice.PunchScale(PopText.transform, kind == "down" ? 0.2f : 0.3f);
        }

        // Number pops on equity changes: while a level is live, every 1% of the
        // starting bank that equity moves floats up off the EQUITY value
        // (green up, red down), at most a few a second. A single-frame swing
        // of 4% or more also shakes the screen a little.
        private LevelSession _eqLevel;
        private double _lastEq, _eqAcc;
        private float _eqCooldown;
        private const double PopStep = 0.01, SwingStep = 0.04;
        private const float PopGap = 0.30f;

        private void EquityJuice(GameSession s, double eq)
        {
            if (Juice == null) return;
            if (!ReferenceEquals(_eqLevel, s.Level) || s.Mode != SessionMode.Playing)
            {
                _eqLevel = s.Level; _lastEq = eq; _eqAcc = 0; _eqCooldown = 0;
                return;
            }
            double unit = System.Math.Max(0.01, s.Level.Start);
            double d = eq - _lastEq;
            _lastEq = eq;
            _eqAcc += d;
            if (System.Math.Abs(d) >= unit * SwingStep) Juice.Shake(6f, 0.25f);
            _eqCooldown -= Time.unscaledDeltaTime;
            if (_eqCooldown > 0 || System.Math.Abs(_eqAcc) < unit * PopStep) return;
            bool up = _eqAcc > 0;
            Juice.FloatText((up ? "+" : "-") + Core.Money.Format(System.Math.Abs(_eqAcc)), up ? Palette.Up : Palette.Down,
                EquityText.rectTransform.TransformPoint(new Vector3(70f, 0f, 0f)), 22);
            Juice.PunchScale(EquityText.transform, 0.14f);
            _eqAcc = 0;
            _eqCooldown = PopGap;
        }

        public void AddNews(string text, bool fake)
        {
            NewsText.text = (fake ? "[FAKE] " : "") + text;
            NewsText.color = fake ? Palette.Gold : Palette.Cream;
        }

        public void HideOverlays()
        {
            Fader(TitleOverlay).Hide();
            Fader(IntroOverlay).Hide();
            Fader(IntermissionOverlay).Hide();
            Fader(EndOverlay).Hide();
            Fader(StoryOverlay).Hide();
        }

        public void ShowStory(string[] beats, float secondsPerBeat, System.Action done)
        {
            HideOverlays();
            Fader(StoryOverlay).Show();
            Story.Play(beats, secondsPerBeat, done);
        }

        public void ShowTitle(List<BoardEntry> board)
        {
            HideOverlays();
            Fader(TitleOverlay).Show();
            string t = "TOP RUNS ON THIS DEVICE\n\n";
            if (board.Count == 0)
            {
                t += "No runs yet. Be the first to escape.";
            }
            else
            {
                for (int i = 0; i < board.Count; i++)
                {
                    var b = board[i];
                    t += "#" + (i + 1) + "  " + b.layers + "/8" + (b.won ? " ESCAPED" : "") + "  ·  " + Core.Money.Format(b.bank) + "\n";
                }
            }
            TitleBoardText.text = t;
        }

        public void ShowIntro(LevelDef def, double start, double target, int layerNumber, string chips, int seconds)
        {
            HideOverlays();
            Fader(IntroOverlay).Show();
            IntroTitleText.text = "LAYER " + layerNumber + " OF 8 · " + def.Ticker + "\n" + def.DisplayName;
            IntroBodyText.text = def.Lore + "\n\n" + chips + "\nTurn " + Core.Money.Format(start) + " into " + Core.Money.Format(target) + " in " + seconds + " seconds.";
        }

        public void ShowIntermission(LevelClearedEvent e, GameSession s)
        {
            int credits = s.Run.Credits;
            RollShop(s);
            HideOverlays();
            Fader(IntermissionOverlay).Show();
            string line = StoryCopy.For(e.LevelIndex);
            _storyCard.SetActive(line.Length > 0);
            _storyCardShadow.SetActive(line.Length > 0);
            StoryType.Play(line);
            IntermissionText.text = "LAYER " + (8 - e.LevelIndex) + " CLEARED\n\nBank " + Core.Money.Format(e.Bank) + " against a " + Core.Money.Format(e.Target) + " target.\nAlpha earned: +" + e.CreditsEarned + " (total " + credits + ").";
        }

        public void ShowEnd(RunEndedEvent e, int rank)
        {
            HideOverlays();
            Fader(EndOverlay).Show();
            EndTitleText.text = e.Won ? "ESCAPED" : "MARGIN CALLED";
            EndBodyText.text = (e.Won ? "You escaped all 8 layers. The terminal resets. So do you." : "The terminal resets. So do you.")
                + "\n\nLayers cleared: " + e.LayersCleared + " of 8\nFinal bankroll: " + Core.Money.Format(e.Bank)
                + "\nTrades closed: " + e.Trades + "\nBest single trade: " + Core.Money.Format(e.Best)
                + "\nRun seed: " + e.Seed.ToString("X8")
                + (rank > 0 ? "\nNEW #" + rank + " — TOP RUN ON THIS DEVICE" : "");
        }

        // ---- builders ----
        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private GameObject Panel(Transform parent, float x, float yTop, float w, float h, Color color)
        {
            var go = new GameObject("Panel");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            Place(img.rectTransform, x, yTop, w, h);
            return go;
        }

        // A raised card: rounded fill, hairline border, soft drop shadow.
        private GameObject Card(Transform parent, float x, float yTop, float w, float h, Color color)
        {
            var sh = new GameObject("CardShadow");
            sh.transform.SetParent(parent, false);
            var si = sh.AddComponent<Image>();
            si.sprite = UiArt.RoundedCard;
            si.type = Image.Type.Sliced;
            si.color = new Color(0, 0, 0, 0.45f);
            si.raycastTarget = false;
            Place(si.rectTransform, x, yTop + 4, w, h);
            _lastCardShadow = sh;

            var go = Panel(parent, x, yTop, w, h, color);
            go.name = "Card";
            var img = go.GetComponent<Image>();
            img.sprite = UiArt.RoundedCard;
            img.type = Image.Type.Sliced;
            var edge = go.AddComponent<Outline>();
            edge.effectColor = new Color(Palette.PanelEdge.r, Palette.PanelEdge.g, Palette.PanelEdge.b, 0.9f);
            edge.effectDistance = new Vector2(1.5f, -1.5f);
            return go;
        }

        // Layout-only parent with no fill, so the felt shows through.
        private GameObject Container(Transform parent, float x, float yTop, float w, float h)
        {
            var go = new GameObject("Group");
            go.transform.SetParent(parent, false);
            Place(go.AddComponent<RectTransform>(), x, yTop, w, h);
            return go;
        }

        private static RawImage FullScreenRaw(Transform parent, string name, Texture tex, Color tint)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var raw = go.AddComponent<RawImage>();
            raw.texture = tex;
            raw.color = tint;
            raw.raycastTarget = false;
            Stretch(raw.rectTransform);
            return raw;
        }

        // Change a rect's pivot without moving it on screen.
        private static void RePivot(RectTransform rt, Vector2 pivot)
        {
            var old = rt.pivot;
            var size = rt.sizeDelta;
            rt.pivot = pivot;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x + (pivot.x - old.x) * size.x, rt.anchoredPosition.y + (pivot.y - old.y) * size.y);
        }

        private static void Place(RectTransform rt, float x, float yTop, float w, float h)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -yTop);
            rt.sizeDelta = new Vector2(w, h);
        }

        private Text MakeText(Transform parent, string content, int size, Color color, TextAnchor anchor, Vector2 pos, Vector2 sizeDelta, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = Font;
            t.text = content;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(pos.x, -pos.y); // pos.y = distance from top
            rt.sizeDelta = sizeDelta;
            return t;
        }

        // Chunky type sits on a hard drop shadow, so it reads printed on, not drawn.
        private static void Lift(Text t)
        {
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.55f);
            sh.effectDistance = new Vector2(0, -2);
        }

        private static void Fit(Text t, int minSize)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = minSize;
            t.resizeTextMaxSize = t.fontSize;
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private Text ScoreCell(Transform parent, float x, float width, string label, string value)
        {
            MakeText(parent, label, 13, Palette.Dim, TextAnchor.UpperLeft, new Vector2(x, 6), new Vector2(width, 18), FontStyle.Bold);
            var v = MakeText(parent, value, 28, Palette.Cream, TextAnchor.UpperLeft, new Vector2(x, 24), new Vector2(width, 36), FontStyle.Bold);
            // Long balances shrink to fit the column instead of wrapping out of the card.
            Fit(v, 16);
            Lift(v);
            return v;
        }

        private Button MakeButton(Transform parent, string label, Vector2 pos, Vector2 size, Color bg, UnityAction onClick, int fontSize = 22, FontStyle style = FontStyle.Bold)
        {
            // A key: the root is the darker lip (and takes the clicks), the
            // coloured face is a child that sits on it, the label rides the face.
            var go = new GameObject("Button");
            go.transform.SetParent(parent, false);
            var lip = go.AddComponent<Image>();
            lip.sprite = UiArt.RoundedCard;
            lip.type = Image.Type.Sliced;
            lip.color = bg;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = lip;
            btn.onClick.AddListener(onClick);
            var rt = lip.rectTransform;
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            // Centre pivot so the squash happens around the middle.
            // Same on-screen rect as before: pos is still the top-left corner.
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(pos.x + size.x / 2f, -(pos.y + size.y / 2f)); // pos.y = distance from top
            rt.sizeDelta = size;

            var faceGo = new GameObject("Face");
            faceGo.transform.SetParent(go.transform, false);
            var face = faceGo.AddComponent<Image>();
            face.sprite = UiArt.RoundedCard;
            face.type = Image.Type.Sliced;
            face.color = bg;
            face.raycastTarget = false; // the lip takes the clicks
            Stretch(face.rectTransform);

            // Label on its own object: Image and Text are both Graphics and
            // can't share one GameObject's CanvasRenderer.
            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(faceGo.transform, false);
            var t = labelGo.AddComponent<Text>();
            t.font = Font;
            t.text = label;
            t.fontSize = fontSize;
            t.fontStyle = style;
            // Dark ink on bright fills, eggshell on the quiet panel fill.
            Color labelColor = bg == Palette.PanelEdge ? Palette.Cream : Palette.Ink;
            t.color = labelColor;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.lineSpacing = 0.9f;
            Stretch(t.rectTransform);

            go.AddComponent<ButtonFeel>().Init(btn, face, lip, t, bg, labelColor);
            return btn;
        }

        public static void Pulse(Button b)
        {
            if (b == null) return;
            var feel = b.GetComponent<ButtonFeel>();
            if (feel != null) feel.Pulse();
        }

        private GameObject MakeOverlay(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = Palette.Overlay;
            Stretch(img.rectTransform);
            go.AddComponent<CanvasGroup>();
            go.AddComponent<OverlayFader>().HideImmediate();
            return go;
        }

        private static OverlayFader Fader(GameObject overlay)
        {
            return overlay.GetComponent<OverlayFader>();
        }
    }
}
