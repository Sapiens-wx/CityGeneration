using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class RoadBlock
{
    public Vector2[] vertices;
    public List<RoadNode> nodes;

    public RoadBlock(List<Vector2> verts, List<RoadNode> ns)
    {
        vertices = verts.ToArray();
        nodes = ns;
    }
}
public static class BlockBuilder
{
    // =========================
    // 内部数据结构
    // =========================

    class HalfEdge
    {
        public RoadNode from;
        public RoadNode to;

        public HalfEdge twin;
        public HalfEdge next;

        public bool visited = false;
    }

    class NodeInfo
    {
        public RoadNode node;
        public List<RoadNode> sortedNeighbors;
    }

    // =========================
    // 主函数
    // =========================

    public static List<RoadBlock> GetBlocks(RoadGraph graph)
    {
        // 1. 邻居按角度排序
        var nodeInfos = BuildNodeInfos(graph);

        // 2. 构建 half-edge
        var halfEdges = BuildHalfEdges(graph, nodeInfos);

        // 3. 建立 next 指针
        BuildNextPointers(halfEdges, nodeInfos);

        // 4. 遍历 face
        List<RoadBlock> blocks = ExtractFaces(halfEdges);

        RepairBlocks(blocks);
        return blocks;
    }

    // =========================
    // Step 1: 排序邻居
    // =========================

    static Dictionary<RoadNode, NodeInfo> BuildNodeInfos(RoadGraph graph)
    {
        // ----------------------------
        // Step 1: copy initial graph degree info
        // ----------------------------
        var degree = new Dictionary<RoadNode, int>();
        foreach (var kv in graph.nodes)
        {
            degree[kv.Value] = kv.Value.neighbors.Count;
        }

        // ----------------------------
        // Step 2: iteratively remove leaf nodes
        // ----------------------------
        var removed = new HashSet<RoadNode>();
        var queue = new Queue<RoadNode>();

        foreach (var kv in degree)
        {
            if (kv.Value <= 1)
                queue.Enqueue(kv.Key);
        }

        while (queue.Count > 0)
        {
            var node = queue.Dequeue();

            if (removed.Contains(node))
                continue;

            removed.Add(node);

            // decrease neighbor degree
            foreach (var nb in node.neighbors)
            {
                if (removed.Contains(nb))
                    continue;

                degree[nb]--;

                if (degree[nb] == 1)
                {
                    queue.Enqueue(nb);
                }
            }
        }

        // ----------------------------
        // Step 3: build NodeInfo only for remaining nodes
        // ----------------------------
        var dict = new Dictionary<RoadNode, NodeInfo>();

        foreach (var kv in graph.nodes)
        {
            var node = kv.Value;

            if (removed.Contains(node))
                continue;

            var neighbors = new List<RoadNode>();

            foreach (var nb in node.neighbors)
            {
                if (!removed.Contains(nb))
                    neighbors.Add(nb);
            }

            neighbors.Sort((a, b) =>
            {
                float angleA = Angle(node, a);
                float angleB = Angle(node, b);
                return angleA.CompareTo(angleB);
            });

            dict[node] = new NodeInfo
            {
                node = node,
                sortedNeighbors = neighbors
            };
        }

        return dict;
    }

    static float Angle(RoadNode a, RoadNode b)
    {
        Vector2 d = b.worldPos - a.worldPos;
        return Mathf.Atan2(d.y, d.x);
    }

    // =========================
    // Step 2: HalfEdges
    // =========================

    // nodeInfos is used to see if the roadnode should be ignored
    static List<HalfEdge> BuildHalfEdges(RoadGraph graph, Dictionary<RoadNode, NodeInfo> nodeInfos)
    {
        var list = new List<HalfEdge>();
        var map = new Dictionary<(RoadNode, RoadNode), HalfEdge>();

        foreach (var kv in graph.nodes)
        {
            var node = kv.Value;
            if(!nodeInfos.ContainsKey(node)) continue;

            foreach (var nb in node.neighbors)
            {
                var key = (node, nb);
                if(!nodeInfos.ContainsKey(nb)) continue;
                if (map.ContainsKey(key)) continue;

                var e1 = new HalfEdge { from = node, to = nb };
                var e2 = new HalfEdge { from = nb, to = node };

                e1.twin = e2;
                e2.twin = e1;

                map[(node, nb)] = e1;
                map[(nb, node)] = e2;

                list.Add(e1);
                list.Add(e2);
            }
        }

        return list;
    }

    // =========================
    // Step 3: Next 指针
    // =========================

    static void BuildNextPointers(
        List<HalfEdge> edges,
        Dictionary<RoadNode, NodeInfo> nodeInfos)
    {
        // 建索引方便查找
        var lookup = new Dictionary<(RoadNode, RoadNode), HalfEdge>();

        foreach (var e in edges)
        {
            lookup[(e.from, e.to)] = e;
        }

        foreach (var e in edges)
        {
            var node = e.to;
            var info = nodeInfos[node];

            var neighbors = info.sortedNeighbors;

            int idx = neighbors.IndexOf(e.from);
            if (idx == -1) continue;

            // 关键：取“前一个”（CCW）
            int nextIdx = (idx - 1 + neighbors.Count) % neighbors.Count;
            var nextNode = neighbors[nextIdx];

            e.next = lookup[(node, nextNode)];
        }
    }

    // =========================
    // Step 4: 提取 face
    // =========================

    static List<RoadBlock> ExtractFaces(List<HalfEdge> edges)
    {
        var result = new List<RoadBlock>();

        foreach (var start in edges)
        {
            if (start.visited) continue;

            var verts = new List<Vector2>();
            var nodes = new List<RoadNode>();

            var e = start;

            bool valid = true;
            int guard = 0;

            do
            {
                if (e == null)
                {
                    valid = false;
                    break;
                }

                if (e.visited)
                {
                    // 如果回到起点才算闭合，否则是错误路径
                    if (e != start) valid = false;
                    break;
                }

                e.visited = true;

                verts.Add(e.from.worldPos);
                nodes.Add(e.from);

                e = e.next;

                guard++;
                if (guard > 10000)
                {
                    valid = false;
                    break;
                }

            } while (e != start);

            // 丢弃不合法 / 太小的
            if (!valid || verts.Count < 3) continue;

            result.Add(new RoadBlock(verts, nodes));
        }

        return result;
    }

    public static void RepairBlocks(List<RoadBlock> blocks)
    {
        for(int i = blocks.Count - 1; i >= 0; --i) {
            RoadBlock block=blocks[i];
            if (block.vertices == null || block.vertices.Length < 3)
                continue;

            if (IsSelfIntersecting(block.vertices)||PolygonArea(block.vertices)>BuildingGen.Inst.errorAreaThreshold) {
                blocks[i]=blocks[^1];
                blocks.RemoveAt(blocks.Count-1);
            }
            MakeBlockCCW(blocks[i]);
        }
    }
    static bool MakeBlockCCW(RoadBlock blk)
    {
        var v = blk.vertices;
        if (v == null || v.Length < 3)
            return false;

        // Step 1: 计算 signed area（鞋带公式）
        float area = 0f;
        int n = v.Length;

        for (int i = 0; i < n; i++)
        {
            Vector2 p1 = v[i];
            Vector2 p2 = v[(i + 1) % n];
            area += (p1.x * p2.y - p2.x * p1.y);
        }

        // Step 2: area < 0 => CW，需要反转
        if (area < 0f)
        {
            Array.Reverse(v);
            blk.vertices = v;
            return true;
        }
        return false;
    }
    static float PolygonArea(Vector2[] pts)
    {
        float area = 0f;
        int n = pts.Length;

        for (int i = 0; i < n; i++)
        {
            Vector2 p1 = pts[i];
            Vector2 p2 = pts[(i + 1) % n];

            area += p1.x * p2.y - p2.x * p1.y;
        }

        return Mathf.Abs(area) * 0.5f;
    }
    static bool IsSelfIntersecting(Vector2[] poly)
    {
        int n = poly.Length;

        for (int i = 0; i < n; i++)
        {
            Vector2 a1 = poly[i];
            Vector2 a2 = poly[(i + 1) % n];

            for (int j = i + 1; j < n; j++)
            {
                // 跳过相邻边
                if (Mathf.Abs(i - j) <= 1) continue;
                if (i == 0 && j == n - 1) continue;

                Vector2 b1 = poly[j];
                Vector2 b2 = poly[(j + 1) % n];

                if (SegmentsIntersect(a1, a2, b1, b2))
                    return true;
            }
        }

        return false;
    }
    static bool SegmentsIntersect(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2)
    {
        float o1 = Cross(p2 - p1, q1 - p1);
        float o2 = Cross(p2 - p1, q2 - p1);
        float o3 = Cross(q2 - q1, p1 - q1);
        float o4 = Cross(q2 - q1, p2 - q1);

        return (o1 * o2 < 0) && (o3 * o4 < 0);
    }

    static float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }
}