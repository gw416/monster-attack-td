using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterAttackTD
{
    /// <summary>
    /// The new-game screen shown after Play: pick a path (short, medium or long, each drawn as a
    /// little map), then a difficulty (lives and starting gold), then Start.
    /// </summary>
    public partial class Hud
    {
        GameObject newGamePanel;
        int chosenLayout, chosenDifficulty;
        readonly List<(Image frame, int index)> layoutCards = new List<(Image, int)>();
        readonly List<(Image frame, int index)> difficultyCards = new List<(Image, int)>();

        static readonly Color CardColor = new Color(0.13f, 0.15f, 0.19f, 1f);
        static readonly Color ChosenColor = new Color(0.95f, 0.6f, 0.2f, 1f);

        public bool NewGameOpen => newGamePanel != null && newGamePanel.activeSelf;

        public void OpenNewGame()
        {
            howToPanel.SetActive(false);
            CloseGuide();
            if (newGamePanel == null) BuildNewGame();
            chosenLayout = Mathf.Max(0, gm.Level.layouts.IndexOf(gm.Layout));
            chosenDifficulty = Mathf.Max(0, gm.Level.difficulties.IndexOf(gm.Difficulty));
            RefreshChoices();
            newGamePanel.transform.SetAsLastSibling();
            newGamePanel.SetActive(true);
        }

        public void CloseNewGame()
        {
            if (newGamePanel != null) newGamePanel.SetActive(false);
        }

        /// <summary>Starts with the highlighted path and difficulty.</summary>
        public void StartChosenGame() => StartChosenGame(chosenLayout, chosenDifficulty);

        public void StartChosenGame(int layout, int difficulty)
        {
            var level = gm.Level;
            bool sameMap = level.LayoutAt(layout) == gm.Layout && level.DifficultyAt(difficulty) == gm.Difficulty;
            GameManager.LayoutChoice = layout;
            GameManager.DifficultyChoice = difficulty;
            CloseNewGame();
            if (sameMap) StartGame();          // this map is already built: just begin
            else gm.StartNewGame(layout, difficulty);
        }

        void BuildNewGame()
        {
            var box = Panel("New Game", transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.05f, 0.06f, 0.08f, 0.97f));
            newGamePanel = box.gameObject;

            var head = Label("Heading", box, 54, TextAnchor.MiddleCenter, new Color(1f, 0.6f, 0.25f));
            head.text = "New Game";
            Place(head.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(0, 66));

            // 1. Path
            var step1 = Label("Step 1", box, 30, TextAnchor.MiddleCenter, Color.white);
            step1.text = "1.  Choose your path";
            Place(step1.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -108), new Vector2(1200, 40));
            var layouts = gm.Level.layouts;
            float w = 470f;
            for (int i = 0; i < layouts.Count; i++)
            {
                int index = i;
                var card = ChoiceCard(box, new Vector2(RowX(i, layouts.Count, w + 30), -160), new Vector2(w, 400), () => { chosenLayout = index; RefreshChoices(); });
                layoutCards.Add((card.image, index));
                MiniMap(card.transform, layouts[i], new Vector2(0, -20), 40f);
                var name = Label("Name", card.transform, 32, TextAnchor.MiddleCenter, Color.white);
                name.text = $"<b>{layouts[i].name}</b>";
                Place(name.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 92), new Vector2(0, 44));
                var hint = Label("Hint", card.transform, 22, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.75f));
                hint.text = layouts[i].hint;
                Place(hint.rectTransform, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(-30, 60));
                hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            }

            // 2. Difficulty
            var step2 = Label("Step 2", box, 30, TextAnchor.MiddleCenter, Color.white);
            step2.text = "2.  Choose your difficulty";
            Place(step2.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -594), new Vector2(1200, 40));
            var diffs = gm.Level.difficulties;
            float dw = 360f;
            for (int i = 0; i < diffs.Count; i++)
            {
                int index = i;
                var d = diffs[i];
                var card = ChoiceCard(box, new Vector2(RowX(i, diffs.Count, dw + 30), -646), new Vector2(dw, 150), () => { chosenDifficulty = index; RefreshChoices(); });
                difficultyCards.Add((card.image, index));
                var text = Label("Text", card.transform, 32, TextAnchor.MiddleCenter, Color.white);
                string extra = d.healthGrowthPerWave >= 0f && d.healthGrowthPerWave > gm.Level.healthGrowthPerWave ? "\n<size=18><color=#FFFFFFAA>monsters toughen faster</color></size>" : "";
                text.text = $"<b>{d.name}</b>\n<size=24><color=#FF8080>♥ {d.lives} lives</color>    <color=#FFD54D>{d.gold} gold</color></size>{extra}";
                Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            }

            var back = MakeButton("Back", box, "Back" + Key("Esc"), 28, CloseNewGame, out _);
            Place(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-200, 40), new Vector2(260, 76));
            var start = MakeButton("Start", box, "START" + Key("Enter"), 36, StartChosenGame, out _);
            start.image.color = new Color(0.2f, 0.6f, 0.3f);
            Place(start.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(120, 40), new Vector2(340, 76));
            newGamePanel.SetActive(false);
        }

        Button ChoiceCard(Transform parent, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var b = MakeButton("Choice", parent, "", 20, onClick, out var label);
            Destroy(label.gameObject);
            b.image.color = CardColor;
            var colors = b.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f);
            b.colors = colors;
            Place(b.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), pos, size);
            var outline = b.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(5, -5);
            outline.effectColor = Color.clear;
            return b;
        }

        void RefreshChoices()
        {
            foreach (var (frame, index) in layoutCards) Highlight(frame, index == chosenLayout);
            foreach (var (frame, index) in difficultyCards) Highlight(frame, index == chosenDifficulty);
        }

        static void Highlight(Image frame, bool on)
        {
            frame.color = on ? new Color(0.22f, 0.2f, 0.16f, 1f) : CardColor;
            frame.GetComponent<Outline>().effectColor = on ? ChosenColor : Color.clear;
        }

        /// <summary>Draws a layout as a little grid: grass, path, rocks, water, the cave and the city.</summary>
        void MiniMap(Transform parent, MapLayout layout, Vector2 pos, float cell)
        {
            int width = gm.Level.width, height = gm.Level.height;
            var map = Panel("Mini Map", parent, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), pos, new Vector2(width * cell / 1.6f + 20, height * cell / 1.6f + 20) , new Color(0.2f, 0.32f, 0.18f));
            map.GetComponent<Image>().raycastTarget = false;
            float c = cell / 1.6f;
            var kinds = new Dictionary<Vector2Int, Color>();
            foreach (var r in layout.rocks) kinds[r] = new Color(0.45f, 0.45f, 0.48f);
            foreach (var r in layout.water) kinds[r] = new Color(0.25f, 0.45f, 0.75f);
            var wp = layout.waypoints;
            for (int i = 0; i + 1 < wp.Count; i++)
            {
                Vector2Int a = wp[i], b = wp[i + 1];
                var step = new Vector2Int(System.Math.Sign(b.x - a.x), System.Math.Sign(b.y - a.y));
                for (var p = a; ; p += step)
                {
                    kinds[p] = new Color(0.85f, 0.7f, 0.45f);
                    if (p == b || step == Vector2Int.zero) break;
                }
            }
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                {
                    var cellPos = new Vector2Int(x, y);
                    Color col = kinds.TryGetValue(cellPos, out var k) ? k : ((x + y) % 2 == 0 ? new Color(0.33f, 0.6f, 0.28f) : new Color(0.3f, 0.55f, 0.26f));
                    var tile = Panel("Tile", map, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(10 + x * c, 10 + y * c), new Vector2(c, c), col);
                    tile.GetComponent<Image>().raycastTarget = false;
                }
            if (wp.Count > 0)
            {
                Dot(map, wp[0], c, new Color(0.6f, 0.2f, 0.7f));            // monster cave
                Dot(map, wp[wp.Count - 1], c, new Color(0.3f, 0.5f, 0.95f)); // city
            }
        }

        void Dot(Transform map, Vector2Int cell, float c, Color color)
        {
            var dot = Panel("Marker", map, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0.5f, 0.5f),
                new Vector2(10 + (Mathf.Clamp(cell.x, 0, gm.Level.width - 1) + 0.5f) * c, 10 + (cell.y + 0.5f) * c), new Vector2(c * 1.5f, c * 1.5f), color);
            dot.GetComponent<Image>().raycastTarget = false;
        }
    }
}
