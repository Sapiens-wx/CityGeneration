using UnityEngine;

public class TensorFieldVisualizer : Singleton<TensorFieldVisualizer>
{
    public float spacing = 1f;
    public Bounds bounds = new Bounds(Vector3.zero, Vector3.one * 10f);
    public bool alwaysDraw;

    void OnDrawGizmosSelected()
    {
        if(alwaysDraw) return;
        if (TensorField.Inst == null || spacing <= 0f) return;

        Gizmos.color = Color.cyan;
        DrawField();
    }
    void OnDrawGizmos() {
        if (alwaysDraw) {
            if (TensorField.Inst == null || spacing <= 0f) return;

            Gizmos.color = Color.cyan;
            DrawField();
        }
    }

    void DrawField()
    {
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;

        for (float x = min.x; x <= max.x; x += spacing)
        {
            for (float y = min.y; y <= max.y; y += spacing)
            {
                for (float z = min.z; z <= max.z; z += spacing)
                {
                    Vector3 pos = new Vector3(x, y, z);
                    DrawSample(pos);
                }
            }
        }
    }

    void DrawSample(Vector3 worldPos)
    {
        Vector3 dir = SampleDirection(worldPos);
        DrawArrow(worldPos, dir);
    }

    Vector3 SampleDirection(Vector3 worldPos)
    {
        Vector2 worldPosV2=new Vector2(worldPos.x, worldPos.z);
        Vector3 ret=TensorField.Inst.Sample(worldPosV2);
        ret=new Vector3(ret.x, 0, ret.y);
        return ret;
    }

    void DrawArrow(Vector3 origin, Vector3 direction)
    {
        float length = spacing * 0.5f;
        Vector3 end = origin + direction * length;

        Gizmos.DrawLine(origin, end);
        DrawArrowHead(end, direction);
    }

    void DrawArrowHead(Vector3 tip, Vector3 direction)
    {
        float headSize = spacing * 0.2f;

        Vector3 right = Quaternion.LookRotation(direction) * Quaternion.Euler(0, 150, 0) * Vector3.forward;
        Vector3 left = Quaternion.LookRotation(direction) * Quaternion.Euler(0, -150, 0) * Vector3.forward;

        Gizmos.DrawLine(tip, tip + right * headSize);
        Gizmos.DrawLine(tip, tip + left * headSize);
    }
}