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
    public sealed class UiBootstrapper : MonoBehaviour
    {
        public CandleChart Chart;
        public Text LayerText, PriceText, EquityText, TargetText, MultText, TimerText, NewsText, InfoText, PopText, PosText;
        public Image TimerFill;
        public Button BuyButton, SellButton, LockButton, MenuButton;
        public GameObject TitleOverlay, IntroOverlay, IntermissionOverlay, EndOverlay, StoryOverlay;
        public BeatCards Story;
        public Text TitleBoardText, IntroTitleText, IntroBodyText, IntermissionText, EndTitleText, EndBodyText;
        public Button IntroGoButton, IntermissionContinueButton, EndAgainButton, EndTitleButton, TitleStartButton;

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

            // Background
            var bg = new GameObject("Background");
            bg.transform.SetParent(canvasGo.transform, false);
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = Palette.Felt2;
            Stretch(bgImg.rectTransform);

            // Centered 480px column
            var root = new GameObject("Root");
            root.transform.SetParent(canvasGo.transform, false);
            var rt = root.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0);
            rt.anchorMax = new Vector2(0.5f, 1);
            rt.sizeDelta = new Vector2(480, 0);
            rt.anchoredPosition = Vector2.zero;
            _root = root.transform;

            float y = 0; // cursor from top
            // Top bar
            var topBar = Panel(root.transform, 0, y, 480, 44, Palette.Felt);
            LayerText = MakeText(topBar.transform, "LAYER 8", 22, Palette.Cream, TextAnchor.MiddleLeft, new Vector2(8, 0), new Vector2(165, 44), FontStyle.Bold);
            PriceText = MakeText(topBar.transform, "$WAGMI", 22, Palette.Gold, TextAnchor.MiddleLeft, new Vector2(180, 0), new Vector2(225, 44), FontStyle.Bold);
            MenuButton = MakeButton(topBar.transform, "MENU", new Vector2(420, 4), new Vector2(52, 36), Palette.PanelEdge, gm.OnMenu);
            y += 44;
            // Timer bar
            var timerBg = Panel(root.transform, 0, y, 480, 8, Palette.Panel);
            TimerFill = new GameObject("TimerFill").AddComponent<Image>();
            TimerFill.transform.SetParent(timerBg.transform, false);
            TimerFill.color = Palette.Up;
            var tfRt = TimerFill.rectTransform;
            tfRt.anchorMin = new Vector2(0, 0); tfRt.anchorMax = new Vector2(0, 1);
            tfRt.offsetMin = Vector2.zero; tfRt.offsetMax = new Vector2(480, 0);
            y += 8;
            // Score row — a distinct elevated surface so bank/target/streak/timer
            // read as one glanceable block, not more background.
            var score = Panel(root.transform, 0, y, 480, 56, Palette.Panel);
            EquityText = ScoreCell(score.transform, 8, 112, "EQUITY", "$100.00");
            TargetText = ScoreCell(score.transform, 128, 112, "TARGET", "$125.00");
            MultText = ScoreCell(score.transform, 248, 100, "STREAK MULT", "x1.0");
            TimerText = MakeText(score.transform, "45s", 20, Palette.Dim, TextAnchor.MiddleRight, new Vector2(356, 12), new Vector2(116, 32), FontStyle.Bold);
            y += 56;
            // Chart
            var chartPanel = Panel(root.transform, 0, y, 480, 300, Palette.Panel);
            var chartGo = new GameObject("Chart");
            chartGo.transform.SetParent(chartPanel.transform, false);
            // Explicit CanvasRenderer: MaskableGraphic normally requires one,
            // but in Unity 6 the auto-add did not happen and Play flooded
            // MissingComponentException (found in Dom's Dec 16 playtest).
            chartGo.AddComponent<CanvasRenderer>();
            Chart = chartGo.AddComponent<CandleChart>();
            var cRt = Chart.rectTransform;
            cRt.anchorMin = Vector2.zero; cRt.anchorMax = Vector2.one;
            cRt.offsetMin = new Vector2(6, 6); cRt.offsetMax = new Vector2(-6, -6);
            PosText = MakeText(chartPanel.transform, "", 16, Palette.Gold, TextAnchor.UpperLeft, new Vector2(8, 4), new Vector2(300, 24));
            y += 300;
            // News wire
            var newsPanel = Panel(root.transform, 0, y, 480, 64, Palette.Panel);
            NewsText = MakeText(newsPanel.transform, "The wire is quiet. Headlines land here before the chart moves.", 16, Palette.Dim, TextAnchor.UpperLeft, new Vector2(8, 4), new Vector2(464, 56));
            y += 64;
            // Info + pop line
            var infoPanel = Panel(root.transform, 0, y, 480, 30, Palette.Felt2);
            InfoText = MakeText(infoPanel.transform, "Indicators and items you buy between levels show up here.", 14, Palette.Dim, TextAnchor.MiddleLeft, new Vector2(8, 0), new Vector2(464, 30));
            y += 30;
            PopText = MakeText(root.transform, "", 18, Palette.Up, TextAnchor.MiddleCenter, new Vector2(0, y), new Vector2(480, 28));
            y += 28;
            // Buttons
            var btnRow = Panel(root.transform, 0, y, 480, 84, Palette.Felt2);
            BuyButton = MakeButton(btnRow.transform, "BUY\nALL IN", new Vector2(8, 6), new Vector2(140, 72), Palette.Up, gm.OnBuy);
            LockButton = MakeButton(btnRow.transform, "LOCK IN", new Vector2(170, 6), new Vector2(140, 72), Palette.Gold, gm.OnLock);
            SellButton = MakeButton(btnRow.transform, "SELL\nALL OUT", new Vector2(332, 6), new Vector2(140, 72), Palette.Down, gm.OnSell);
            y += 84;
            var foot = MakeText(root.transform, "EXIT LIQUIDITY v2 — Unity rebuild · Phase 0", 13, Palette.Dim, TextAnchor.MiddleCenter, new Vector2(0, y), new Vector2(480, 24));

            // Overlays (children of the 480px column so modals stay centered)
            TitleOverlay = MakeOverlay(_root, "TitleOverlay");
            MakeText(TitleOverlay.transform, "EXIT\nLIQUIDITY", 64, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0, 70), new Vector2(480, 170), FontStyle.Bold);
            MakeText(TitleOverlay.transform, "TRADE THE CHARTS. ESCAPE THE SIMULATION.", 17, Palette.Gold, TextAnchor.MiddleCenter, new Vector2(0, 258), new Vector2(480, 26));
            MakeText(TitleOverlay.transform, "8 LAYERS · 45-SECOND RUNS", 14, Palette.Dim, TextAnchor.MiddleCenter, new Vector2(0, 286), new Vector2(480, 22));
            MakeText(TitleOverlay.transform, "BUY ALL IN to go long. SELL ALL OUT to close.\nHit the equity target before time runs out, then LOCK IN.\nEscape all 8 layers.", 16, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0, 340), new Vector2(480, 90));
            TitleStartButton = MakeButton(TitleOverlay.transform, "START RUN", new Vector2(130, 460), new Vector2(220, 60), Palette.Up, gm.OnStartRunFromTitle, 23, FontStyle.Bold);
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
            IntroTitleText = MakeText(IntroOverlay.transform, "", 34, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0, 120), new Vector2(480, 80));
            IntroBodyText = MakeText(IntroOverlay.transform, "", 17, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0, 260), new Vector2(480, 180));
            IntroGoButton = MakeButton(IntroOverlay.transform, "OPEN THE CHART", new Vector2(140, 520), new Vector2(200, 56), Palette.Up, gm.OnBeginLevel);

            IntermissionOverlay = MakeOverlay(_root, "IntermissionOverlay");
            IntermissionText = MakeText(IntermissionOverlay.transform, "", 20, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0, 300), new Vector2(480, 200));
            IntermissionContinueButton = MakeButton(IntermissionOverlay.transform, "NEXT LAYER", new Vector2(140, 540), new Vector2(200, 56), Palette.Up, gm.OnContinue);

            EndOverlay = MakeOverlay(_root, "EndOverlay");
            EndTitleText = MakeText(EndOverlay.transform, "", 44, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0, 120), new Vector2(480, 80));
            EndBodyText = MakeText(EndOverlay.transform, "", 18, Palette.Cream, TextAnchor.MiddleCenter, new Vector2(0, 260), new Vector2(480, 220));
            EndAgainButton = MakeButton(EndOverlay.transform, "PLAY AGAIN", new Vector2(90, 540), new Vector2(130, 52), Palette.Up, gm.OnStartRun);
            EndTitleButton = MakeButton(EndOverlay.transform, "TITLE", new Vector2(260, 540), new Vector2(130, 52), Palette.PanelEdge, gm.OnTitle);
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
            TargetText.text = Core.Money.Format(s.Level.Target);
            MultText.text = "x" + Core.TradingEngine.StreakMultiplier(s.Run).ToString("0.0");
            int left = System.Math.Max(0, s.TicksLeft);
            TimerText.text = (left / 10) + "s";
            TimerFill.rectTransform.offsetMax = new Vector2(480f * left / s.Level.DurationTicks, 0);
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

        public void ShowIntermission(LevelClearedEvent e, int credits)
        {
            HideOverlays();
            Fader(IntermissionOverlay).Show();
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
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -yTop);
            rt.sizeDelta = new Vector2(w, h);
            return go;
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

        private Text ScoreCell(Transform parent, float x, float width, string label, string value)
        {
            MakeText(parent, label, 12, Palette.Dim, TextAnchor.UpperLeft, new Vector2(x, 4), new Vector2(width, 18));
            return MakeText(parent, value, 22, Palette.Cream, TextAnchor.UpperLeft, new Vector2(x, 22), new Vector2(width, 30), FontStyle.Bold);
        }

        private Button MakeButton(Transform parent, string label, Vector2 pos, Vector2 size, Color bg, UnityAction onClick, int fontSize = 20, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject("Button");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            // Centre pivot so the press scale shrinks toward the middle.
            // Same on-screen rect as before: pos is still the top-left corner.
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(pos.x + size.x / 2f, -(pos.y + size.y / 2f)); // pos.y = distance from top
            rt.sizeDelta = size;

            // Label on a child object: Image and Text are both Graphics and
            // can't share one GameObject's CanvasRenderer without fighting
            // over its mesh.
            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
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
            t.raycastTarget = false; // the fill takes the clicks
            Stretch(t.rectTransform);

            go.AddComponent<ButtonFeel>().Init(btn, img, t, bg, labelColor);
            return btn;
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
