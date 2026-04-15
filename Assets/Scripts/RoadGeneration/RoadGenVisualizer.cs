using UnityEngine;
using System.Collections.Generic;

public class RoadGenVisualizer : Singleton<RoadGenVisualizer>
{
    public bool drawRaw, drawGraph;

    private List<Vector2[]> roads;
    List<Vector3[]> roadsV3;
    RoadGraph graph;
    
    [ContextMenu("generate roads")]
    private void GenerateRoads()
    {
        //roads = RoadGen.Inst.RoadLevel1Raw();
        roads = RoadGen.Inst.RoadLevel2Raw();
        RoadGen.Inst.SimplifyRoad(roads, RoadGen.Inst.roadMinDist, RoadGen.Inst.roadMinAngle);
        IntersectionSolver.EnsureIntersect(roads);
        graph=RoadGraphBuilder.CreateRoadGraph(RoadGen.Inst.bounds, roads, RoadGen.Inst.graphGridSize);
        RoadGraphBuilder.ResolveFragmentation(graph, RoadGen.Inst.roadConnectMinDist);
        // convert vector2 to vector3
        roadsV3=new List<Vector3[]>(roads.Count);
        foreach(Vector2[] arr in roads) {
            Vector3[] arrV3=new Vector3[arr.Length];
            for(int i=arr.Length-1;i>=0;--i)
                arrV3[i]=GlobalUtils.FromXZ(arr[i]);
            roadsV3.Add(arrV3);
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        if (roadsV3 == null || roadsV3.Count == 0) return;
        if (drawRaw) {
            Gizmos.color = Color.white;
            foreach (var road in roadsV3)
                DrawRoad(road);
        }
        if (drawGraph) {
            Gizmos.color=Color.yellow;
            RoadGraphBuilder.DrawGizmos(graph);
        }
    }
    
    private void DrawRoad(Vector3[] points)
    {
        if (points == null || points.Length < 2) return;
        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector3 start = points[i];
            Vector3 end = points[i + 1];
            Gizmos.DrawLine(start, end);
        }
    }

}