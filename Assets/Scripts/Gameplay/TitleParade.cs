using System.Collections.Generic;
using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>
    /// Decorative monsters that march along the path behind the title screen.
    /// They are only drawings: towers ignore them and they never cost lives.
    /// </summary>
    public class TitleParade : MonoBehaviour
    {
        GameManager gm;
        float spawnTimer;
        int count;

        public static TitleParade Begin(GameManager gm)
        {
            var p = new GameObject("Title Parade").AddComponent<TitleParade>();
            p.gm = gm;
            return p;
        }

        public void Stop() => Destroy(gameObject);

        void Update()
        {
            spawnTimer -= Time.unscaledDeltaTime;
            if (spawnTimer > 0f || gm.Level.waves.Count == 0) return;

            // Take monster types from the level's waves, in turn.
            var types = new List<MonsterData>();
            foreach (var w in gm.Level.waves)
                foreach (var g in w.groups)
                    if (g.monster != null && !types.Contains(g.monster)) types.Add(g.monster);
            if (types.Count == 0) return;

            var data = types[count % types.Count];
            count++;
            var walker = new GameObject($"Parade {data.displayName}").AddComponent<ParadeWalker>();
            walker.transform.SetParent(transform, false);
            walker.Init(data, gm.Map.PathPoints, (count % 5 - 2) * 0.12f);
            spawnTimer = Random.Range(0.6f, 1.3f);
        }
    }

    /// <summary>One marching monster drawing that follows the path, then disappears at the city.</summary>
    public class ParadeWalker : MonoBehaviour
    {
        IReadOnlyList<Vector3> path;
        MonsterData data;
        int next = 1;
        float lane;
        Vector3 centre;
        MonsterVisual visual;

        public void Init(MonsterData monster, IReadOnlyList<Vector3> pathPoints, float laneOffset)
        {
            data = monster;
            path = pathPoints;
            lane = laneOffset;
            centre = path[0];
            transform.position = centre;
            var group = gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
            group.sortingOrder = SortOrder.Monster;
            visual = MonsterVisual.Create(transform, monster);
        }

        void Update()
        {
            float step = data.speed * 1.2f * Time.deltaTime;
            Vector3 dir = Vector3.right;
            while (step > 0f && next < path.Count)
            {
                Vector3 to = path[next] - centre;
                float d = to.magnitude;
                if (d < 1e-5f) { next++; continue; }
                dir = to / d;
                if (d <= step) { centre = path[next]; step -= d; next++; }
                else { centre += dir * step; step = 0f; }
            }
            transform.position = centre + new Vector3(-dir.y, dir.x) * lane;
            visual.Face(dir);
            if (next >= path.Count) Destroy(gameObject);
        }
    }
}
