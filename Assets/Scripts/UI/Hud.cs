using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MonsterAttackTD
{
    /// <summary>
    /// The whole on-screen UI, built in code for the prototype: gold and lives, wave counter,
    /// tower bar, Start Wave, pause and 2x, the selected tower panel, and the win and lose screens.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        static readonly Color PanelColor = new Color(0.08f, 0.09f, 0.12f, 0.88f);
        static readonly Color ButtonColor = new Color(0.22f, 0.26f, 0.34f, 1f);
        static readonly Color AccentColor = new Color(0.85f, 0.55f, 0.15f, 1f);
        static readonly Color GoldColor = new Color(1f, 0.84f, 0.3f);
        static readonly Color LivesColor = new Color(1f, 0.45f, 0.45f);

        public Canvas Canvas { get; private set; }

        GameManager gm;
        Font font;

        Text goldText, livesText, waveText, phaseText, toastText;
        Button startWaveButton, fastButton, pauseButton;
        Text fastLabel;
        readonly List<(Button button, Image image, TowerData data)> towerButtons = new List<(Button, Image, TowerData)>();

        GameObject selectedPanel;
        Text selectedText;
        Button sellButton;
        Button upgradeButton;
        Text upgradeLabel;
        Button muteButton;
        Text muteLabel;
        GameObject topBar, bottomBar;
        GameObject titleOverlay, howToPanel;
        TitleParade parade;
        Text sellLabel;
        Text targetLabel;
        RectTransform spawnLabel, cityLabel;
        Text cityLabelText;

        GameObject pauseOverlay;
        GameObject endOverlay;
        float toastTime;

        void Start()
        {
            gm = GameManager.Instance;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();
            BuildTopBar();
            BuildBottomBar();
            BuildSelectedPanel();
            BuildWorldLabels();
            BuildToast();
            BuildPauseOverlay();
            gm.Announce += ShowToast;
            gm.TitleClosed += OnTitleClosed;
            BuildTitle();
            if (!gm.AtTitle) ShowToast("Place towers beside the path, then press Start Wave");
        }

        void OnDestroy()
        {
            if (gm != null)
            {
                gm.Announce -= ShowToast;
                gm.TitleClosed -= OnTitleClosed;
            }
        }

        void Update()
        {
            bool atTitle = gm.AtTitle;
            titleOverlay.SetActive(atTitle);
            topBar.SetActive(!atTitle);
            bottomBar.SetActive(!atTitle);
            spawnLabel.gameObject.SetActive(!atTitle);
            cityLabel.gameObject.SetActive(!atTitle);
            if (atTitle)
            {
                var kb = Keyboard.current;
                if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) StartGame();
                selectedPanel.SetActive(false);
                pauseOverlay.SetActive(false);
                return;
            }

            muteLabel.text = Sfx.Muted ? "Muted  [M]" : "Sound  [M]";
            muteButton.image.color = Sfx.Muted ? new Color(0.45f, 0.2f, 0.2f) : ButtonColor;

            goldText.text = $"Gold  {gm.Gold}";
            livesText.text = $"Lives  {gm.Lives}";
            waveText.text = $"Wave {Mathf.Max(gm.WaveNumber, 0)} of {gm.TotalWaves}";
            phaseText.text = gm.State == GameState.Fighting ? "Monsters incoming!"
                : gm.State == GameState.Building ? (gm.WaveNumber == 0 ? "Build your defenses" : "Build phase")
                : "";

            startWaveButton.interactable = gm.CanStartWave && !gm.Paused;
            fastLabel.text = gm.FastForward ? "2x  [F]" : "1x  [F]";
            fastButton.image.color = gm.FastForward ? AccentColor : ButtonColor;

            foreach (var (button, image, data) in towerButtons)
            {
                button.interactable = gm.CanAfford(data.cost) && !gm.IsOver;
                image.color = gm.Build.Placing == data ? AccentColor : ButtonColor;
            }

            var sel = gm.Build.Selected;
            selectedPanel.SetActive(sel != null && !gm.IsOver);
            if (sel != null)
            {
                selectedText.text = $"{sel.Data.displayName}  <color=#FFD54D>Lv {sel.Level}/{sel.Data.maxLevel}</color>\n<size=20>Damage {sel.Damage:0.#}  Range {sel.Range:0.#}  Rate {sel.Data.fireRate:0.##}/s</size>";
                if (sel.CanUpgrade)
                {
                    float next = sel.Data.DamageAt(sel.Level + 1);
                    upgradeLabel.text = $"Upgrade  [U]\n<size=20><color=#FFD54D>{sel.Data.UpgradeCost} gold</color>  dmg {next:0.#}</size>";
                }
                else upgradeLabel.text = "Max level";
                upgradeButton.interactable = gm.Build.CanUpgradeSelected;
                sellLabel.text = $"Sell  +{gm.Build.SellValue(sel)}";
                targetLabel.text = $"<size=18>TARGET  [T]</size>\n{sel.Targeting}";
            }

            RefreshWorldLabels();
            cityLabelText.text = $"YOUR CITY  <color=#FF8080>♥ {gm.Lives}</color>";

            pauseOverlay.SetActive(gm.Paused);
            if (gm.IsOver && endOverlay == null) BuildEndOverlay();

            if (toastTime > 0f)
            {
                toastTime -= Time.unscaledDeltaTime;
                var c = toastText.color;
                toastText.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(toastTime));
            }
        }

        void ShowToast(string message)
        {
            toastText.text = message;
            toastTime = 3f;
        }

        // ---------- Layout ----------

        void BuildCanvas()
        {
            Canvas = gameObject.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 10;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
        }

        void BuildTopBar()
        {
            var bar = Panel("Top Bar", transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 80), PanelColor);

            goldText = Label("Gold", bar, 34, TextAnchor.MiddleLeft, GoldColor);
            Place(goldText.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(30, 0), new Vector2(240, 0));
            livesText = Label("Lives", bar, 34, TextAnchor.MiddleLeft, LivesColor);
            Place(livesText.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(280, 0), new Vector2(240, 0));

            waveText = Label("Wave", bar, 36, TextAnchor.UpperCenter, Color.white);
            Place(waveText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(500, -14));
            phaseText = Label("Phase", bar, 20, TextAnchor.LowerCenter, new Color(1, 1, 1, 0.7f));
            Place(phaseText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(500, -14));

            pauseButton = MakeButton("Pause", bar, "Pause  [P]", 24, () => gm.TogglePause(), out _);
            Place(pauseButton.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(170, 56));
            fastButton = MakeButton("Speed", bar, "1x  [F]", 24, () => gm.ToggleFastForward(), out fastLabel);
            Place(fastButton.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-210, 0), new Vector2(150, 56));
            muteButton = MakeButton("Mute", bar, "Sound  [M]", 24, () => Sfx.Muted = !Sfx.Muted, out muteLabel);
            Place(muteButton.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-376, 0), new Vector2(170, 56));
            topBar = bar.gameObject;
        }

        void BuildBottomBar()
        {
            var bar = Panel("Bottom Bar", transform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 96), PanelColor);
            bottomBar = bar.gameObject;

            float x = 24;
            for (int i = 0; i < gm.Level.towers.Count; i++)
            {
                var data = gm.Level.towers[i];
                var button = MakeButton(data.displayName, bar, $"{data.displayName}  [{i + 1}]\n<color=#FFD54D>{data.cost} gold</color>", 24,
                    () => gm.Build.TogglePlacing(data), out _);
                var rt = button.GetComponent<RectTransform>();
                Place(rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + 64, 0), new Vector2(200, 76));

                // Little coloured swatch so the button matches the tower on the map.
                var swatch = new GameObject("Swatch", typeof(RectTransform), typeof(Image));
                swatch.transform.SetParent(rt, false);
                swatch.GetComponent<Image>().color = data.topColor;
                Place(swatch.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(48, 48));

                towerButtons.Add((button, button.image, data));
                x += 64 + 200 + 24;
            }

            startWaveButton = MakeButton("Start Wave", bar, "Start Wave  [Space]", 30, () => gm.StartWave(), out _);
            startWaveButton.image.color = new Color(0.2f, 0.55f, 0.3f);
            Place(startWaveButton.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(340, 76));

            var hint = Label("Hint", bar, 18, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.55f));
            hint.text = "Click a placed tower to upgrade it, change its target or sell it.  Right-click or Esc cancels.  Hold Shift to place several.";
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(hint.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(120, 0), new Vector2(-1240, 0));
        }

        void BuildSelectedPanel()
        {
            var panel = Panel("Selected Tower", transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 112), new Vector2(990, 96), PanelColor);
            selectedPanel = panel.gameObject;
            selectedText = Label("Info", panel, 28, TextAnchor.MiddleLeft, Color.white);
            Place(selectedText.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(-630, 0));

            // Targeting: click to cycle First -> Last -> Strongest (right-click goes back).
            var target = MakeButton("Targeting", panel, "", 26, () => gm.Build.CycleSelectedTargeting(1), out targetLabel);
            Place(target.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-414, 0), new Vector2(190, 72));

            upgradeButton = MakeButton("Upgrade", panel, "Upgrade", 26, () => gm.Build.UpgradeSelected(), out upgradeLabel);
            upgradeButton.image.color = new Color(0.25f, 0.45f, 0.65f);
            Place(upgradeButton.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-212, 0), new Vector2(190, 72));
            targetLabel.lineSpacing = 0.9f;

            sellButton = MakeButton("Sell", panel, "Sell", 26, () => gm.Build.SellSelected(), out sellLabel);
            sellButton.image.color = new Color(0.6f, 0.25f, 0.2f);
            Place(sellButton.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(186, 72));
            selectedPanel.SetActive(false);
        }

        /// <summary>Labels that follow the spawn cave and the city on screen.</summary>
        void BuildWorldLabels()
        {
            spawnLabel = Tag("Spawn Label", "MONSTERS", new Color(0.55f, 0.15f, 0.65f, 0.92f), out _);
            cityLabel = Tag("City Label", "YOUR CITY", new Color(0.15f, 0.25f, 0.55f, 0.92f), out cityLabelText);
        }

        RectTransform Tag(string name, string text, Color background, out Text label)
        {
            var rt = Panel(name, transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(10, 40), background);
            rt.GetComponent<Image>().raycastTarget = false;
            rt.SetAsFirstSibling(); // behind the bars and overlays
            label = Label("Text", rt, 22, TextAnchor.MiddleCenter, Color.white);
            label.text = text;
            Place(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var fitter = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            fitter.padding = new RectOffset(14, 14, 4, 4);
            fitter.childControlWidth = fitter.childControlHeight = true;
            rt.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            return rt;
        }

        /// <summary>Moves the MONSTERS and YOUR CITY tags over the cave and the castle.</summary>
        public void RefreshWorldLabels()
        {
            PlaceWorldLabel(spawnLabel, gm.Map.SpawnPosition + new Vector3(0.15f, 1.15f));
            PlaceWorldLabel(cityLabel, gm.Map.CityPosition + new Vector3(0, 1.05f));
        }

        void PlaceWorldLabel(RectTransform label, Vector3 world)
        {
            var cam = Camera.main;
            if (cam == null) return;
            // Viewport coordinates (0-1) map straight onto the full-screen canvas, whatever the resolution.
            Vector3 v = cam.WorldToViewportPoint(world);
            var size = ((RectTransform)transform).rect.size;
            label.anchoredPosition = new Vector2((v.x - 0.5f) * size.x, (v.y - 0.5f) * size.y);
        }

        void BuildToast()
        {
            toastText = Label("Toast", transform, 34, TextAnchor.MiddleCenter, Color.white);
            toastText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
            toastText.raycastTarget = false;
            Place(toastText.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(1200, 60));
        }

        void BuildPauseOverlay()
        {
            var overlay = Panel("Pause Overlay", transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.55f));
            pauseOverlay = overlay.gameObject;
            var title = Label("Title", overlay, 72, TextAnchor.MiddleCenter, Color.white);
            title.text = "Paused";
            Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(800, 100));
            var resume = MakeButton("Resume", overlay, "Resume  [P]", 32, () => gm.SetPaused(false), out _);
            Place(resume.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(300, 80));
            pauseOverlay.SetActive(false);
        }

        void BuildEndOverlay()
        {
            bool won = gm.State == GameState.Won;
            var overlay = Panel("End Overlay", transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.7f));
            endOverlay = overlay.gameObject;

            var box = Panel("Box", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 440), PanelColor);
            var title = Label("Title", box, 76, TextAnchor.MiddleCenter, won ? GoldColor : LivesColor);
            title.text = won ? "City Saved!" : "The City Has Fallen";
            Place(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(0, 100));

            var details = Label("Details", box, 34, TextAnchor.MiddleCenter, Color.white);
            details.text = won
                ? $"Lives left: {gm.Lives} of {gm.Level.startingLives}\nWaves cleared: {gm.TotalWaves} of {gm.TotalWaves}"
                : $"You reached wave {gm.WaveNumber} of {gm.TotalWaves}";
            Place(details.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(0, 120));

            if (won)
            {
                var again = MakeButton("Play Again", box, "Play Again", 32, gm.Restart, out _);
                again.image.color = new Color(0.2f, 0.55f, 0.3f);
                Place(again.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(300, 80));
            }
            else
            {
                var retry = MakeButton("Retry", box, "Retry", 32, gm.Restart, out _);
                retry.image.color = new Color(0.2f, 0.55f, 0.3f);
                Place(retry.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-170, 40), new Vector2(300, 80));
                var quit = MakeButton("Quit", box, "Quit", 32, gm.Quit, out _);
                Place(quit.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(170, 40), new Vector2(300, 80));
            }
        }

        // ---------- Title screen ----------

        void BuildTitle()
        {
            var overlay = Panel("Title Screen", transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.03f, 0.04f, 0.06f, 0.6f));
            titleOverlay = overlay.gameObject;

            // Dark band behind the title so it reads over the map.
            var band = Panel("Band", overlay, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(0, 330), new Color(0, 0, 0, 0.55f));
            band.GetComponent<Image>().raycastTarget = false;

            var title = Label("Title", overlay, 132, TextAnchor.MiddleCenter, new Color(1f, 0.55f, 0.2f));
            title.text = "MONSTER ATTACK";
            title.fontStyle = FontStyle.Bold;
            var outline = title.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.25f, 0.05f, 0.05f, 1f);
            outline.effectDistance = new Vector2(5, -5);
            title.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -10);
            Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(1600, 160));

            var sub = Label("Subtitle", overlay, 46, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.6f));
            sub.text = "T O W E R   D E F E N S E";
            Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 55), new Vector2(1200, 60));

            var tag = Label("Tagline", overlay, 28, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.8f));
            tag.text = "Defend your city from the waves of monsters before it's too late.";
            Place(tag.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -5), new Vector2(1400, 40));

            var play = MakeButton("Play", overlay, "PLAY", 44, StartGame, out _);
            play.image.color = new Color(0.2f, 0.6f, 0.3f);
            Place(play.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(360, 96));

            var how = MakeButton("How To Play", overlay, "How to Play", 30, () => howToPanel.SetActive(true), out _);
            Place(how.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-115, -240), new Vector2(210, 64));
            var quit = MakeButton("Quit", overlay, "Quit", 30, gm.Quit, out _);
            Place(quit.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(115, -240), new Vector2(210, 64));

            var hint = Label("Hint", overlay, 22, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.55f));
            hint.text = "Press Enter to play";
            Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(600, 40));

            BuildHowTo(overlay);
            titleOverlay.SetActive(gm.AtTitle);
            if (gm.AtTitle) parade = TitleParade.Begin(gm);
        }

        void BuildHowTo(Transform overlay)
        {
            var box = Panel("How To Play", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100, 700), new Color(0.08f, 0.09f, 0.12f, 0.97f));
            howToPanel = box.gameObject;
            var head = Label("Heading", box, 56, TextAnchor.MiddleCenter, new Color(1f, 0.6f, 0.25f));
            head.text = "How to Play";
            Place(head.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(0, 70));

            var body = Label("Body", box, 28, TextAnchor.UpperLeft, Color.white);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.lineSpacing = 1.15f;
            body.text =
                "Monsters leave the cave and march along the path to <b>your city</b>. Each one that gets in costs lives. Lose them all and the city falls.\n\n" +
                "• <b>Build:</b> pick a tower in the bottom bar (or press 1, 2) and click a grass tile.\n" +
                "• <b>Fight:</b> press <b>Start Wave</b> (Space). Towers fire on their own.\n" +
                "• <b>Earn:</b> every kill pays gold, and clearing a wave pays a bonus.\n" +
                "• <b>Improve:</b> click a tower to <b>upgrade</b> it (U), change its <b>target</b> (T), or <b>sell</b> it.\n\n" +
                "<color=#E2B86A>Archer</color>: cheap, steady single shots.    <color=#9AA0AA>Cannon</color>: slow, hits groups.\n" +
                "<color=#F07070>Grunts</color> are tough.    <color=#F0A830>Runners</color> are fast.\n\n" +
                "P pauses, F toggles 2x speed, M mutes.";
            Place(body.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(-100, -240));

            var back = MakeButton("Back", box, "Back", 30, () => howToPanel.SetActive(false), out _);
            Place(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(240, 70));
            howToPanel.SetActive(false);
        }

        void StartGame()
        {
            howToPanel.SetActive(false);
            gm.CloseTitle();
        }

        void OnTitleClosed()
        {
            if (parade != null) parade.Stop();
            ShowToast("Place towers beside the path, then press Start Wave");
        }

        // ---------- Helpers ----------

        static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        RectTransform Panel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            var rt = go.GetComponent<RectTransform>();
            Place(rt, anchorMin, anchorMax, pivot, pos, size);
            return rt;
        }

        Text Label(string name, Transform parent, int size, TextAnchor anchor, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        Button MakeButton(string name, Transform parent, string label, int fontSize, UnityAction onClick, out Text labelText)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = ButtonColor;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
            button.colors = colors;
            button.onClick.AddListener(() => Sfx.Play(Sound.Click));
            button.onClick.AddListener(onClick);

            labelText = Label("Label", go.transform, fontSize, TextAnchor.MiddleCenter, Color.white);
            labelText.text = label;
            Place(labelText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return button;
        }
    }
}
