using UnityEngine;

public class TSSphere : TensorSource
{
    [SerializeField] float radius = 5f;

    public override Vector2 Sample(Vector2 worldPos, out float weight)
    {
        Vector2 center=GlobalUtils.ToXZ(transform.position);
        Vector2 dir=worldPos-center;
        float dist=dir.magnitude;
        dir/=dist;
        weight=Falloff(dist, radius);
        return dir;
    }

    float Falloff(float dist, float maxDist)
    {
        if (maxDist <= 0f) return 0f;
        float t = Mathf.Clamp01(dist / maxDist);
        return 1f - t;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        DrawCircleXZ(transform.position, radius);
    }

    void DrawCircleXZ(Vector3 center, float r)
    {
        const int seg = 32;
        float step = Mathf.PI * 2f / seg;

        Vector3 prev = center + new Vector3(Mathf.Cos(0f) * r, 0f, Mathf.Sin(0f) * r);

        for (int i = 1; i <= seg; i++)
        {
            float a = step * i;
            Vector3 curr = center + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            Gizmos.DrawLine(prev, curr);
            prev = curr;
        }
    }
}