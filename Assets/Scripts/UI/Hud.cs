using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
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
            ShowToast("Place towers beside the path, then press Start Wave");
        }

        void OnDestroy()
        {
            if (gm != null) gm.Announce -= ShowToast;
        }

        void Update()
        {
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
                selectedText.text = $"{sel.Data.displayName}\n<size=20>Damage {sel.Data.damage:0.#}  Range {sel.Data.range:0.#}  Rate {sel.Data.fireRate:0.##}/s</size>";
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
        }

        void BuildBottomBar()
        {
            var bar = Panel("Bottom Bar", transform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 96), PanelColor);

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
            hint.text = "Click a placed tower to change its target or sell it.  Right-click or Esc cancels.  Hold Shift to place several.";
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            Place(hint.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(120, 0), new Vector2(-1240, 0));
        }

        void BuildSelectedPanel()
        {
            var panel = Panel("Selected Tower", transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 112), new Vector2(760, 96), PanelColor);
            selectedPanel = panel.gameObject;
            selectedText = Label("Info", panel, 28, TextAnchor.MiddleLeft, Color.white);
            Place(selectedText.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(-420, 0));

            // Targeting: click to cycle First -> Last -> Strongest (right-click goes back).
            var target = MakeButton("Targeting", panel, "", 26, () => gm.Build.CycleSelectedTargeting(1), out targetLabel);
            Place(target.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-212, 0), new Vector2(190, 72));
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
            button.onClick.AddListener(onClick);

            labelText = Label("Label", go.transform, fontSize, TextAnchor.MiddleCenter, Color.white);
            labelText.text = label;
            Place(labelText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            return button;
        }
    }
}
