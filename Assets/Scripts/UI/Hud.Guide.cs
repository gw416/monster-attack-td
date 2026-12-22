using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterAttackTD
{
    /// <summary>
    /// The Towers &amp; Monsters guide: a card for every tower and monster in the level, with a live
    /// portrait, its numbers (read from the data assets) and what it does. Opened from the title
    /// screen or the pause screen.
    /// </summary>
    public partial class Hud
    {
        static readonly Vector3 StudioOrigin = new Vector3(5000f, 5000f, 0f);
        const int PortraitPixels = 192;

        GameObject guidePanel;
        GameObject studio;
        readonly List<RenderTexture> portraitTextures = new List<RenderTexture>();

        public bool GuideOpen => guidePanel != null && guidePanel.activeSelf;

        void BuildGuide()
        {
            var box = Panel("Towers and Monsters", transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.05f, 0.06f, 0.08f, 1f));
            guidePanel = box.gameObject;

            var head = Label("Heading", box, 54, TextAnchor.MiddleCenter, new Color(1f, 0.6f, 0.25f));
            head.text = "Towers & Monsters";
            Place(head.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(0, 66));

            var towers = gm.Level.towers;
            SectionLabel(box, "TOWERS", -92);
            float towerW = 352f, towerH = 330f;
            for (int i = 0; i < towers.Count; i++)
                TowerCard(box, towers[i], RowX(i, towers.Count, towerW), -122, towerW - 14, towerH, i);

            // Monsters: up to 5 a row.
            var monsters = GuideMonsters();
            float monstersTop = -122 - towerH - 14;
            SectionLabel(box, $"MONSTERS   <size=18><color=#FFFFFF88>(health grows {gm.HealthGrowth * 100f:0}% every wave)</color></size>", monstersTop);
            int perRow = Mathf.Min(5, Mathf.Max(1, monsters.Count));
            int rows = Mathf.CeilToInt(monsters.Count / (float)perRow);
            float monsterW = 1760f / perRow, monsterH = rows > 1 ? 236f : 300f;
            for (int i = 0; i < monsters.Count; i++)
            {
                int row = i / perRow, col = i % perRow;
                int inRow = Mathf.Min(perRow, monsters.Count - row * perRow);
                MonsterCard(box, monsters[i], RowX(col, inRow, monsterW), monstersTop - 30 - row * (monsterH + 10), monsterW - 14, monsterH, towers.Count + i);
            }

            var back = MakeButton("Back", box, "Back" + Key("Esc"), 28, CloseGuide, out _);
            Place(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(260, 64));
            guidePanel.SetActive(false);
        }

        static float RowX(int index, int count, float width) => (index - (count - 1) * 0.5f) * width;

        void SectionLabel(Transform box, string text, float y)
        {
            var l = Label(text, box, 24, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.55f));
            l.text = text;
            l.fontStyle = FontStyle.Bold;
            Place(l.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(1760, 30));
        }

        /// <summary>Every monster the level uses, in the order they first appear, ending with the final boss.</summary>
        List<MonsterData> GuideMonsters()
        {
            var list = new List<MonsterData>();
            void Add(WaveData w)
            {
                if (w == null) return;
                foreach (var g in w.groups)
                    if (g.monster != null && !list.Contains(g.monster)) list.Add(g.monster);
            }
            foreach (var w in gm.Level.waves) Add(w);
            Add(gm.Level.bossWave);
            // Monsters that only appear by splitting off another go right after it.
            for (int i = 0; i < list.Count; i++)
            {
                var child = list[i].splitInto;
                if (child != null && !list.Contains(child)) list.Insert(i + 1, child);
            }
            return list;
        }

        void TowerCard(Transform box, TowerData d, float x, float y, float w, float h, int slot)
        {
            var card = Card(box, x, y, w, h);
            Portrait(card, slot, studioRoot => TowerVisual.Create(studioRoot, d), 0.62f);

            var name = Label("Name", card, 30, TextAnchor.UpperLeft, d.topColor.grayscale < 0.25f ? new Color(0.75f, 0.78f, 0.85f) : Color.Lerp(d.topColor, Color.white, 0.35f));
            name.text = $"<b>{d.displayName}</b>";
            Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(146, -14), new Vector2(w - 156, 36));
            var cost = Label("Cost", card, 24, TextAnchor.UpperLeft, GoldColor);
            cost.text = d.unlockWave > 1 ? $"{d.cost} gold  <size=18><color=#FF9A8A>wave {d.unlockWave}+</color></size>" : $"{d.cost} gold";
            Place(cost.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(146, -52), new Vector2(w - 156, 30));
            var stats = Label("Stats", card, 19, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.85f));
            stats.lineSpacing = 1.1f;
            string rate = Mathf.Approximately(d.fireRate, 1f) ? "1 shot/s" : d.fireRate > 1f ? $"{d.fireRate:0.#} shots/s" : $"1 shot / {1f / d.fireRate:0.#}s";
            stats.text = $"Damage {d.damage:0.#}\nRange {d.range:0.##} → {d.RangeAt(d.maxLevel):0.##}\n{rate}";
            Place(stats.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(146, -84), new Vector2(w - 156, 80));

            var desc = Label("Description", card, 18, TextAnchor.UpperLeft, Color.white);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.lineSpacing = 1.05f;
            desc.text = string.IsNullOrEmpty(d.description) ? d.role : d.description;
            Place(desc.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -176), new Vector2(-28, -230));

            var up = Label("Upgrades", card, 17, TextAnchor.LowerLeft, new Color(1, 1, 1, 0.6f));
            up.horizontalOverflow = HorizontalWrapMode.Wrap;
            up.text = $"{d.maxLevel - 1} upgrades: +{d.damageGainPerLevel * 100f:0}% damage and +{d.rangeGainPerLevel * 2f:0.#} tile range each";
            Place(up.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(-28, 44));
        }

        void MonsterCard(Transform box, MonsterData d, float x, float y, float w, float h, int slot)
        {
            var card = Card(box, x, y, w, h);
            // Frame big monsters wider so the King fits.
            Portrait(card, slot, studioRoot => MonsterVisual.Create(studioRoot, d), Mathf.Max(0.45f, d.size * 0.85f));

            var name = Label("Name", card, d.displayName.Length > 10 ? 24 : 30, TextAnchor.UpperLeft, Color.Lerp(d.color, Color.white, 0.4f));
            name.text = $"<b>{d.displayName}</b>";
            if (d.isBoss)
            {
                var tag = Panel("Boss Tag", card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(74, -130), new Vector2(76, 26), new Color(0.75f, 0.15f, 0.15f));
                var tagText = Label("Text", tag, 17, TextAnchor.MiddleCenter, Color.white);
                tagText.text = "<b>BOSS</b>";
                Place(tagText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            }
            Place(name.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(146, -14), new Vector2(w - 156, 36));

            var stats = Label("Stats", card, 17, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.85f));
            stats.lineSpacing = 1.05f;
            string lives = d.livesLost >= 100 ? "<color=#FF7070>Takes all your lives</color>" : $"Costs {d.livesLost} {(d.livesLost == 1 ? "life" : "lives")}";
            string traits = (d.armor > 0 ? $"  <color=#B8C4D0>Armour {d.armor:0}</color>" : "") + (d.flies ? "  <color=#C8A8FF>Flies</color>" : "") + (d.healPerSecond > 0 ? "  <color=#7CFF8C>Heals</color>" : "");
            stats.text = $"Health {d.health:0}{traits}\nSpeed {d.speed:0.##} tiles/s\n{(d.goldOnKill > 0 ? $"<color=#FFD54D>{d.goldOnKill} gold</color> per kill" : "No gold")}\n{lives}";
            Place(stats.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(146, -48), new Vector2(w - 156, 90));

            var desc = Label("Description", card, 17, TextAnchor.UpperLeft, Color.white);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.lineSpacing = 1.05f;
            desc.text = d.description;
            Place(desc.rectTransform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -142), new Vector2(-24, -150));
        }

        RectTransform Card(Transform box, float x, float y, float w, float h)
        {
            var card = Panel("Card", box, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x, y), new Vector2(w, h), new Color(0.13f, 0.15f, 0.19f, 1f));
            card.GetComponent<Image>().raycastTarget = false;
            return card;
        }

        /// <summary>
        /// Shows a live drawing of a tower or monster: the drawing is built far off the map and
        /// filmed by its own small camera into a texture.
        /// </summary>
        void Portrait(RectTransform card, int slot, System.Action<Transform> build, float halfHeight)
        {
            var frame = Panel("Portrait", card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -12), new Vector2(124, 124), new Color(0.3f, 0.48f, 0.26f));
            var raw = new GameObject("Image", typeof(RectTransform), typeof(RawImage));
            raw.transform.SetParent(frame, false);
            Place(raw.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-6, -6));
            var image = raw.GetComponent<RawImage>();
            image.raycastTarget = false;

            if (studio == null)
            {
                studio = new GameObject("Guide Portrait Studio");
                studio.SetActive(false);
            }
            Vector3 spot = StudioOrigin + new Vector3(slot * 6f, 0f, 0f);
            var subject = new GameObject($"Subject {slot}").transform;
            subject.SetParent(studio.transform, false);
            subject.position = spot;
            build(subject);

            var texture = new RenderTexture(PortraitPixels, PortraitPixels, 16) { name = $"Portrait {slot}" };
            portraitTextures.Add(texture);
            image.texture = texture;
            StudioCamera(studio.transform, spot + new Vector3(0f, halfHeight * 0.1f), halfHeight, texture);
        }

        /// <summary>A small camera that films one drawing, on a patch of grass, into a texture.</summary>
        static void StudioCamera(Transform parent, Vector3 centre, float halfHeight, RenderTexture texture)
        {
            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.transform.SetParent(parent, false);
            cam.transform.position = centre + new Vector3(0f, 0f, -10f);
            cam.orthographic = true;
            cam.orthographicSize = halfHeight;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.36f, 0.6f, 0.3f);
            cam.targetTexture = texture;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;
        }

        public void OpenGuide()
        {
            if (guidePanel == null) BuildGuide();
            guidePanel.transform.SetAsLastSibling();
            guidePanel.SetActive(true);
            studio.SetActive(true);
        }

        public void CloseGuide()
        {
            if (guidePanel == null) return;
            guidePanel.SetActive(false);
            if (studio != null) studio.SetActive(false);
        }

        void ReleaseGuide()
        {
            foreach (var t in portraitTextures)
                if (t != null) t.Release();
            portraitTextures.Clear();
            if (studio != null) Destroy(studio);
        }
    }
}
