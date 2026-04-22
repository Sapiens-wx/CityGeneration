using System.Collections.Generic;
using UnityEngine;

public static class RoadMeshGen
{
    public static void BuildLineRenderers(RoadGraph graph, float roadWidth, Transform roadsRoot, Material mat)
    {
        var visitedEdges = new HashSet<(RoadNode, RoadNode)>();

        foreach (var kv in graph.nodes)
        {
            var start = kv.Value;
            if (start.neighbors.Count == 2) continue;

            foreach (var next in start.neighbors)
            {
                if (IsVisited(visitedEdges, start, next)) continue;

                var path = new List<Vector3>();
                var p0 = GetYPos(start.worldPos);
                path.Add(p0);

                RoadNode prev = start;
                RoadNode curr = next;

                while (true)
                {
                    MarkVisited(visitedEdges, prev, curr);
                    var p1 = GetYPos(curr.worldPos);
                    AddSegment(path, p0, p1);
                    p0 = p1;

                    if (curr.neighbors.Count != 2) break;

                    RoadNode nextNode = null;
                    foreach (var nb in curr.neighbors)
                        if (nb != prev) { nextNode = nb; break; }

                    if (nextNode == null || IsVisited(visitedEdges, curr, nextNode)) break;

                    prev = curr;
                    curr = nextNode;
                }

                CreateLine(path, roadWidth, mat, roadsRoot);
            }
        }

        foreach (var kv in graph.nodes)
        {
            var start = kv.Value;

            foreach (var next in start.neighbors)
            {
                if (IsVisited(visitedEdges, start, next)) continue;

                var path = new List<Vector3>();
                var p0 = GetYPos(start.worldPos);
                path.Add(p0);

                RoadNode prev = start;
                RoadNode curr = next;

                while (true)
                {
                    MarkVisited(visitedEdges, prev, curr);
                    var p1 = GetYPos(curr.worldPos);
                    AddSegment(path, p0, p1);
                    p0 = p1;

                    RoadNode nextNode = null;
                    foreach (var nb in curr.neighbors)
                        if (nb != prev) { nextNode = nb; break; }

                    if (nextNode == null || nextNode == start) break;

                    prev = curr;
                    curr = nextNode;
                }

                CreateLine(path, roadWidth, mat, roadsRoot, true);
            }
        }
    }

    static void AddSegment(List<Vector3> path, Vector3 a, Vector3 b)
    {
        float dist=Vector3.Distance(a,b);
        int steps = Mathf.Max(1, Mathf.CeilToInt(dist / CityGen.Inst.roadVertexDist));
        float inv = 1f / steps;
        for (int i = 1; i <= steps; i++)
        {
            Vector3 lerped=Vector3.LerpUnclamped(a, b, i * inv);
            float yPos=Terrain.Inst.SampleHeight(lerped);
            lerped.y=yPos+CityGen.Inst.roadHeightOffset;
            if(Mathf.Abs(lerped.y - path[^1].y)>=CityGen.Inst.roadHeightMaxDiff || i==steps)
                path.Add(lerped);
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
    static Vector3 GetYPos(Vector2 v2)
    {
        return new Vector3(v2.x, Terrain.Inst.SampleHeight(v2)+CityGen.Inst.roadHeightOffset, v2.y);
    }
}