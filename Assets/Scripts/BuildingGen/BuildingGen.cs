using UnityEngine;
using System.Collections.Generic;

public class BuildingGen : Singleton<BuildingGen>
{
    public float blockMinSize;
    public float errorAreaThreshold;
    List<RoadBlock> blocks;
    public void SetBlocks(List<RoadBlock> roadBlocks)
    {
        blocks=roadBlocks;
    }
    [ContextMenu("generate blocks")]
    public void GenerateBlocks() {
        RoadGraph graph = RoadGen.Inst.GenerateRoadsMain();
        // real blocks
        blocks=BlockBuilder.GetBlocks(graph);
        // subdivided blocks (each block represents a building)
        blocks = BlockUtils.SubdivideBlocks(blocks, blockMinSize);
        BlockUtils.Shrink(blocks, RoadGen.Inst.roadWidth);
    }
    void OnDrawGizmosSelected() {
        if(blocks==null) return;
        Gizmos.color=Color.red;
        for(int i = 0; i < blocks.Count; i++) {
            DrawBlock(blocks[i]);
        }
    }
    void DrawBlock(RoadBlock block) {
        for(int i = 1; i < block.vertices.Length; ++i) {
            Vector2 a=block.vertices[i-1];
            Vector2 b=block.vertices[i];
            Gizmos.DrawLine(new Vector3(a.x, 0, a.y), new Vector3(b.x, 0, b.y));
        }
        if (block.vertices.Length > 2) {
            Vector2 a=block.vertices[^1];
            Vector2 b=block.vertices[0];
            Gizmos.DrawLine(new Vector3(a.x, 0, a.y), new Vector3(b.x, 0, b.y));
        }
    }
}