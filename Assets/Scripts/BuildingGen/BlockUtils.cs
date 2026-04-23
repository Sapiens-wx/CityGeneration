using UnityEngine;
using System.Collections.Generic;

public static class BlockUtils
{
    #region Shrink
    public static void Shrink(List<RoadBlock> blocks, float shrinkDist) {
        foreach(RoadBlock blk in blocks) {
            Shrink(blk, shrinkDist);
        }
    }
    public static void Shrink(RoadBlock block, float shrinkDist)
    {
        var verts = block.vertices;
        int n = verts.Length;

        if (n < 3) return;

        // Step 1: 计算每条边的平移直线
        var lines = new List<Line2D>();

        for (int i = 0; i < n; i++)
        {
            Vector2 a = verts[i];
            Vector2 b = verts[(i + 1) % n];

            Vector2 dir = (b - a).normalized;

            // inward normal（假设 CCW polygon）
            Vector2 normal = new Vector2(-dir.y, dir.x);

            Vector2 offset = normal * shrinkDist;

            lines.Add(new Line2D(a + offset, b + offset));
        }

        // Step 2: 求相邻直线交点
        List<Vector2> newVerts = new List<Vector2>();

        for (int i = 0; i < n; i++)
        {
            Line2D l1 = lines[(i - 1 + n) % n];
            Line2D l2 = lines[i];

            if (LineIntersection(l1, l2, out Vector2 p))
            {
                // Step 3: 防止 shrink 过头（edge flip）
                if (IsValidVertex(p, l1, l2))
                {
                    newVerts.Add(p);
                }
                else
                {
                    // fallback: clamp 到两条线的最近点
                    Vector2 fallback = ClosestPointBetweenLines(l1, l2);
                    newVerts.Add(fallback);
                }
            }
            else
            {
                // 平行情况
                newVerts.Add(l2.a);
            }
        }

        block.vertices = newVerts.ToArray();
    }
    struct Line2D
    {
        public Vector2 a;
        public Vector2 b;

        public Line2D(Vector2 a, Vector2 b)
        {
            this.a = a;
            this.b = b;
        }

        public Vector2 Dir => (b - a).normalized;
    }
    static bool LineIntersection(Line2D l1, Line2D l2, out Vector2 p)
    {
        Vector2 r = l1.b - l1.a;
        Vector2 s = l2.b - l2.a;

        float cross = Cross(r, s);

        if (Mathf.Abs(cross) < 1e-6f)
        {
            p = Vector2.zero;
            return false; // 平行
        }

        float t = Cross(l2.a - l1.a, s) / cross;
        p = l1.a + t * r;
        return true;
    }

    static float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }
    static bool IsValidVertex(Vector2 p, Line2D l1, Line2D l2)
    {
        Vector2 dir1 = l1.Dir;
        Vector2 dir2 = l2.Dir;

        float d1 = Vector2.Dot(p - l1.a, dir1);
        float d2 = Vector2.Dot(p - l2.a, dir2);

        // 必须在 forward 方向
        return d1 >= 0 && d2 >= 0;
    }
    static Vector2 ClosestPointBetweenLines(Line2D l1, Line2D l2)
    {
        // 简化版本：取两条线起点的中点
        return (l1.a + l2.a) * 0.5f;
    }
    #endregion
    #region Split
    public static List<RoadBlock> SubdivideBlocks(List<RoadBlock> blocks, float sizeThreshold) {
        List<RoadBlock> result=new List<RoadBlock>();
        foreach(RoadBlock blk in blocks) {
            int numCuts=Random.Range(BuildingGen.Inst.blockNumCutsMin,BuildingGen.Inst.blockNumCutsMax);
            result.AddRange(SubdivideBlock(blk, numCuts, sizeThreshold));
        }
        return result;
    }
    public static List<RoadBlock> SubdivideBlock(RoadBlock block, int numCuts, float sizeThreshold)
    {
        List<RoadBlock> blocks = new List<RoadBlock>();
        blocks.Add(block);

        for (int i = 0; i < numCuts; i++)
        {
            // 检查是否所有 block 都太小
            bool allSmall = true;
            foreach (var b in blocks)
            {
                if (MaxEdgeLength(b.vertices) >= sizeThreshold)
                {
                    allSmall = false;
                    break;
                }
            }
            if (allSmall) break;

            // 随机选一个可以切的 block
            List<RoadBlock> candidates = blocks.FindAll(b => MaxEdgeLength(b.vertices) >= sizeThreshold);
            if (candidates.Count == 0) break;

            RoadBlock target = candidates[Random.Range(0, candidates.Count)];

            // 执行切割
            if (TrySplitBlock(target, out RoadBlock b1, out RoadBlock b2))
            {
                blocks.Remove(target);
                blocks.Add(b1);
                blocks.Add(b2);
            }
        }

        return blocks;
    }
    static bool TrySplitBlock(RoadBlock block, out RoadBlock b1, out RoadBlock b2)
    {
        b1 = null;
        b2 = null;

        Vector2[] verts = block.vertices;
        int n = verts.Length;

        // 找最长边
        int longestEdgeIdx = 0;
        float maxLen = 0f;

        for (int i = 0; i < n; i++)
        {
            float len = Vector2.Distance(verts[i], verts[(i + 1) % n]);
            if (len > maxLen)
            {
                maxLen = len;
                longestEdgeIdx = i;
            }
        }

        Vector2 a = verts[longestEdgeIdx];
        Vector2 b = verts[(longestEdgeIdx + 1) % n];

        Vector2 mid = (a + b) * 0.5f;

        // 法线方向（切割方向）
        Vector2 dir = (b - a).normalized;
        Vector2 normal = new Vector2(-dir.y, dir.x);

        // 构造一条“无限长”的切线
        Vector2 p1 = mid - normal * 10000f;
        Vector2 p2 = mid + normal * 10000f;

        return SplitPolygon(verts, p1, p2, out b1, out b2);
    }
    static bool SplitPolygon(Vector2[] poly, Vector2 l1, Vector2 l2,
        out RoadBlock b1, out RoadBlock b2)
    {
        List<Vector2> sideA = new List<Vector2>();
        List<Vector2> sideB = new List<Vector2>();

        int n = poly.Length;

        for (int i = 0; i < n; i++)
        {
            Vector2 curr = poly[i];
            Vector2 next = poly[(i + 1) % n];

            float sideCurr = SideOfLine(l1, l2, curr);
            float sideNext = SideOfLine(l1, l2, next);

            if (sideCurr >= 0) sideA.Add(curr);
            else sideB.Add(curr);

            // 如果边跨越切线 → 插入交点
            if (sideCurr * sideNext < 0)
            {
                if (LineIntersect(curr, next, l1, l2, out Vector2 inter))
                {
                    sideA.Add(inter);
                    sideB.Add(inter);
                }
            }
        }

        if (sideA.Count < 3 || sideB.Count < 3)
        {
            b1 = null;
            b2 = null;
            return false;
        }

        b1 = new RoadBlock(sideA, null);
        b2 = new RoadBlock(sideB, null);
        return true;
    }
    static float SideOfLine(Vector2 a, Vector2 b, Vector2 p)
    {
        return (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
    }

    static bool LineIntersect(Vector2 p1, Vector2 p2, Vector2 p3, Vector2 p4, out Vector2 result)
    {
        result = Vector2.zero;

        float A1 = p2.y - p1.y;
        float B1 = p1.x - p2.x;
        float C1 = A1 * p1.x + B1 * p1.y;

        float A2 = p4.y - p3.y;
        float B2 = p3.x - p4.x;
        float C2 = A2 * p3.x + B2 * p3.y;

        float det = A1 * B2 - A2 * B1;

        if (Mathf.Abs(det) < 1e-5f) return false;

        result = new Vector2(
            (B2 * C1 - B1 * C2) / det,
            (A1 * C2 - A2 * C1) / det
        );

        return true;
    }

    static float MaxEdgeLength(Vector2[] verts)
    {
        float maxLen = 0f;
        int n = verts.Length;

        for (int i = 0; i < n; i++)
        {
            float len = Vector2.Distance(verts[i], verts[(i + 1) % n]);
            if (len > maxLen) maxLen = len;
        }

        return maxLen;
    }
    #endregion
}