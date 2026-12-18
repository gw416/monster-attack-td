using System.Linq;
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
        SpriteRenderer orb, orbGlow, aura;
        Transform elementMarks;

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
            SpriteFactory.Create("Shadow", root, SpriteFactory.SoftCircle, new Color(0, 0, 0, 0.45f), o, new Vector3(0.07f, -0.09f), 1.08f);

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

            switch (data.look)
            {
                case TowerLook.Cannon:
                case TowerLook.Ballista: BuildCannon(data, root, o); break;
                case TowerLook.Sniper: BuildSniper(data, root, o); break;
                case TowerLook.Trebuchet: BuildTrebuchet(data, root, o); break;
                case TowerLook.Wizard: BuildWizard(data, root, o); break;
                default: BuildArcher(data, root, o); break;
            }
            Polish(root, o);
        }

        /// <summary>Shades the parts and outlines the base and the turret, each as one shape.</summary>
        void Polish(Transform root, int o)
        {
            var baseGroup = new GameObject("Base").transform;
            baseGroup.SetParent(root, false);
            foreach (Transform child in root.Cast<Transform>().ToList())
                if (child != turret && child != baseGroup && child.name != "Shadow") child.SetParent(baseGroup, false);
            ArtPolish.Apply(baseGroup, o + 1);
            ArtPolish.Apply(turret, o + 4);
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

        void BuildSniper(TowerData data, Transform root, int o)
        {
            Color stone = new Color(0.6f, 0.6f, 0.62f);
            Color stoneDark = new Color(0.36f, 0.37f, 0.4f);
            // A tall round lookout: stone ring, wooden floor, and a hooded marksman with a long bow.
            SpriteFactory.Create("Wall", root, SpriteFactory.Circle, stoneDark, o + 1, Vector3.zero, 0.88f);
            SpriteFactory.Create("Stone", root, SpriteFactory.Circle, stone, o + 1, Vector3.zero, 0.76f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f + 0.3f;
                SpriteFactory.Create("Block", root, SpriteFactory.Square, stoneDark, o + 2, new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 0.33f, 0.1f);
            }
            SpriteFactory.Create("Floor", root, SpriteFactory.Circle, data.baseColor, o + 2, Vector3.zero, 0.5f);

            Color cloak = data.topColor;
            SpriteFactory.Create("Shoulders", kick, SpriteFactory.Circle, Color.Lerp(cloak, Color.black, 0.35f), o + 4, new Vector3(-0.05f, 0), new Vector2(0.22f, 0.34f));
            SpriteFactory.Create("Hood", kick, SpriteFactory.Circle, cloak, o + 5, new Vector3(-0.04f, 0), 0.2f);
            SpriteFactory.Create("HoodTip", kick, SpriteFactory.Triangle, cloak, o + 5, new Vector3(-0.17f, 0), 0.1f).transform.localRotation = Quaternion.Euler(0, 0, 180f);
            var wood = new Color(0.3f, 0.18f, 0.08f);
            SpriteFactory.Create("Longbow", kick, SpriteFactory.Square, wood, o + 5, new Vector3(0.22f, 0), new Vector2(0.05f, 0.62f));
            SpriteFactory.Create("TipA", kick, SpriteFactory.Square, wood, o + 5, new Vector3(0.18f, 0.31f), new Vector2(0.05f, 0.1f)).transform.localRotation = Quaternion.Euler(0, 0, -35f);
            SpriteFactory.Create("TipB", kick, SpriteFactory.Square, wood, o + 5, new Vector3(0.18f, -0.31f), new Vector2(0.05f, 0.1f)).transform.localRotation = Quaternion.Euler(0, 0, 35f);
            SpriteFactory.Create("Arrow", kick, SpriteFactory.Square, new Color(0.9f, 0.85f, 0.7f), o + 6, new Vector3(0.2f, 0), new Vector2(0.46f, 0.03f));
            SpriteFactory.Create("ArrowHead", kick, SpriteFactory.Triangle, new Color(0.75f, 0.78f, 0.82f), o + 6, new Vector3(0.45f, 0), 0.08f);
        }

        void BuildTrebuchet(TowerData data, Transform root, int o)
        {
            Color wood = data.baseColor;
            Color woodDark = Color.Lerp(wood, Color.black, 0.45f);
            // Wooden platform; the frame, arm and counterweight turn together to aim.
            SpriteFactory.Create("Platform", root, SpriteFactory.Square, woodDark, o + 1, Vector3.zero, 0.86f);
            SpriteFactory.Create("Deck", root, SpriteFactory.Square, wood, o + 1, Vector3.zero, 0.76f);
            for (int i = -1; i <= 1; i++)
                SpriteFactory.Create("Plank", root, SpriteFactory.Square, new Color(0, 0, 0, 0.18f), o + 1, new Vector3(0, i * 0.2f), new Vector2(0.76f, 0.025f));
            foreach (var p in new[] { new Vector3(-0.34f, -0.34f), new Vector3(0.34f, -0.34f), new Vector3(-0.34f, 0.34f), new Vector3(0.34f, 0.34f) })
                SpriteFactory.Create("Wheel", root, SpriteFactory.Circle, new Color(0.2f, 0.13f, 0.06f), o + 2, p, 0.16f);

            SpriteFactory.Create("FrameL", turret, SpriteFactory.Square, woodDark, o + 3, new Vector3(0, 0.2f), new Vector2(0.5f, 0.08f));
            SpriteFactory.Create("FrameR", turret, SpriteFactory.Square, woodDark, o + 3, new Vector3(0, -0.2f), new Vector2(0.5f, 0.08f));
            SpriteFactory.Create("Axle", turret, SpriteFactory.Square, new Color(0.3f, 0.3f, 0.32f), o + 4, Vector3.zero, new Vector2(0.06f, 0.46f));
            SpriteFactory.Create("Arm", kick, SpriteFactory.Square, Color.Lerp(wood, Color.white, 0.15f), o + 5, new Vector3(0.08f, 0), new Vector2(0.72f, 0.07f));
            SpriteFactory.Create("Counterweight", kick, SpriteFactory.Square, new Color(0.35f, 0.35f, 0.38f), o + 6, new Vector3(-0.26f, 0), new Vector2(0.18f, 0.24f));
            SpriteFactory.Create("Sling", kick, SpriteFactory.Circle, new Color(0.5f, 0.4f, 0.3f), o + 6, new Vector3(0.44f, 0), 0.16f);
            SpriteFactory.Create("Stone", kick, SpriteFactory.Circle, data.projectileColor, o + 7, new Vector3(0.44f, 0), 0.11f);
        }

        void BuildWizard(TowerData data, Transform root, int o)
        {
            Color stone = data.baseColor;
            Color stoneDark = Color.Lerp(stone, Color.black, 0.4f);
            // A round mage tower with a rune circle; the wizard and staff orb turn to aim.
            SpriteFactory.Create("Wall", root, SpriteFactory.Circle, stoneDark, o + 1, Vector3.zero, 0.9f);
            SpriteFactory.Create("Floor", root, SpriteFactory.Circle, stone, o + 1, Vector3.zero, 0.78f);
            aura = SpriteFactory.Create("Aura", root, SpriteFactory.Circle, new Color(0.7f, 0.4f, 1f, 0.25f), o + 2, Vector3.zero, 0.66f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                SpriteFactory.Create("Rune", root, SpriteFactory.Triangle, new Color(1f, 1f, 1f, 0.35f), o + 2,
                    new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * 0.3f, 0.08f).transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
            }

            Color robe = data.topColor;
            SpriteFactory.Create("Robe", kick, SpriteFactory.Circle, Color.Lerp(robe, Color.black, 0.3f), o + 4, new Vector3(-0.04f, 0), new Vector2(0.26f, 0.36f));
            SpriteFactory.Create("HatBrim", kick, SpriteFactory.Circle, robe, o + 5, new Vector3(-0.03f, 0), 0.28f);
            SpriteFactory.Create("HatTip", kick, SpriteFactory.Circle, Color.Lerp(robe, Color.white, 0.25f), o + 6, new Vector3(-0.03f, 0), 0.12f);
            SpriteFactory.Create("Star", kick, SpriteFactory.Triangle, new Color(1f, 0.9f, 0.4f), o + 7, new Vector3(-0.03f, 0), 0.07f);
            SpriteFactory.Create("Staff", kick, SpriteFactory.Square, new Color(0.35f, 0.22f, 0.1f), o + 5, new Vector3(0.2f, -0.12f), new Vector2(0.38f, 0.04f));
            orbGlow = SpriteFactory.Create("OrbGlow", kick, SpriteFactory.Circle, new Color(0.7f, 0.4f, 1f, 0.4f), o + 6, new Vector3(0.4f, -0.12f), 0.22f);
            orb = SpriteFactory.Create("Orb", kick, SpriteFactory.Circle, new Color(0.85f, 0.7f, 1f), o + 7, new Vector3(0.4f, -0.12f), 0.11f);
        }

        /// <summary>Colours the Wizard's orb and aura by its school of magic, with dots for that school's level.</summary>
        public void SetElement(MagicElement element, int level)
        {
            if (orb == null) return;
            Color c = ElementColors.Of(element);
            orb.color = Color.Lerp(c, Color.white, 0.4f);
            orbGlow.color = new Color(c.r, c.g, c.b, 0.5f);
            aura.color = new Color(c.r, c.g, c.b, 0.3f);

            if (elementMarks != null) Destroy(elementMarks.gameObject);
            elementMarks = new GameObject("Element Level").transform;
            elementMarks.SetParent(transform, false);
            for (int i = 0; i < level; i++)
                SpriteFactory.Create("Dot", elementMarks, SpriteFactory.Circle, c, SortOrder.Tower + 8, new Vector3(-0.38f, 0.3f - i * 0.15f), 0.11f);
        }

        /// <summary>Turns the turret toward a direction in the world.</summary>
        public void Aim(Vector3 dir)
        {
            if (dir.sqrMagnitude < 1e-6f) return;
            turret.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        public void Recoil() => recoil = 1f;

        /// <summary>Shows the tower's level: gold pips along the front, and a coloured band (bronze, silver, then gold).</summary>
        public void SetLevel(int level)
        {
            if (levelMarks != null) Destroy(levelMarks.gameObject);
            levelMarks = new GameObject("Level").transform;
            levelMarks.SetParent(transform, false);
            if (level <= 1) return;

            const int o = SortOrder.Tower;
            // A band under the turret: bronze (2-3), silver (4-5), gold (6).
            Color band = level >= 6 ? new Color(1f, 0.82f, 0.25f, 0.95f)
                : level >= 4 ? new Color(0.85f, 0.88f, 0.95f, 0.95f)
                : new Color(0.8f, 0.5f, 0.25f, 0.95f);
            SpriteFactory.Create("Band", levelMarks, SpriteFactory.Circle, band, o + 3, Vector3.zero, 0.44f);
            SpriteFactory.Create("BandInner", levelMarks, SpriteFactory.Circle, Color.Lerp(band, Color.black, 0.35f), o + 3, Vector3.zero, 0.36f);
            // One star per upgrade along the front edge.
            int stars = level - 1;
            for (int i = 0; i < stars; i++)
            {
                float x = (i - (stars - 1) / 2f) * 0.16f;
                SpriteFactory.Create("PipBack", levelMarks, SpriteFactory.Circle, new Color(0.15f, 0.1f, 0.05f), o + 8, new Vector3(x, -0.4f), 0.15f);
                var star = SpriteFactory.Create("Pip", levelMarks, SpriteFactory.Triangle, new Color(1f, 0.85f, 0.2f), o + 9, new Vector3(x, -0.4f), 0.11f);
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
