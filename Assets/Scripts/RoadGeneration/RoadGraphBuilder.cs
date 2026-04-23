using System;
using System.Collections.Generic;
using UnityEngine;

public static class RoadGraphBuilder
{
    // =========================
    // 主函数
    // =========================

    public static RoadGraph CreateRoadGraph(Bounds bounds, List<Vector2[]> roads, float gridSize)
    {
        RoadGraph graph = new RoadGraph();

        foreach (var road in roads)
        {
            ProcessRoad(graph, bounds, road, gridSize);
        }

        return graph;
    }

    public static void DrawGizmos(RoadGraph graph, float y = 0f)
    {
        if (graph == null || graph.nodes == null) return;

        // 用来避免重复画边
        var drawnEdges = new HashSet<(RoadNode, RoadNode)>();

        foreach (var kv in graph.nodes)
        {
            RoadNode node = kv.Value;
            Vector3 a = ToVec3(node.worldPos, y);

            foreach (var neighbor in node.neighbors)
            {
                // 保证一条边只画一次
                var edge = MakeOrderedEdge(node, neighbor);
                if (drawnEdges.Contains(edge)) continue;

                drawnEdges.Add(edge);

                Vector3 b = ToVec3(neighbor.worldPos, y);
                Gizmos.DrawLine(a, b);
            }
        }
    }

    public static void ResolveFragmentation(RoadGraph graph, float distThreshold)
    {
        if (graph == null || graph.nodes == null) return;

        float distSqr = distThreshold * distThreshold;

        // Step 1：收集 endpoints
        List<RoadNode> endpoints = new List<RoadNode>();

        foreach (var kv in graph.nodes)
        {
            RoadNode node = kv.Value;
            if (node.neighbors.Count == 1)
            {
                endpoints.Add(node);
            }
        }

        int n = endpoints.Count;

        // Step 2：为每个 endpoint 找“最佳连接目标”
        Dictionary<RoadNode, RoadNode> bestMatch = new Dictionary<RoadNode, RoadNode>();

        for (int i = 0; i < n; i++)
        {
            RoadNode a = endpoints[i];

            RoadNode best = null;
            float bestDist = float.MaxValue;

            // 当前已有方向（唯一邻居）
            RoadNode aNeighbor = GetOnlyNeighbor(a);
            Vector2 aDir = a.worldPos - aNeighbor.worldPos;

            for (int j = 0; j < n; j++)
            {
                if (i == j) continue;

                RoadNode b = endpoints[j];
                RoadNode bNeighbor=GetOnlyNeighbor(b);
                Vector2 bDir=b.worldPos-bNeighbor.worldPos;

                // 已连接跳过
                if (a.neighbors.Contains(b)) continue;

                Vector2 diff = b.worldPos - a.worldPos;
                float d = diff.sqrMagnitude;

                if (d > distSqr) continue;

                // 方向约束（关键优化）
                Vector2 newDir = diff;
                float dot = Vector2.Dot(aDir, newDir);
                if (dot <= 0f) continue;
                dot=Vector2.Dot(aDir, bDir);
                if(dot>0f) continue;

                if (d < bestDist)
                {
                    bestDist = d;
                    best = b;
                }
            }

            if (best != null)
            {
                bestMatch[a] = best;
            }
        }

        // Step 3：执行连接（避免重复）
        HashSet<(RoadNode, RoadNode)> connected = new HashSet<(RoadNode, RoadNode)>();

        foreach (var kv in bestMatch)
        {
            RoadNode a = kv.Key;
            RoadNode b = kv.Value;

            var edge = MakeOrderedEdge(a, b);
            if (connected.Contains(edge)) continue;

            connected.Add(edge);
            Connect(a, b);
        }
    }

    // =========================
    // 子流程
    // =========================

    static void ProcessRoad(RoadGraph graph, Bounds bounds, Vector2[] road, float gridSize)
    {
        RoadNode prevRoadNode = null;

        for (int i = 0; i < road.Length; i++)
        {
            Vector2 p = road[i];

            RoadGridKey key = WorldToGrid(bounds, p, gridSize);
            RoadNode node = GetOrCreateRoadNode(graph, key, p);

            node.AddSample(p);

            if (prevRoadNode != null && prevRoadNode != node)
            {
                Connect(prevRoadNode, node);
            }

            prevRoadNode = node;
        }
    }

    static RoadGridKey WorldToGrid(Bounds bounds, Vector2 p, float gridSize)
    {
        float minX = bounds.min.x;
        float minZ = bounds.min.z;

        int gx = Mathf.FloorToInt((p.x - minX) / gridSize);
        int gy = Mathf.FloorToInt((p.y - minZ) / gridSize);

        return new RoadGridKey(gx, gy);
    }

    static RoadNode GetOrCreateRoadNode(RoadGraph graph, RoadGridKey key, Vector2 pos)
    {
        if (!graph.nodes.TryGetValue(key, out RoadNode node))
        {
            node = new RoadNode(key, pos);
            graph.nodes[key] = node;
        }

        return node;
    }

    static void Connect(RoadNode a, RoadNode b)
    {
        a.neighbors.Add(b);
        b.neighbors.Add(a);
    }
    static Vector3 ToVec3(Vector2 v, float y)
    {
        return new Vector3(v.x, y, v.y);
    }

    // 保证 (a,b) 和 (b,a) 被认为是同一条边
    static (RoadNode, RoadNode) MakeOrderedEdge(RoadNode a, RoadNode b)
    {
        // 用 hashcode 做一个简单排序（足够用了）
        return a.GetHashCode() < b.GetHashCode() ? (a, b) : (b, a);
    }
    static RoadNode GetOnlyNeighbor(RoadNode node)
    {
        foreach (var n in node.neighbors)
            return n;
        return null;
    }
}

public class RoadNode
{
    public Vector2 worldPos;
    public RoadGridKey key;
    public HashSet<RoadNode> neighbors = new HashSet<RoadNode>();

    private int count = 0;

    public RoadNode(RoadGridKey key, Vector2 initialPos)
    {
        this.key = key;
        this.worldPos = initialPos;
        this.count = 1;
    }

    public void AddSample(Vector2 p)
    {
        count++;
        // 增量平均
        worldPos += (p - worldPos) / count;
    }
}

public class RoadGraph
{
    public Dictionary<RoadGridKey, RoadNode> nodes = new Dictionary<RoadGridKey, RoadNode>();
    public RoadNode GetRoadNode(Vector2 worldPos)
    {
        RoadNode best = null;
        float bestDist = float.MaxValue;

        foreach (var n in nodes.Values)
        {
            float d = (n.worldPos - worldPos).sqrMagnitude;
            if (d < bestDist)
            {
                bestDist = d;
                best = n;
            }
        }
        return best;
    }

    public List<RoadNode> FindPath(RoadNode start, RoadNode goal)
    {
        var open = new PriorityQueue<RoadNode>();
        var cameFrom = new Dictionary<RoadNode, RoadNode>();
        var gScore = new Dictionary<RoadNode, float>();

        float Heuristic(RoadNode a) => (a.worldPos - goal.worldPos).sqrMagnitude;
        float Cost(RoadNode a, RoadNode b) => (a.worldPos - b.worldPos).sqrMagnitude;

        gScore[start] = 0;
        open.Enqueue(start, Heuristic(start));

        var closed = new HashSet<RoadNode>();

        while (open.Count > 0)
        {
            var current = open.Dequeue();
            if (current == goal) break;
            if (!closed.Add(current)) continue;

            foreach (var nb in current.neighbors)
            {
                float tentativeG = gScore[current] + Cost(current, nb);

                if (!gScore.TryGetValue(nb, out float oldG) || tentativeG < oldG)
                {
                    gScore[nb] = tentativeG;
                    cameFrom[nb] = current;
                    open.Enqueue(nb, tentativeG + Heuristic(nb));
                }
            }
        }

        if (!cameFrom.ContainsKey(goal) && start != goal) return new List<RoadNode>();

        var path = new List<RoadNode>();
        var cur = goal;

        path.Add(cur);
        while (cameFrom.TryGetValue(cur, out var prev))
        {
            cur = prev;
            path.Add(cur);
        }

        path.Reverse();
        return path;
    }
}

public struct RoadGridKey : IEquatable<RoadGridKey>
{
    public int x;
    public int y;

    public RoadGridKey(int x, int y)
    {
        this.x = x;
        this.y = y;
    }

    public bool Equals(RoadGridKey other)
    {
        return x == other.x && y == other.y;
    }

    public override bool Equals(object obj)
    {
        return obj is RoadGridKey other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(x, y);
    }
}
