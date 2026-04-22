using System.Collections.Generic;
using UnityEngine;

public class CityGen : Singleton<CityGen>
{
    // default value
    public float buildingHeightMin, buildingHeightMax;
    public float roadMargin;
    public float roadVertexDist;
    public float roadHeightMaxDiff, roadHeightOffset;
    public Material buildingMat, roadMat;
    public Color[] buildingColors;
    // prefabs
    [Header("Prefabs")]
    public Intersection intersectionPrefab;
    [ContextMenu("GenerateCity")]
    public void GenerateCity()
    {
        GameObject oldP=GameObject.Find("buildings");
        if (oldP)
            DestroyImmediate(oldP);
        // ===Road===
        RoadGraph graph = RoadGen.Inst.GenerateRoadsMain();
        // ===Building===
        // real blocks
        List<RoadBlock> blocks=BlockBuilder.GetBlocks(graph);
        // subdivided blocks (each block represents a building)
        blocks = BlockUtils.SubdivideBlocks(blocks, BuildingGen.Inst.blockMinSize);
        BlockUtils.Shrink(blocks, RoadGen.Inst.roadWidth*roadMargin);
        BlockBuilder.RepairBlocks(blocks);
        BuildingGen.Inst.SetBlocks(blocks);

        Transform buildingParent=new GameObject("buildings").transform;
        // road
        RoadMeshGen.BuildLineRenderers(graph, RoadGen.Inst.roadWidth, buildingParent, roadMat);

        // ===Buildings===
        Mesh[] buildingMeshes = MeshGen.GenerateBuildingMeshes(blocks, GetHeight);
        GameObject buildingPrefab=new GameObject();
        buildingPrefab.AddComponent<MeshFilter>();
        buildingPrefab.AddComponent<MeshRenderer>();
        buildingPrefab.AddComponent<Building>();
        double startTime = UnityEditor.EditorApplication.timeSinceStartup;
        for(int i=buildingMeshes.Length-1;i>=0;--i){
            float buildingYPos=Terrain.Inst.SampleHeight(buildingMeshes[i].bounds.center);
            Building building=Instantiate(buildingPrefab).GetComponent<Building>();
            building.InitVariables();
            building.transform.SetParent(buildingParent);
            building.meshFilter.sharedMesh=buildingMeshes[i];
            building.meshRenderer.sharedMaterial=buildingMat;
            building.transform.position=new Vector3(0,buildingYPos,0);
            building.SetColor(RandColor());
            building.gameObject.name=i.ToString();
            if (UnityEditor.EditorApplication.timeSinceStartup - startTime > 3)
            {
                Debug.Log($"stop at {buildingPrefab.transform.childCount}");
                break;
            }
        }
        DestroyImmediate(buildingPrefab);

        // =====Traffic Lights=====
        GenerateIntersections(graph, buildingParent);

        // =====Terrain=====
        Terrain.Inst.GeneratePlane();
    }
    float GetHeight(RoadBlock blk)
    {
        float height=TensorField.Inst.SampleHeight(blk.vertices[0]);
        if(height==0)
            height=Random.Range(buildingHeightMin, buildingHeightMax);
        return height;
    }
    Color RandColor()
    {
        return buildingColors[Random.Range(0, buildingColors.Length)];
    }
    #region Generate Intersection
    List<RoadNode> GetValidIntersections(RoadGraph graph) {
        List<RoadNode> result=new List<RoadNode>();
        foreach(var kv in graph.nodes)
        {
            RoadNode node=kv.Value;
            if(node.neighbors.Count==3||node.neighbors.Count==4)
                result.Add(node);
        }
        return result;
    }
    Intersection[] GenerateIntersections(RoadGraph graph, Transform parent) {
        List<RoadNode> validNodes=GetValidIntersections(graph);
        Intersection[] result=new Intersection[validNodes.Count];
        int count=0;
        foreach(RoadNode node in validNodes) {
            result[count]=GenerateIntersection(node, parent);
            ++count;
        }
        return result;
    }
    Intersection GenerateIntersection(RoadNode node, Transform parent) {
        Vector2 center=node.worldPos;
        List<Vector2> dirs=new List<Vector2>(4);
        foreach(RoadNode n in node.neighbors) {
            Vector2 dir=(n.worldPos-center).normalized;
            dirs.Add(dir);
        }
        Intersection intersection=Instantiate(intersectionPrefab.gameObject, parent).GetComponent<Intersection>();
        intersection.Setup(dirs);
        intersection.UpdatePosition(GlobalUtils.FromXZ(node.worldPos));
        return null;
    }
    #endregion
}