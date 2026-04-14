using System;
using System.Collections.Generic;
using UnityEngine;

public static class IntersectionSolver
{
    class IntersectionInfo
    {
        public float t;
        public Vector2 point;
    }

    public static void EnsureIntersect(List<Vector2[]> roads)
    {
        // (roadIdx, segmentIdx) -> intersections
        var map = new Dictionary<(int, int), List<IntersectionInfo>>();

        int roadCount = roads.Count;

        for (int i = 0; i < roadCount; i++)
        {
            var roadA = roads[i];

            for (int j = 0; j < roadA.Length - 1; j++)
            {
                Vector2 a1 = roadA[j];
                Vector2 a2 = roadA[j + 1];

                for (int k = i; k < roadCount; k++)
                {
                    var roadB = roads[k];

                    for (int l = 0; l < roadB.Length - 1; l++)
                    {
                        // 避免同一条segment自己和自己算
                        if (i == k && j == l) continue;

                        Vector2 b1 = roadB[l];
                        Vector2 b2 = roadB[l + 1];

                        if (SegmentIntersect(a1, a2, b1, b2,
                            out float ta, out float tb, out Vector2 p))
                        {
                            // 加入 A
                            AddIntersection(map, (i, j), ta, p);

                            // 加入 B
                            AddIntersection(map, (k, l), tb, p);
                        }
                    }
                }
            }
        }

        // Step 2：插入
        for (int i = 0; i < roadCount; i++)
        {
            var road = roads[i];
            var newPoints = new List<Vector2>();

            for (int j = 0; j < road.Length - 1; j++)
            {
                Vector2 start = road[j];
                Vector2 end = road[j + 1];

                newPoints.Add(start);

                if (map.TryGetValue((i, j), out var list))
                {
                    // 按 t 排序
                    list.Sort((a, b) => a.t.CompareTo(b.t));

                    foreach (var inter in list)
                    {
                        // 避免重复点（非常重要）
                        if ((inter.point - start).sqrMagnitude < 1e-6f) continue;
                        if ((inter.point - end).sqrMagnitude < 1e-6f) continue;

                        newPoints.Add(inter.point);
                    }
                }
            }

            // 最后一个点
            newPoints.Add(road[road.Length - 1]);

            roads[i] = newPoints.ToArray();
        }
    }

    static void AddIntersection(
        Dictionary<(int, int), List<IntersectionInfo>> map,
        (int, int) key,
        float t,
        Vector2 p)
    {
        if (!map.TryGetValue(key, out var list))
        {
            list = new List<IntersectionInfo>();
            map[key] = list;
        }

        list.Add(new IntersectionInfo { t = t, point = p });
    }

    // 线段相交（返回 t 参数）
    static bool SegmentIntersect(
        Vector2 p, Vector2 p2,
        Vector2 q, Vector2 q2,
        out float t, out float u,
        out Vector2 intersection)
    {
        intersection = Vector2.zero;
        t = u = 0;

        Vector2 r = p2 - p;
        Vector2 s = q2 - q;

        float rxs = Cross(r, s);
        float qpxr = Cross(q - p, r);

        if (Mathf.Abs(rxs) < 1e-6f)
        {
            // 平行或共线（这里直接忽略）
            return false;
        }

        t = Cross(q - p, s) / rxs;
        u = Cross(q - p, r) / rxs;

        if (t >= 0 && t <= 1 && u >= 0 && u <= 1)
        {
            intersection = p + t * r;
            return true;
        }

        return false;
    }

    static float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }
}