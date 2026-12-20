using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MonsterAttackTD
{
    /// <summary>
    /// Mouse, touch and keyboard controls: pick a tower, place it, select and sell placed towers,
    /// plus the Start Wave, speed and pause shortcuts.
    /// </summary>
    public class BuildController : MonoBehaviour
    {
        static readonly Color HoverOk = new Color(1f, 1f, 1f, 0.35f);
        static readonly Color HoverBad = new Color(1f, 0.2f, 0.2f, 0.45f);
        static readonly Color RangeColor = new Color(1f, 1f, 1f, 0.18f);

        /// <summary>The tower type being placed, or null.</summary>
        public TowerData Placing { get; private set; }
        /// <summary>The placed tower the player clicked on, or null.</summary>
        public Tower Selected { get; private set; }

        public event Action SelectionChanged;

        GameManager gm;
        Camera cam;
        SpriteRenderer hover;
        SpriteRenderer range;
        SpriteRenderer upgradeRange;
        SpriteRenderer ghost;

        static readonly Color UpgradeRangeColor = new Color(0.35f, 1f, 0.35f, 0.3f);

        /// <summary>Set by the HUD while the mouse is over Upgrade: shows the next level's range in green.</summary>
        public bool PreviewUpgrade { get; set; }

        void Start()
        {
            gm = GameManager.Instance;
            cam = Camera.main;
            var previews = new GameObject("Build Previews").transform;
            hover = SpriteFactory.Create("Hover", previews, SpriteFactory.Square, HoverOk, SortOrder.Hover, Vector3.zero, 0.96f);
            range = SpriteFactory.Create("Range", previews, SpriteFactory.Circle, RangeColor, SortOrder.Range, Vector3.zero, 1f);
            upgradeRange = SpriteFactory.Create("Upgrade Range", previews, SpriteFactory.Circle, UpgradeRangeColor, SortOrder.Range - 1, Vector3.zero, 1f);
            ghost = SpriteFactory.Create("Ghost", previews, SpriteFactory.Circle, Color.white, SortOrder.Tower + 3, Vector3.zero, 0.5f);
            HidePreviews();
        }

        void Update()
        {
            if (gm == null) gm = GameManager.Instance;
            if (gm.AtTitle)
            {
                HidePreviews();
                return;
            }
            HandleKeyboard();

            if (gm.IsOver || gm.Paused)
            {
                HidePreviews();
                return;
            }

            // Pointer covers the mouse, touchscreens and pens, so taps on a phone work like clicks.
            var pointer = Pointer.current;
            if (pointer == null || cam == null)
            {
                ShowSelectedRange();
                return;
            }

            Vector2 screen = pointer.position.ReadValue();
            bool touch = pointer is Touchscreen;
            bool pressed = pointer.press.wasPressedThisFrame;
            bool overUI = IsOverUI(screen);
            Vector3 world = cam.ScreenToWorldPoint(screen);
            world.z = 0f;
            bool onMap = gm.Map.WorldToCell(world, out Vector2Int cell) && !overUI;

            // A finger can't hover: only show the tile marker while it is on the screen.
            if (touch && !pointer.press.isPressed && !pointer.press.wasReleasedThisFrame) onMap = false;
            UpdatePreviews(onMap, cell);

            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame) ClearSelection();

            if (pressed && !overUI)
            {
                if (Placing != null)
                {
                    if (onMap && !gm.Map.CanBuild(cell)) Sfx.Play(Sound.Denied);
                    if (onMap && TryPlace(Placing, cell) != null)
                    {
                        // Hold Shift to keep placing the same tower.
                        bool shift = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
                        if (!shift || !gm.CanAfford(Placing.cost)) SetPlacing(null);
                    }
                }
                else
                {
                    SelectTower(onMap ? gm.Map.GetTower(cell) : null);
                }
            }
        }

        static readonly List<RaycastResult> uiHits = new List<RaycastResult>();

        /// <summary>
        /// True if a HUD element is under this screen point. Asks the UI directly instead of using
        /// IsPointerOverGameObject, which lags a frame behind on the frame a finger touches down.
        /// </summary>
        static bool IsOverUI(Vector2 screen)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            uiHits.Clear();
            es.RaycastAll(new PointerEventData(es) { position = screen }, uiHits);
            return uiHits.Count > 0;
        }

        void HandleKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            for (int i = 0; i < gm.Level.towers.Count && i < 9; i++)
            {
                if (kb[Key.Digit1 + i].wasPressedThisFrame || kb[Key.Numpad1 + i].wasPressedThisFrame)
                    TogglePlacing(gm.Level.towers[i]);
            }
            if (kb.escapeKey.wasPressedThisFrame) ClearSelection();
            if (kb.uKey.wasPressedThisFrame) UpgradeSelected();
            if (kb.tKey.wasPressedThisFrame) CycleSelectedTargeting(kb.shiftKey.isPressed ? -1 : 1);
            if (kb.spaceKey.wasPressedThisFrame) gm.StartWave();
            if (kb.fKey.wasPressedThisFrame) gm.ToggleFastForward();
            if (kb.pKey.wasPressedThisFrame) gm.TogglePause();
            if (kb.mKey.wasPressedThisFrame) Sfx.Muted = !Sfx.Muted;
            if (kb.rKey.wasPressedThisFrame && !gm.Paused) gm.RepairCity();
        }

        // ---------- Placing ----------

        public void TogglePlacing(TowerData tower)
        {
            if (gm.IsOver || gm.Paused) return;
            SetPlacing(Placing == tower ? null : tower);
        }

        void SetPlacing(TowerData tower)
        {
            if (tower != null && (!gm.CanAfford(tower.cost) || !gm.IsUnlocked(tower))) tower = null;
            Placing = tower;
            if (tower != null) Selected = null;
            SelectionChanged?.Invoke();
        }

        /// <summary>Builds a tower on a cell if the tile is free and the player can pay. Returns the tower, or null.</summary>
        public Tower TryPlace(TowerData data, Vector2Int cell)
        {
            if (gm.IsOver || !gm.IsUnlocked(data) || !gm.Map.CanBuild(cell) || !gm.TrySpend(data.cost)) return null;
            var go = new GameObject(data.displayName);
            go.transform.position = gm.Map.CellToWorld(cell);
            var tower = go.AddComponent<Tower>();
            tower.Init(data, cell, data.cost);
            gm.Map.SetTower(cell, tower);
            Effects.Burst(go.transform.position, new Color(1f, 1f, 1f, 0.6f), 1.2f);
            Sfx.Play(Sound.Build);
            return tower;
        }

        // ---------- Selecting and selling ----------

        public void SelectTower(Tower tower)
        {
            Selected = tower;
            Placing = null;
            SelectionChanged?.Invoke();
        }

        public void ClearSelection()
        {
            Placing = null;
            Selected = null;
            SelectionChanged?.Invoke();
        }

        /// <summary>Changes which monster the selected tower shoots at (First, Last, Strongest).</summary>
        public void CycleSelectedTargeting(int step)
        {
            if (Selected == null || gm.IsOver) return;
            Selected.CycleTargeting(step);
            SelectionChanged?.Invoke();
        }

        public bool CanUpgradeSelected => Selected != null && Selected.CanUpgrade && gm.CanAfford(Selected.UpgradeCost) && !gm.IsOver;

        /// <summary>Pays for and applies one upgrade to the selected tower.</summary>
        public void UpgradeSelected()
        {
            if (Selected == null || gm.IsOver || !Selected.CanUpgrade) return;
            if (!gm.TrySpend(Selected.UpgradeCost))
            {
                Sfx.Play(Sound.Denied);
                return;
            }
            Selected.Upgrade();
            Effects.Burst(Selected.transform.position, new Color(1f, 0.85f, 0.25f, 0.8f), 1.4f);
            Sfx.Play(Sound.Upgrade);
            SelectionChanged?.Invoke();
        }

        public bool CanUpgradeElement(MagicElement e) =>
            Selected != null && !gm.IsOver && Selected.CanUpgradeElement(e) && gm.CanAfford(Selected.ElementUpgradeCost(e));

        /// <summary>Unlocks or levels up one of the selected Wizard's schools of magic.</summary>
        public void UpgradeSelectedElement(MagicElement e)
        {
            if (Selected == null || gm.IsOver || !Selected.CanUpgradeElement(e)) return;
            if (!gm.TrySpend(Selected.ElementUpgradeCost(e)))
            {
                Sfx.Play(Sound.Denied);
                return;
            }
            bool firstTime = Selected.ElementLevel(e) == 0;
            Selected.UpgradeElement(e);
            if (firstTime) Selected.UseElement(e); // a newly unlocked school is put to use straight away
            Effects.Burst(Selected.transform.position, ElementColors.Of(e), 1.4f);
            Sfx.Play(Sound.Upgrade);
            SelectionChanged?.Invoke();
        }

        /// <summary>Switches the selected Wizard to a school it has already unlocked.</summary>
        public void UseSelectedElement(MagicElement e)
        {
            if (Selected == null || gm.IsOver || Selected.ElementLevel(e) == 0) return;
            Selected.UseElement(e);
            SelectionChanged?.Invoke();
        }

        public int SellValue(Tower t) => Mathf.RoundToInt(t.GoldSpent * gm.Level.sellRefund);

        public void SellSelected()
        {
            if (Selected == null || gm.IsOver) return;
            gm.AddGold(SellValue(Selected));
            gm.Map.SetTower(Selected.Cell, null);
            Effects.Burst(Selected.transform.position, new Color(1f, 0.85f, 0.2f, 0.7f), 1f);
            Sfx.Play(Sound.Sell);
            Destroy(Selected.gameObject);
            Selected = null;
            SelectionChanged?.Invoke();
        }

        // ---------- Previews ----------

        void UpdatePreviews(bool onMap, Vector2Int cell)
        {
            if (Placing != null)
            {
                if (!onMap)
                {
                    HidePreviews();
                    return;
                }
                Vector3 pos = gm.Map.CellToWorld(cell);
                bool ok = gm.Map.CanBuild(cell) && gm.CanAfford(Placing.cost);
                hover.enabled = true;
                hover.transform.position = pos;
                hover.color = ok ? HoverOk : HoverBad;
                ShowRange(pos, Placing.range);
                ghost.enabled = true;
                ghost.transform.position = pos;
                var c = Placing.topColor;
                ghost.color = new Color(c.r, c.g, c.b, 0.6f);
                return;
            }

            ghost.enabled = false;
            if (onMap && (gm.Map.GetTower(cell) != null || gm.Map.CanBuild(cell)))
            {
                hover.enabled = true;
                hover.color = HoverOk;
                hover.transform.position = gm.Map.CellToWorld(cell);
            }
            else hover.enabled = false;
            ShowSelectedRange();
        }

        void ShowSelectedRange()
        {
            if (Selected != null) ShowRange(Selected.transform.position, Selected.Range);
            else range.enabled = false;

            // While Upgrade is hovered, the extra reach the upgrade buys shows as a green band.
            bool preview = Selected != null && PreviewUpgrade && Selected.CanUpgrade;
            upgradeRange.enabled = preview;
            if (preview)
            {
                float pulse = 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 6f);
                upgradeRange.transform.position = Selected.transform.position;
                upgradeRange.transform.localScale = Vector3.one * Selected.Data.RangeAt(Selected.Level + 1) * 2f * pulse;
            }
        }

        void ShowRange(Vector3 pos, float radius)
        {
            range.enabled = true;
            range.transform.position = pos;
            range.transform.localScale = Vector3.one * radius * 2f;
        }

        void HidePreviews()
        {
            if (hover == null) return;
            hover.enabled = false;
            range.enabled = false;
            upgradeRange.enabled = false;
            ghost.enabled = false;
        }
    }
}
