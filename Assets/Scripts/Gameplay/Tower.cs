using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>Picks a monster in range by its targeting mode and fires at it.</summary>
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
        public float Damage => Data.DamageAt(Level);
        public float Range => Data.RangeAt(Level);
        public bool CanUpgrade => Level < Data.maxLevel;

        TowerVisual visual;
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
            GoldSpent += Data.UpgradeCost;
            Level++;
            visual.SetLevel(Level);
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
                    return a.Distance < b.Distance;
                case TargetMode.Strongest:
                    // Most health left; on a tie, the one further along.
                    if (!Mathf.Approximately(a.Health, b.Health)) return a.Health > b.Health;
                    return a.Distance > b.Distance;
                default: // First
                    return a.Distance > b.Distance;
            }
        }

        void Fire(Monster target)
        {
            var go = new GameObject($"{Data.displayName} shot");
            go.AddComponent<Projectile>().Init(Data, Damage, transform.position, target);
            Sfx.Play(Data.look == TowerLook.Cannon || Data.look == TowerLook.Ballista ? Sound.CannonShot : Sound.ArrowShot);
            visual.Recoil();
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

        public static string Short(this TargetMode mode) => mode.ToString();
    }
}
