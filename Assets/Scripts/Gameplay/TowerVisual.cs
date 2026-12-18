using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>
    /// Draws a tower from simple shapes (or from TowerData.sprite when one is set):
    /// a fixed base plus a turret that turns to aim and kicks back when it fires.
    /// </summary>
    public class TowerVisual : MonoBehaviour
    {
        Transform turret;
        Transform kick;   // the part of the turret that recoils
        float recoil;
        Transform levelMarks;

        public static TowerVisual Create(Transform parent, TowerData data)
        {
            var go = new GameObject("Visual");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<TowerVisual>();
            v.Build(data);
            return v;
        }

        void Build(TowerData data)
        {
            var root = transform;
            const int o = SortOrder.Tower;
            SpriteFactory.Create("Shadow", root, SpriteFactory.Circle, new Color(0, 0, 0, 0.3f), o, new Vector3(0.05f, -0.06f), 0.92f);

            turret = new GameObject("Turret").transform;
            turret.SetParent(root, false);
            kick = new GameObject("Kick").transform;
            kick.SetParent(turret, false);

            if (data.sprite != null)
            {
                var b = data.sprite.bounds.size;
                SpriteFactory.Create("Sprite", kick, data.sprite, Color.white, o + 4, Vector3.zero, 0.9f / Mathf.Max(b.x, b.y, 0.01f));
                return;
            }

            if (data.look == TowerLook.Cannon || data.look == TowerLook.Ballista) BuildCannon(data, root, o);
            else BuildArcher(data, root, o);
        }

        void BuildArcher(TowerData data, Transform root, int o)
        {
            Color stone = new Color(0.55f, 0.52f, 0.48f);
            Color stoneDark = new Color(0.33f, 0.31f, 0.29f);
            Color wood = data.baseColor;
            Color woodDark = Color.Lerp(wood, Color.black, 0.45f);

            // Square stone footing with corner posts, and a round wooden platform on top.
            SpriteFactory.Create("Footing", root, SpriteFactory.Square, stoneDark, o + 1, Vector3.zero, 0.84f);
            SpriteFactory.Create("Stone", root, SpriteFactory.Square, stone, o + 1, Vector3.zero, 0.74f);
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(i % 2 == 0 ? -0.33f : 0.33f, i < 2 ? -0.33f : 0.33f);
                SpriteFactory.Create("Post", root, SpriteFactory.Square, woodDark, o + 2, p, 0.18f);
            }
            SpriteFactory.Create("Rim", root, SpriteFactory.Circle, woodDark, o + 2, Vector3.zero, 0.64f);
            SpriteFactory.Create("Platform", root, SpriteFactory.Circle, wood, o + 2, Vector3.zero, 0.56f);
            for (int i = -1; i <= 1; i++)
                SpriteFactory.Create("Plank", root, SpriteFactory.Square, woodDark * new Color(1, 1, 1, 0.6f), o + 2,
                    new Vector3(i * 0.15f, 0), new Vector2(0.025f, 0.5f));

            // The archer, seen from above: shoulders, hood, and a drawn bow with an arrow.
            Color hood = data.topColor;
            SpriteFactory.Create("Shoulders", kick, SpriteFactory.Circle, Color.Lerp(hood, Color.black, 0.3f), o + 4, new Vector3(-0.03f, 0), new Vector2(0.22f, 0.36f));
            SpriteFactory.Create("Hood", kick, SpriteFactory.Circle, hood, o + 5, new Vector3(-0.02f, 0), 0.22f);
            SpriteFactory.Create("Bow", kick, SpriteFactory.Square, new Color(0.35f, 0.2f, 0.08f), o + 5, new Vector3(0.2f, 0), new Vector2(0.06f, 0.44f));
            SpriteFactory.Create("BowTipA", kick, SpriteFactory.Square, new Color(0.35f, 0.2f, 0.08f), o + 5, new Vector3(0.16f, 0.22f), new Vector2(0.06f, 0.1f))
                .transform.localRotation = Quaternion.Euler(0, 0, -35f);
            SpriteFactory.Create("BowTipB", kick, SpriteFactory.Square, new Color(0.35f, 0.2f, 0.08f), o + 5, new Vector3(0.16f, -0.22f), new Vector2(0.06f, 0.1f))
                .transform.localRotation = Quaternion.Euler(0, 0, 35f);
            SpriteFactory.Create("Arrow", kick, SpriteFactory.Square, new Color(0.9f, 0.85f, 0.7f), o + 6, new Vector3(0.15f, 0), new Vector2(0.34f, 0.035f));
            SpriteFactory.Create("ArrowHead", kick, SpriteFactory.Triangle, new Color(0.75f, 0.78f, 0.82f), o + 6, new Vector3(0.34f, 0), 0.08f);
        }

        void BuildCannon(TowerData data, Transform root, int o)
        {
            Color stone = data.baseColor;
            Color stoneDark = Color.Lerp(stone, Color.black, 0.4f);
            Color iron = data.topColor;
            Color brass = new Color(0.78f, 0.62f, 0.3f);

            // Round stone emplacement with crenellations.
            SpriteFactory.Create("Wall", root, SpriteFactory.Circle, stoneDark, o + 1, Vector3.zero, 0.9f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                SpriteFactory.Create("Merlon", root, SpriteFactory.Square, stone, o + 2,
                    new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 0.37f, 0.16f).transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
            }
            SpriteFactory.Create("Floor", root, SpriteFactory.Circle, Color.Lerp(stone, Color.white, 0.15f), o + 2, Vector3.zero, 0.62f);

            // Barrel on a turning carriage.
            SpriteFactory.Create("Carriage", turret, SpriteFactory.Square, new Color(0.4f, 0.27f, 0.15f), o + 3, new Vector3(-0.04f, 0), new Vector2(0.3f, 0.34f));
            SpriteFactory.Create("Barrel", kick, SpriteFactory.Square, iron, o + 4, new Vector3(0.16f, 0), new Vector2(0.48f, 0.18f));
            SpriteFactory.Create("Muzzle", kick, SpriteFactory.Square, Color.Lerp(iron, Color.black, 0.4f), o + 5, new Vector3(0.4f, 0), new Vector2(0.08f, 0.24f));
            SpriteFactory.Create("Band", kick, SpriteFactory.Square, brass, o + 5, new Vector3(0.06f, 0), new Vector2(0.05f, 0.2f));
            SpriteFactory.Create("Breech", kick, SpriteFactory.Circle, iron, o + 5, new Vector3(-0.08f, 0), 0.26f);
        }

        /// <summary>Turns the turret toward a direction in the world.</summary>
        public void Aim(Vector3 dir)
        {
            if (dir.sqrMagnitude < 1e-6f) return;
            turret.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        public void Recoil() => recoil = 1f;

        /// <summary>Shows the tower's level: gold pips along the front, and a coloured band (silver, then gold).</summary>
        public void SetLevel(int level)
        {
            if (levelMarks != null) Destroy(levelMarks.gameObject);
            levelMarks = new GameObject("Level").transform;
            levelMarks.SetParent(transform, false);
            if (level <= 1) return;

            const int o = SortOrder.Tower;
            Color band = level >= 3 ? new Color(1f, 0.8f, 0.25f, 0.95f) : new Color(0.85f, 0.88f, 0.95f, 0.95f);
            // A ring just inside the base (drawn as a slightly larger disc behind the turret).
            SpriteFactory.Create("Band", levelMarks, SpriteFactory.Circle, band, o + 3, Vector3.zero, 0.44f);
            SpriteFactory.Create("BandInner", levelMarks, SpriteFactory.Circle, Color.Lerp(band, Color.black, 0.35f), o + 3, Vector3.zero, 0.36f);
            for (int i = 0; i < level - 1; i++)
            {
                float x = (i - (level - 2) / 2f) * 0.2f;
                SpriteFactory.Create("PipBack", levelMarks, SpriteFactory.Circle, new Color(0.15f, 0.1f, 0.05f), o + 7, new Vector3(x, -0.4f), 0.17f);
                var star = SpriteFactory.Create("Pip", levelMarks, SpriteFactory.Triangle, new Color(1f, 0.85f, 0.2f), o + 8, new Vector3(x, -0.4f), 0.13f);
                star.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            }
        }

        void Update()
        {
            if (recoil <= 0f) return;
            recoil = Mathf.Max(0f, recoil - Time.deltaTime * 6f);
            kick.localPosition = new Vector3(-0.09f * recoil, 0, 0);
        }
    }
}
