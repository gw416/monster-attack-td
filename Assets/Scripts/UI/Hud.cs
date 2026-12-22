using System.Collections;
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
    public partial class Hud : MonoBehaviour
    {
        static readonly Color PanelColor = new Color(0.08f, 0.09f, 0.12f, 0.88f);
        static readonly Color ButtonColor = new Color(0.22f, 0.26f, 0.34f, 1f);
        static readonly Color AccentColor = new Color(0.85f, 0.55f, 0.15f, 1f);
        static readonly Color GoldColor = new Color(1f, 0.84f, 0.3f);
        static readonly Color LivesColor = new Color(1f, 0.45f, 0.45f);

        /// <summary>True on phones and tablets (including the web build there), which have no keyboard to press.</summary>
        static bool TouchOnly => Application.isMobilePlatform;

        /// <summary>A keyboard shortcut for a button label, such as "  [M]"; blank on touch screens.</summary>
        static string Key(string key) => TouchOnly ? "" : $"  [{key}]";

        public Canvas Canvas { get; private set; }

        GameManager gm;
        Font font;

        Text goldText, livesText, waveText, phaseText, toastText;
        Button repairButton;
        Text repairLabel;
        Button startWaveButton, fastButton, pauseButton;
        Text fastLabel;
        readonly List<(Button button, Image image, TowerData data)> towerButtons = new List<(Button, Image, TowerData)>();
        const int IconPixels = 256;
        GameObject iconStudio;
        readonly List<(RawImage image, RenderTexture film)> iconShots = new List<(RawImage, RenderTexture)>();
        readonly List<Texture2D> iconTextures = new List<Texture2D>();
        readonly List<(Text label, TowerData data, int index)> towerLabels = new List<(Text, TowerData, int)>();

        GameObject selectedPanel;
        Text selectedText;
        Button sellButton;
        Button upgradeButton;
        Text upgradeLabel;
        HoverFlag upgradeHover;
        readonly Dictionary<MagicElement, HoverFlag> elementHovers = new Dictionary<MagicElement, HoverFlag>();

        MagicElement HoveredElementUpgrade(Tower sel)
        {
            if (!sel.Data.hasElements) return MagicElement.None;
            foreach (var kv in elementHovers)
                if (kv.Value != null && kv.Value.IsHovered && sel.CanUpgradeElement(kv.Key)) return kv.Key;
            return MagicElement.None;
        }
        /// <summary>For tests and screenshots: show the upgrade preview as if Upgrade were hovered.</summary>
        public bool ForceUpgradePreview { get; set; }
        const string Up = "<color=#6CFF6C>▲</color>";
        Button muteButton, titleMuteButton;
        Text muteLabel, titleMuteLabel;
        GameObject topBar, bottomBar;
        GameObject titleOverlay, howToPanel;
        GameObject elementPanel;
        readonly List<(MagicElement element, Button use, Image useImage, Text useLabel, Button upgrade, Text upgradeText)> elementRows =
            new List<(MagicElement, Button, Image, Text, Button, Text)>();
        GameObject bossBar;
        Text bossName;
        RectTransform bossFill;
        GameObject bossBanner;
        Text bossBannerTitle, bossBannerCountdown;
        Text startWaveLabel;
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
            BuildElementPanel();
            BuildBossUI();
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
            ReleaseGuide();
            ReleaseIcons();
            if (gm != null)
            {
                gm.Announce -= ShowToast;
                gm.TitleClosed -= OnTitleClosed;
            }
        }

        void Update()
        {
            if (GuideOpen)
            {
                var k = Keyboard.current;
                if (k != null && k.escapeKey.wasPressedThisFrame) CloseGuide();
                if (!gm.AtTitle && !gm.Paused) CloseGuide(); // the guide belongs to the title and pause screens
            }
            bool atTitle = gm.AtTitle;
            titleOverlay.SetActive(atTitle);
            topBar.SetActive(!atTitle);
            bottomBar.SetActive(!atTitle);
            spawnLabel.gameObject.SetActive(!atTitle);
            cityLabel.gameObject.SetActive(!atTitle);
            if (atTitle)
            {
                var kb = Keyboard.current;
                if (!GuideOpen && kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                {
                    if (NewGameOpen) StartChosenGame();
                    else OpenNewGame();
                }
                if (NewGameOpen && kb != null && kb.escapeKey.wasPressedThisFrame) CloseNewGame();
                if (kb != null && kb.mKey.wasPressedThisFrame) Sfx.Muted = !Sfx.Muted;
                ShowMuted(titleMuteButton, titleMuteLabel);
                selectedPanel.SetActive(false);
                pauseOverlay.SetActive(false);
                return;
            }

            ShowMuted(muteButton, muteLabel);

            goldText.text = $"Gold  {gm.Gold}";
            livesText.text = $"Lives  {gm.Lives}<size=22><color=#FF8F8F80>/{gm.StartingLives}</color></size>";
            repairLabel.text = gm.Lives >= gm.StartingLives ? "Repair City" + Key("R") + "\n<size=16><color=#FFFFFF99>city at full health</color></size>"
                : $"Repair  +{Mathf.Min(gm.Level.repairLives, gm.StartingLives - gm.Lives)} ♥{Key("R")}\n<size=17><color=#FFD54D>{gm.Level.repairCost} gold</color></size>";
            repairButton.interactable = gm.CanRepairCity;
            waveText.text = gm.IsBossWave ? "<color=#FF6060>FINAL BOSS</color>" : $"Wave {Mathf.Max(gm.WaveNumber, 0)} of {gm.TotalWaves}";
            phaseText.text = gm.IsBossWave ? "Stop the Monster King!"
                : gm.BossIncoming ? "The boss is coming..."
                : gm.State == GameState.Fighting ? "Monsters incoming!"
                : gm.State == GameState.Building ? (gm.WaveNumber == 0 ? "Build your defenses" : "Build phase")
                : "";
            startWaveLabel.text = gm.BossIncoming ? "Face the Boss" + Key("Space") : "Start Wave" + Key("Space");
            UpdateBossUI();

            startWaveButton.interactable = gm.CanStartWave && !gm.Paused;
            fastLabel.text = gm.FastForward ? "2x" + Key("F") : "1x" + Key("F");
            fastButton.image.color = gm.FastForward ? AccentColor : ButtonColor;

            foreach (var (label, data, index) in towerLabels)
                label.text = gm.IsUnlocked(data)
                    ? $"{data.displayName}{Key((index + 1).ToString())}\n<color=#FFD54D>{data.cost} gold</color>"
                    : $"{data.displayName}\n<color=#FF9A8A>Unlocks wave {data.unlockWave}</color>";
            foreach (var (button, image, data) in towerButtons)
            {
                button.interactable = gm.CanAfford(data.cost) && gm.IsUnlocked(data) && !gm.IsOver;
                image.color = gm.Build.Placing == data ? AccentColor : ButtonColor;
            }

            var sel = gm.Build.Selected;
            selectedPanel.SetActive(sel != null && !gm.IsOver);
            if (sel != null)
            {
                bool preview = (ForceUpgradePreview || (upgradeHover != null && upgradeHover.IsHovered)) && sel.CanUpgrade;
                gm.Build.PreviewUpgrade = preview;
                float elementScale = sel.Damage / Mathf.Max(0.0001f, sel.BaseDamage);
                var hoveredElement = HoveredElementUpgrade(sel);
                if (preview)
                {
                    float nextDamage = sel.Data.DamageAt(sel.Level + 1) * elementScale;
                    float nextRange = sel.Data.RangeAt(sel.Level + 1);
                    selectedText.text = $"{sel.Data.displayName}  <color=#FFD54D>Lv {sel.Level}</color> {Up} <color=#6CFF6C>Lv {sel.Level + 1}</color>\n" +
                        $"<size=20>Damage {sel.Damage:0.#} {Up}<color=#6CFF6C>{nextDamage:0.#}</color>  Range {sel.Range:0.#} {Up}<color=#6CFF6C>{nextRange:0.#}</color></size>";
                }
                else if (hoveredElement != MagicElement.None)
                {
                    int lvl = sel.ElementLevel(hoveredElement);
                    float nextDamage = sel.BaseDamage * sel.Data.ElementDamageMultiplier(hoveredElement, lvl + 1);
                    string extra = hoveredElement == MagicElement.Lightning ? $"  Chain {sel.Data.LightningChainRangeAt(Mathf.Max(1, lvl)):0.#} {Up}<color=#6CFF6C>{sel.Data.LightningChainRangeAt(lvl + 1):0.#}</color>"
                        : hoveredElement == MagicElement.Water ? $"  Slow {(lvl > 0 ? sel.Data.WaterSlowAt(lvl) : 0f) * 100f:0}% {Up}<color=#6CFF6C>{sel.Data.WaterSlowAt(lvl + 1) * 100f:0}%</color>" : "";
                    selectedText.text = $"{sel.Data.displayName}  <color=#FFD54D>{hoveredElement} Lv {lvl}</color> {Up} <color=#6CFF6C>Lv {lvl + 1}</color>\n" +
                        $"<size=20>Damage {sel.Damage:0.#} {Up}<color=#6CFF6C>{nextDamage:0.#}</color>{extra}</size>";
                }
                else
                    selectedText.text = $"{sel.Data.displayName}  <color=#FFD54D>Lv {sel.Level}/{sel.Data.maxLevel}</color>\n<size=20>Damage {sel.Damage:0.#}  Range {sel.Range:0.#}  Rate {sel.Data.fireRate:0.##}/s</size>";
                if (sel.CanUpgrade)
                {
                    float next = sel.Data.DamageAt(sel.Level + 1) * (sel.Damage / Mathf.Max(0.0001f, sel.BaseDamage));
                    upgradeLabel.text = $"Upgrade{Key("U")}\n<size=20><color=#FFD54D>{sel.UpgradeCost} gold</color>  dmg {next:0.#}</size>";
                }
                else upgradeLabel.text = "Max level";
                upgradeButton.interactable = gm.Build.CanUpgradeSelected;
                sellLabel.text = $"Sell  +{gm.Build.SellValue(sel)}";
                targetLabel.text = $"<size=18>TARGET{Key("T")}</size>\n{sel.Targeting}";
            }
            UpdateElementPanel(sel);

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
            Place(livesText.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(250, 0), new Vector2(200, 0));
            repairButton = MakeButton("Repair", bar, "", 20, () => gm.RepairCity(), out repairLabel);
            repairButton.image.color = new Color(0.55f, 0.25f, 0.3f);
            Place(repairButton.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(450, 0), new Vector2(200, 56));
            repairLabel.lineSpacing = 0.9f;

            waveText = Label("Wave", bar, 36, TextAnchor.UpperCenter, Color.white);
            Place(waveText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(500, -14));
            phaseText = Label("Phase", bar, 20, TextAnchor.LowerCenter, new Color(1, 1, 1, 0.7f));
            Place(phaseText.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(500, -14));

            pauseButton = MakeButton("Pause", bar, "Menu" + Key("P"), 24, () => gm.TogglePause(), out _);
            Place(pauseButton.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(170, 56));
            fastButton = MakeButton("Speed", bar, "1x" + Key("F"), 24, () => gm.ToggleFastForward(), out fastLabel);
            Place(fastButton.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-210, 0), new Vector2(150, 56));
            muteButton = MakeButton("Mute", bar, "Sound" + Key("M"), 24, () => Sfx.Muted = !Sfx.Muted, out muteLabel);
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
                var button = MakeButton(data.displayName, bar, "", 22, () => gm.Build.TogglePlacing(data), out var label);
                towerLabels.Add((label, data, i));
                var rt = button.GetComponent<RectTransform>();
                Place(rt, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + 58, 0), new Vector2(190, 76));

                TowerIcon(rt, data);

                towerButtons.Add((button, button.image, data));
                x += 58 + 190 + 16;
            }

            StartCoroutine(DevelopIcons());

            startWaveButton = MakeButton("Start Wave", bar, "Start Wave" + Key("Space"), 30, () => gm.StartWave(), out startWaveLabel);
            startWaveButton.image.color = new Color(0.2f, 0.55f, 0.3f);
            Place(startWaveButton.GetComponent<RectTransform>(), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(340, 76));
        }

        /// <summary>
        /// The picture beside a tower button: the same drawing the tower has on the map, filmed
        /// into a texture as the game starts, so a change to a tower's art changes its icon too.
        /// </summary>
        void TowerIcon(RectTransform button, TowerData data)
        {
            var film = new RenderTexture(IconPixels, IconPixels, 16) { name = $"{data.displayName} Icon Film" };
            if (iconStudio == null) iconStudio = new GameObject("Icon Studio");
            Vector3 spot = StudioOrigin + new Vector3(iconShots.Count * 6f, 100f); // clear of the guide's portraits
            var subject = new GameObject(data.displayName).transform;
            subject.SetParent(iconStudio.transform, false);
            subject.position = spot;
            TowerVisual.Create(subject, data);
            StudioCamera(iconStudio.transform, spot, 0.58f, film);

            // Part of the button, so clicking the picture picks the tower too.
            var icon = new GameObject("Icon", typeof(RectTransform), typeof(RawImage));
            icon.transform.SetParent(button, false);
            var image = icon.GetComponent<RawImage>();
            image.enabled = false; // until the picture is ready, a frame or two from now
            iconShots.Add((image, film));
            Place(icon.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(-5, 0), new Vector2(64, 64));
        }

        /// <summary>
        /// Lets the icon cameras film during a normal frame, keeps a copy of each picture, then
        /// clears the studio away. The film itself goes blank once its camera is gone.
        /// </summary>
        IEnumerator DevelopIcons()
        {
            yield return null;
            yield return null;
            var active = RenderTexture.active;
            foreach (var (image, film) in iconShots)
            {
                // Drawn much smaller than it is filmed, so it needs mipmaps to shrink smoothly.
                var picture = new Texture2D(IconPixels, IconPixels, TextureFormat.RGB24, true)
                {
                    name = film.name,
                    filterMode = FilterMode.Trilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                RenderTexture.active = film;
                picture.ReadPixels(new Rect(0, 0, IconPixels, IconPixels), 0, 0);
                picture.Apply(true);
                iconTextures.Add(picture);
                image.texture = picture;
                image.enabled = true;
            }
            RenderTexture.active = active;
            Destroy(iconStudio);
            ReleaseFilm();
        }

        void ReleaseFilm()
        {
            foreach (var (_, film) in iconShots)
            {
                film.Release();
                Destroy(film);
            }
            iconShots.Clear();
        }

        void ReleaseIcons()
        {
            ReleaseFilm();
            foreach (var t in iconTextures) Destroy(t);
            iconTextures.Clear();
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
            upgradeHover = upgradeButton.gameObject.AddComponent<HoverFlag>();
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
            Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(800, 100));
            var resume = MakeButton("Resume", overlay, "Resume" + Key("P"), 32, () => gm.SetPaused(false), out _);
            resume.image.color = new Color(0.2f, 0.55f, 0.3f);
            Place(resume.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(340, 76));
            var guide = MakeButton("Towers And Monsters", overlay, "Towers & Monsters", 28, OpenGuide, out _);
            Place(guide.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(340, 70));
            ConfirmButton(overlay, "Restart", "Restart from Wave 1", gm.Restart, new Vector2(0, -215));
            ConfirmButton(overlay, "Main Menu", "Quit to Main Menu", gm.ReturnToTitle, new Vector2(0, -300));
            pauseOverlay.SetActive(false);
        }

        /// <summary>A button that asks "Sure?" on the first click, so a run isn't thrown away by accident.</summary>
        void ConfirmButton(Transform parent, string name, string label, UnityAction action, Vector2 pos)
        {
            Text text = null;
            float armedAt = -10f;
            var button = MakeButton(name, parent, label, 28, () =>
            {
                if (Time.unscaledTime - armedAt < 3f) { action(); return; }
                armedAt = Time.unscaledTime;
                text.text = "Sure? Click again";
                StartCoroutine(ResetLabel());
            }, out text);
            button.image.color = new Color(0.45f, 0.22f, 0.2f);
            Place(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(340, 70));

            System.Collections.IEnumerator ResetLabel()
            {
                yield return new WaitForSecondsRealtime(3f);
                if (text != null) text.text = label;
            }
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
                ? $"Lives left: {gm.Lives} of {gm.StartingLives}\nWaves cleared: {gm.TotalWaves} of {gm.TotalWaves}\n<size=24><color=#FFFFFFAA>{gm.Difficulty.name}, {gm.Layout.name}</color></size>"
                : $"You reached wave {gm.WaveNumber} of {gm.TotalWaves}";
            Place(details.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(0, 120));

            if (won)
            {
                var again = MakeButton("Play Again", box, "Play Again", 32, gm.Restart, out _);
                again.image.color = new Color(0.2f, 0.55f, 0.3f);
                Place(again.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-170, 40), new Vector2(300, 80));
            }
            else
            {
                var retry = MakeButton("Retry", box, "Retry", 32, gm.Restart, out _);
                retry.image.color = new Color(0.2f, 0.55f, 0.3f);
                Place(retry.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-170, 40), new Vector2(300, 80));
            }
            var menu = MakeButton("Main Menu", box, "Main Menu", 32, gm.ReturnToTitle, out _);
            Place(menu.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(170, 40), new Vector2(300, 80));
        }

        // ---------- Wizard magic ----------

        void BuildElementPanel()
        {
            var panel = Panel("Magic Schools", transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(24, 216), new Vector2(990, 86), PanelColor);
            elementPanel = panel.gameObject;
            var head = Label("Heading", panel, 20, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.7f));
            head.text = "MAGIC\nchoose 1";
            Place(head.rectTransform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(120, 0));

            var elements = new[] { MagicElement.Fire, MagicElement.Lightning, MagicElement.Water };
            for (int i = 0; i < elements.Length; i++)
            {
                var e = elements[i];
                float x = 150 + i * 280;
                var use = MakeButton(e + " Use", panel, e.ToString(), 24, () => gm.Build.UseSelectedElement(e), out var useLabel);
                Place(use.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(150, 66));
                var up = MakeButton(e + " Upgrade", panel, "", 20, () => gm.Build.UpgradeSelectedElement(e), out var upLabel);
                elementHovers[e] = up.gameObject.AddComponent<HoverFlag>();
                up.image.color = new Color(0.25f, 0.45f, 0.65f);
                Place(up.GetComponent<RectTransform>(), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x + 156, 0), new Vector2(110, 66));
                elementRows.Add((e, use, use.image, useLabel, up, upLabel));
            }
            elementPanel.SetActive(false);
        }

        void UpdateElementPanel(Tower sel)
        {
            bool show = sel != null && sel.Data.hasElements && !gm.IsOver;
            elementPanel.SetActive(show);
            if (!show) return;
            foreach (var (e, use, useImage, useLabel, up, upText) in elementRows)
            {
                int lvl = sel.ElementLevel(e);
                Color c = ElementColors.Of(e);
                bool active = sel.Element == e;
                use.interactable = lvl > 0;
                useImage.color = active ? Color.Lerp(c, Color.black, 0.25f) : (lvl > 0 ? Color.Lerp(c, Color.black, 0.65f) : ButtonColor);
                bool blocked = sel.IsElementBlocked(e);
                if (blocked) useImage.color = new Color(0.12f, 0.12f, 0.14f);
                useLabel.text = blocked ? $"<color=#777777>{e}</color>\n<size=18><color=#777777>not chosen</color></size>"
                    : lvl == 0 ? $"{e}\n<size=18>pick one</size>"
                    : $"{(active ? "<b>" : "")}{e}{(active ? "</b>" : "")}\n<size=18>Lv {lvl}/{sel.Data.elementMaxLevel}{(active ? "  in use" : "")}</size>";
                if (sel.CanUpgradeElement(e))
                {
                    upText.text = $"{(lvl == 0 ? "Unlock" : "Level up")}\n<color=#FFD54D>{sel.ElementUpgradeCost(e)}g</color>";
                    up.interactable = gm.Build.CanUpgradeElement(e);
                }
                else
                {
                    upText.text = blocked ? "<color=#777777>—</color>" : "Max";
                    up.interactable = false;
                }
            }
        }

        // ---------- Boss ----------

        void BuildBossUI()
        {
            // Big health bar for any boss on the map (Golems and the Monster King).
            var bar = Panel("Boss Bar", transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(760, 56), new Color(0, 0, 0, 0.75f));
            bossBar = bar.gameObject;
            bossName = Label("Name", bar, 22, TextAnchor.UpperCenter, new Color(1f, 0.75f, 0.6f));
            Place(bossName.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(0, 26));
            var back = Panel("Back", bar, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(-24, 18), new Color(0.25f, 0.05f, 0.05f, 1f));
            bossFill = Panel("Fill", back, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero, new Color(0.9f, 0.2f, 0.15f, 1f));
            bossBar.SetActive(false);

            // The final boss warning banner.
            var banner = Panel("Boss Warning", transform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(0, 220), new Color(0.35f, 0.02f, 0.02f, 0.85f));
            banner.GetComponent<Image>().raycastTarget = false;
            bossBanner = banner.gameObject;
            bossBannerTitle = Label("Title", banner, 72, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.3f));
            bossBannerTitle.fontStyle = FontStyle.Bold;
            var o = bossBannerTitle.gameObject.AddComponent<Outline>();
            o.effectColor = Color.black;
            o.effectDistance = new Vector2(3, -3);
            Place(bossBannerTitle.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(0, 100));
            bossBannerCountdown = Label("Countdown", banner, 30, TextAnchor.MiddleCenter, Color.white);
            Place(bossBannerCountdown.rectTransform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -55), new Vector2(0, 50));
            bossBanner.SetActive(false);
            gm.BossWarning += msg => bossBannerTitle.text = msg;
        }

        void UpdateBossUI()
        {
            Monster boss = null;
            foreach (var m in Monster.Active)
                if (m.IsAlive && m.Data.isBoss && (boss == null || m.Health > boss.Health)) boss = m;
            bossBar.SetActive(boss != null);
            if (boss != null)
            {
                bossName.text = $"{boss.Data.displayName.ToUpper()}   {Mathf.CeilToInt(boss.Health)} / {Mathf.CeilToInt(boss.MaxHealth)}";
                bossFill.anchorMax = new Vector2(Mathf.Clamp01(boss.Health / boss.MaxHealth), 1f);
            }

            // The banner shows through the countdown, then for 3 seconds after the boss sets off.
            float now = Time.time;
            if (!gm.IsBossWave) bossWaveStart = -1f;
            else if (bossWaveStart < 0f) bossWaveStart = now;
            bossBanner.SetActive(gm.BossIncoming || (gm.IsBossWave && !gm.IsOver && now - bossWaveStart < 3f));
            if (gm.BossIncoming)
                bossBannerCountdown.text = $"It sets off in {Mathf.CeilToInt(gm.BossCountdown)}...   Upgrade now, or press Space to face it.";
            else if (gm.IsBossWave)
                bossBannerCountdown.text = "It marches on your city alone. Stop it!";
        }

        float bossWaveStart = -1f;

        // ---------- Title screen ----------

        void ShowMuted(Button button, Text label)
        {
            label.text = (Sfx.Muted ? "Muted" : "Sound") + Key("M");
            button.image.color = Sfx.Muted ? new Color(0.45f, 0.2f, 0.2f) : ButtonColor;
        }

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

            var play = MakeButton("Play", overlay, "PLAY", 44, OpenNewGame, out _);
            play.image.color = new Color(0.2f, 0.6f, 0.3f);
            Place(play.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(360, 96));

            var how = MakeButton("How To Play", overlay, "How to Play", 30, () => howToPanel.SetActive(true), out _);
            Place(how.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-270, -240), new Vector2(230, 64));
            var guide = MakeButton("Towers And Monsters", overlay, "Towers & Monsters", 30, OpenGuide, out _);
            Place(guide.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -240), new Vector2(290, 64));
            // A browser tab can't quit itself, so the web version has no Quit button.
            if (Application.platform != RuntimePlatform.WebGLPlayer)
            {
                var quit = MakeButton("Quit", overlay, "Quit", 30, gm.Quit, out _);
                Place(quit.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(270, -240), new Vector2(230, 64));
            }
            else
            {
                Place(how.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-160, -240), new Vector2(230, 64));
                Place(guide.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(130, -240), new Vector2(290, 64));
            }

            var hint = Label("Hint", overlay, 22, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.55f));
            hint.text = TouchOnly ? "" : "Press Enter to play";
            Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(600, 40));

            titleMuteButton = MakeButton("Title Sound", overlay, "Sound" + Key("M"), 24, () => Sfx.Muted = !Sfx.Muted, out titleMuteLabel);
            Place(titleMuteButton.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(170, 56));

            BuildHowTo(overlay);
            titleOverlay.SetActive(gm.AtTitle);
            if (gm.AtTitle)
            {
                parade = TitleParade.Begin(gm);
                TitleMusic.Ensure();
            }
        }

        void BuildHowTo(Transform overlay)
        {
            var box = Panel("How To Play", overlay, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240, 820), new Color(0.08f, 0.09f, 0.12f, 0.97f));
            howToPanel = box.gameObject;
            var head = Label("Heading", box, 56, TextAnchor.MiddleCenter, new Color(1f, 0.6f, 0.25f));
            head.text = "How to Play";
            Place(head.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(0, 70));

            var body = Label("Body", box, 25, TextAnchor.UpperLeft, Color.white);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.lineSpacing = 1.15f;
            string click = TouchOnly ? "tap" : "click";
            body.text =
                "Monsters leave the cave and march along the path to <b>your city</b>. Each one that gets in costs lives. Lose them all and the city falls.\n\n" +
                $"• <b>Build:</b> pick a tower in the bottom bar{(TouchOnly ? "" : " (or press 1 to 5)")} and {click} a grass tile.\n" +
                $"• <b>Fight:</b> press <b>Start Wave</b>{(TouchOnly ? "" : " (Space)")}. Towers fire on their own.\n" +
                "• <b>Earn:</b> every kill pays gold, and clearing a wave pays a bonus.\n" +
                $"• <b>Improve:</b> {click} a tower to <b>upgrade</b> it up to 5 times{(TouchOnly ? "" : " (U; hover to preview)")}, change its <b>target</b>{(TouchOnly ? "" : " (T)")}, or <b>sell</b> it.\n" +
                $"• <b>Repair:</b> 500 gold rebuilds 5 lives of your city{(TouchOnly ? "" : " (R)")}.\n\n" +
                "<color=#E2B86A>Archer</color> steady shots.  <color=#9AA0AA>Cannon</color> hits groups.  <color=#7BC67B>Sniper</color> long range, slow, heavy.\n" +
                "<color=#C8A070>Trebuchet</color> boulders roll through every monster in a line.\n" +
                "<color=#B08CFF>Wizard</color> pick one school for good: Fire (burning ground), Lightning (chains) or Water (slowing puddles).\n" +
                "Sniper and Trebuchet unlock at wave 5, the Wizard at wave 10.\n\n" +
                "<b>Watch out for:</b> Grunts, Runners, Swarmlings, armoured Brutes, flying Bats, Healers, Golems (waves 5, 10, 15 and 20) that break into Little and Tiny Golems, and, after wave 20, the <color=#FF6060>Monster King</color>.\n\n" +
                (TouchOnly ? "Menu pauses, 1x/2x changes speed, Sound mutes." : "P pauses, F toggles 2x speed, M mutes.") + " See <b>Towers & Monsters</b> for every stat.";
            Place(body.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(-100, -240));

            var back = MakeButton("Back", box, "Back", 30, () => howToPanel.SetActive(false), out _);
            Place(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(240, 70));
            howToPanel.SetActive(false);
        }

        void StartGame()
        {
            howToPanel.SetActive(false);
            CloseGuide();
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
