using System.Collections.Generic;
using UnityEngine;

public static class RoadMeshGen
{
    public static void BuildLineRenderers(RoadGraph graph, float roadWidth, Transform roadsRoot, Material mat)
    {
        // 已访问的边（无向边，用 tuple 存）
        var visitedEdges = new HashSet<(RoadNode, RoadNode)>();

        foreach (var kv in graph.nodes)
        {
            var start = kv.Value;

            // 只从“端点 or 分叉点”开始（degree != 2）
            if (start.neighbors.Count == 2)
                continue;

            foreach (var next in start.neighbors)
            {
                if (IsVisited(visitedEdges, start, next))
                    continue;

                var path = new List<Vector3>();
                path.Add(RandY(start.worldPos));

                RoadNode prev = start;
                RoadNode curr = next;

                // 走一条 chain
                while (true)
                {
                    MarkVisited(visitedEdges, prev, curr);
                    path.Add(RandY(curr.worldPos));

                    if (curr.neighbors.Count != 2)
                        break;

                    // 找到“不是 prev 的那个邻居”
                    RoadNode nextNode = null;
                    foreach (var nb in curr.neighbors)
                    {
                        if (nb != prev)
                        {
                            nextNode = nb;
                            break;
                        }
                    }

                    if (nextNode == null || IsVisited(visitedEdges, curr, nextNode))
                        break;

                    prev = curr;
                    curr = nextNode;
                }

                CreateLine(path, roadWidth, mat, roadsRoot);
            }
        }

        // 处理纯环（所有点 degree == 2 的情况）
        foreach (var kv in graph.nodes)
        {
            var start = kv.Value;

            foreach (var next in start.neighbors)
            {
                if (IsVisited(visitedEdges, start, next))
                    continue;

                var path = new List<Vector3>();
                path.Add(RandY(start.worldPos));

                RoadNode prev = start;
                RoadNode curr = next;

                while (true)
                {
                    MarkVisited(visitedEdges, prev, curr);
                    path.Add(RandY(curr.worldPos));

                    // 找下一个
                    RoadNode nextNode = null;
                    foreach (var nb in curr.neighbors)
                    {
                        if (nb != prev)
                        {
                            nextNode = nb;
                            break;
                        }
                    }

                    if (nextNode == null || nextNode == start)
                        break;

                    prev = curr;
                    curr = nextNode;
                }

                CreateLine(path, roadWidth, mat, roadsRoot, loop: true);
            }
        }
    }

    static bool IsVisited(HashSet<(RoadNode, RoadNode)> set, RoadNode a, RoadNode b)
    {
        return set.Contains((a, b)) || set.Contains((b, a));
    }

    static void MarkVisited(HashSet<(RoadNode, RoadNode)> set, RoadNode a, RoadNode b)
    {
        set.Add((a, b));
    }

    static void CreateLine(List<Vector3> path, float width, Material mat, Transform parent, bool loop = false)
    {
        if (path.Count < 2)
            return;

        var go = new GameObject("RoadSegment");
        go.transform.SetParent(parent);
        go.transform.eulerAngles=new Vector3(90,0,0);

        var lr = go.AddComponent<LineRenderer>();
        lr.positionCount = path.Count;
        lr.SetPositions(path.ToArray());
        lr.sharedMaterial=mat;
        lr.textureMode=LineTextureMode.Tile;
        lr.alignment=LineAlignment.TransformZ;

        lr.startWidth = width;
        lr.endWidth = width;
        lr.useWorldSpace = true;
        lr.loop = loop;

        // 可选：更好看一点
        lr.numCornerVertices = 2;
    }
    static Vector3 RandY(Vector2 v2)
    {
        return new Vector3(v2.x, Random.Range(0, 0.01f), v2.y);
    }
}