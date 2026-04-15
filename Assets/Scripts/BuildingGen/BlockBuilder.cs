using System;
using System.Collections.Generic;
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
        var halfEdges = BuildHalfEdges(graph);

        // 3. 建立 next 指针
        BuildNextPointers(halfEdges, nodeInfos);

        // 4. 遍历 face
        return ExtractFaces(halfEdges);
    }

    // =========================
    // Step 1: 排序邻居
    // =========================

    static Dictionary<RoadNode, NodeInfo> BuildNodeInfos(RoadGraph graph)
    {
        var dict = new Dictionary<RoadNode, NodeInfo>();

        foreach (var kv in graph.nodes)
        {
            var node = kv.Value;

            var neighbors = new List<RoadNode>(node.neighbors);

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

    static List<HalfEdge> BuildHalfEdges(RoadGraph graph)
    {
        var list = new List<HalfEdge>();
        var map = new Dictionary<(RoadNode, RoadNode), HalfEdge>();

        foreach (var kv in graph.nodes)
        {
            var node = kv.Value;

            foreach (var nb in node.neighbors)
            {
                var key = (node, nb);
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
}