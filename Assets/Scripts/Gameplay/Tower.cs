using System.Collections.Generic;
using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>Picks a monster in range by its targeting mode and attacks it.</summary>
    public class Tower : MonoBehaviour
    {
        public TowerData Data { get; private set; }
        public Vector2Int Cell { get; private set; }
        /// <summary>Gold spent on this tower so far (used for the sell refund).</summary>
        public int GoldSpent { get; private set; }
        /// <summary>Which monster in range this tower shoots at. Players can change it during play.</summary>
        public TargetMode Targeting { get; set; }
        /// <summary>1 when built; each upgrade adds one, up to TowerData.maxLevel.</summary>
        public int Level { get; private set; } = 1;
        /// <summary>The Wizard's school of magic in use (None = plain arcane bolts, and for other towers).</summary>
        public MagicElement Element { get; private set; }
        readonly Dictionary<MagicElement, int> elementLevels = new Dictionary<MagicElement, int>();

        /// <summary>0 = not unlocked yet.</summary>
        public int ElementLevel(MagicElement e) => elementLevels.TryGetValue(e, out int l) ? l : 0;
        /// <summary>A Wizard picks one school for good: once chosen, the other two are closed to it.</summary>
        public bool IsElementBlocked(MagicElement e) => Element != MagicElement.None && e != Element;
        public bool CanUpgradeElement(MagicElement e) => Data.hasElements && e != MagicElement.None && !IsElementBlocked(e) && ElementLevel(e) < Data.elementMaxLevel;
        public int ElementUpgradeCost(MagicElement e) => Data.ElementCostAt(ElementLevel(e));

        public float BaseDamage => Data.DamageAt(Level);
        /// <summary>Damage per hit, including the Wizard's element.</summary>
        public float Damage => BaseDamage * ElementMultiplier;
        public float Range => Data.RangeAt(Level);
        public bool CanUpgrade => Level < Data.maxLevel;
        public int UpgradeCost => Data.UpgradeCostAt(Level);

        float ElementMultiplier => Data.ElementDamageMultiplier(Element, ElementLevel(Element));

        TowerVisual visual;
        int waterShots;
        int fireShots;
        float cooldown;

        public void Init(TowerData data, Vector2Int cell, int goldSpent)
        {
            Data = data;
            Cell = cell;
            GoldSpent = goldSpent;
            Targeting = data.defaultTargeting;
            name = data.displayName;
            visual = TowerVisual.Create(transform, data);
        }

        /// <summary>Raises the tower one level. The caller pays; this records the gold for the sell refund.</summary>
        public void Upgrade()
        {
            if (!CanUpgrade) return;
            GoldSpent += UpgradeCost;
            Level++;
            visual.SetLevel(Level);
        }

        /// <summary>Unlocks or levels up one school of magic. The caller pays; this records the gold for the sell refund.
        /// The first school unlocked becomes the one in use.</summary>
        public void UpgradeElement(MagicElement element)
        {
            if (!CanUpgradeElement(element)) return;
            GoldSpent += ElementUpgradeCost(element);
            elementLevels[element] = ElementLevel(element) + 1;
            if (Element == MagicElement.None) Element = element;
            visual.SetElement(Element, ElementLevel(Element));
        }

        /// <summary>Switches to a school of magic already unlocked (free).</summary>
        public void UseElement(MagicElement element)
        {
            if (ElementLevel(element) == 0) return;
            Element = element;
            visual.SetElement(Element, ElementLevel(Element));
        }

        /// <summary>Moves to the next targeting mode (First, Last, Strongest, then back to First).</summary>
        public void CycleTargeting(int step = 1)
        {
            int count = System.Enum.GetValues(typeof(TargetMode)).Length;
            Targeting = (TargetMode)(((int)Targeting + step + count) % count);
        }

        void Update()
        {
            cooldown -= Time.deltaTime;
            var target = FindTarget();
            if (target == null) return;

            visual.Aim(target.transform.position - transform.position);

            if (cooldown > 0f) return;
            Fire(target);
            cooldown = 1f / Data.fireRate;
        }

        public Monster FindTarget()
        {
            Monster best = null;
            float rangeSq = Range * Range;
            Vector3 pos = transform.position;
            foreach (var m in Monster.Active)
            {
                if (!m.IsAlive) continue;
                if ((m.transform.position - pos).sqrMagnitude > rangeSq) continue;
                if (best == null || IsBetter(m, best)) best = m;
            }
            return best;
        }

        bool IsBetter(Monster a, Monster b)
        {
            switch (Targeting)
            {
                case TargetMode.Last:
                    return a.Remaining > b.Remaining;
                case TargetMode.Strongest:
                    // Most health left; on a tie, the one closest to the city.
                    if (!Mathf.Approximately(a.Health, b.Health)) return a.Health > b.Health;
                    return a.Remaining < b.Remaining;
                default: // First: closest to the city
                    return a.Remaining < b.Remaining;
            }
        }

        void Fire(Monster target)
        {
            visual.Recoil();
            Vector3 origin = transform.position;

            if (Data.hasElements && Element == MagicElement.Lightning)
            {
                Lightning(target);
                return;
            }

            var shot = new GameObject($"{Data.displayName} shot").AddComponent<Projectile>();
            if (Data.pierce)
            {
                shot.InitPierce(Data, Damage, origin, target.transform.position, Range + 0.5f);
                Sfx.Play(Sound.BoulderThrow);
                return;
            }

            shot.Init(Data, Damage, origin, target, Element);
            if (Data.hasElements && Element == MagicElement.Fire && ++fireShots % Mathf.Max(1, Data.firePatchEvery) == 0)
            {
                var d = Data;
                float burn = Damage * d.fireBurnFraction;
                shot.OnImpact = pos => FirePatch.Create(pos, d.firePatchRadius, d.firePatchSeconds, burn, d.fireBurnSeconds);
            }
            if (Data.hasElements && Element == MagicElement.Water && ++waterShots % Mathf.Max(1, Data.waterPuddleEvery) == 0)
            {
                var d = Data;
                int lvl = ElementLevel(MagicElement.Water);
                shot.OnImpact = pos => WaterPuddle.Create(pos, d.WaterRadiusAt(lvl), d.waterPuddleSeconds, d.WaterSlowAt(lvl), d.waterSlowLinger);
            }

            switch (Data.look)
            {
                case TowerLook.Cannon:
                case TowerLook.Ballista: Sfx.Play(Sound.CannonShot); break;
                case TowerLook.Sniper: Sfx.Play(Sound.SniperShot); break;
                case TowerLook.Wizard: Sfx.Play(Element == MagicElement.Fire ? Sound.FireCast : Sound.MagicCast); break;
                default: Sfx.Play(Sound.ArrowShot); break;
            }
        }

        /// <summary>Zaps the target, then jumps to any monster close to one already hit, and so on.</summary>
        void Lightning(Monster first)
        {
            float damage = Damage;
            float jump = Data.LightningChainRangeAt(ElementLevel(MagicElement.Lightning));
            float jumpSq = jump * jump;
            var hit = new List<Monster> { first };
            var points = new List<Vector3> { transform.position + new Vector3(0, 0.25f), first.transform.position };
            for (int i = 0; i < hit.Count; i++)
            {
                Vector3 from = hit[i].transform.position;
                foreach (var m in Monster.Active)
                {
                    if (!m.IsAlive || hit.Contains(m)) continue;
                    if ((m.transform.position - from).sqrMagnitude > jumpSq) continue;
                    hit.Add(m);
                    LightningBolt.Create(from, m.transform.position, 0.7f);
                }
            }
            LightningBolt.Create(points[0], points[1], 1f);
            foreach (var m in hit) m.TakeDamage(damage);
            Sfx.Play(Sound.Zap);
        }
    }

    public static class TargetModeNames
    {
        public static string Describe(this TargetMode mode)
        {
            switch (mode)
            {
                case TargetMode.Last: return "Last  (closest to the spawn)";
                case TargetMode.Strongest: return "Strongest  (most health)";
                default: return "First  (closest to the city)";
            }
        }
    }
}
