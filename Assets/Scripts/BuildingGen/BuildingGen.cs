using UnityEngine;
using System.Collections.Generic;

public class BuildingGen : Singleton<BuildingGen>
{
    public int idx;
    List<RoadBlock> blocks;
    [ContextMenu("generate blocks")]
    public void GenerateBlocks() {
        RoadGraph graph = RoadGen.Inst.GenerateRoadsMain();
        blocks=BlockBuilder.GetBlocks(graph);
    }
    void OnDrawGizmosSelected() {
        if(blocks==null) return;
        Gizmos.color=Color.red;
        DrawBlock(blocks[idx%blocks.Count]);
        /*
        for(int i = 0; i < blocks.Count; i += 3) {
            DrawBlock(blocks[i]);
        }
        */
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