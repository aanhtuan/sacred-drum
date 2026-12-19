using System;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    internal static class FieldPopulation
    {
        // Each pair stays in a strip left open by both wall layouts.
        private static readonly (float x, float y, float end)[] Runs =
        {
            (32,30,39), (38,32,45), (20,28,26), (4,24,11), (20,22,27),
            (30,24,37), (34,13,38), (10,14,16), (19,3,26), (31,7,37)
        };

        internal static void Populate(MapCycle cycle)
        {
            var source = UnityEngine.Object.FindAnyObjectByType<FieldForager>();
            if (source)
            {
                foreach (var run in Runs)
                {
                    var start = new Vector2(run.x + .5f, -run.y - .5f);
                    var rat = UnityEngine.Object.Instantiate(source, start, Quaternion.identity, source.transform.parent);
                    rat.name = $"Chuột đồng · {run.x}/{run.y}";
                    rat.SetFarmRun(start, new Vector2(run.end + .5f, start.y));
                }
            }
            if (cycle.enemyRoutes.Length == 0) return;
            var template = cycle.enemyRoutes[0].enemy;
            int first = cycle.enemyRoutes.Length;
            Array.Resize(ref cycle.enemyRoutes, first + 4);
            Add(0, 32, 30, 41, 33);
            Add(1, 35, 22, 42, 24);
            Add(2, 5, 16, 14, 14);
            Add(3, 18, 5, 27, 3);

            void Add(int index, int x, int y, int end, int alt)
            {
                Vector2 a = new(x + .5f, -y - .5f), b = new(end + .5f, a.y);
                Vector2 d = new(x + .5f, -alt - .5f);
                var guard = UnityEngine.Object.Instantiate(template, a, Quaternion.identity, template.transform.parent);
                guard.name = $"Bù nhìn bắn rơm {index + 1}";
                guard.EnableStraw(index % 2 == 1);
                cycle.enemyRoutes[first + index] = new MapCycle.EnemyRoute
                {
                    enemy = guard, routeA = new[] { a, b }, routeB = new[] { d, new Vector2(b.x, d.y) }
                };
            }
        }
    }
}
