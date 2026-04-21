using UnityEngine;

public class Building : MonoBehaviour
{
    public Color color;
    public MeshFilter meshFilter;
    public MeshRenderer meshRenderer;

    void Start() {
        SetColor(color);
    }
    public void InitVariables() {
        meshFilter=GetComponent<MeshFilter>();
        meshRenderer=GetComponent<MeshRenderer>();
    }
    public void SetColor(Color col) {
        color=col;
        MaterialPropertyBlock block=new MaterialPropertyBlock();
        block.SetColor("_Color", color);
        meshRenderer.SetPropertyBlock(block);
    }
}