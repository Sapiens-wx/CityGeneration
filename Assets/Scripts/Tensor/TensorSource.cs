using UnityEngine;

public abstract class TensorSource : MonoBehaviour
{
    [SerializeField] protected float weight;
    public int roadWalkPointCount;
    [SerializeField] protected float buildingHeightMin, buildingHeightMax;
    public abstract Vector2 Sample(Vector2 worldPos, out float weight);
    public abstract float SampleHeight(Vector2 worldPos, out float weight);
    public abstract Vector2[] GetRoadWalkPoints(int count);
    protected abstract void OnDrawGizmos_m();
    void OnDrawGizmosSelected()
    {
        if(TensorFieldVisualizer.Inst.alwaysDraw==false)
            OnDrawGizmos_m();
    }
    void OnDrawGizmos() {
        if(TensorFieldVisualizer.Inst.alwaysDraw)
            OnDrawGizmos_m();
    }
}