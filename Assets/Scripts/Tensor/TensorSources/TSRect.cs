using UnityEngine;

public class TSRect : TensorSource
{
    [SerializeField] Vector2 size = new Vector2(5f, 5f);

    public override Vector2 Sample(Vector2 worldPos, out float weight)
    {
        weight = ComputeWeight(worldPos);
        return GetDirection();
    }

    Vector2 GetDirection()
    {
        return Rotate(Vector2.up, transform.eulerAngles.y);
    }

    float ComputeWeight(Vector2 worldPos)
    {
        Vector2 local = WorldToLocalXZ(worldPos);
        Vector2 half = size * 0.5f;

        float dx = Mathf.Abs(local.x);
        float dy = Mathf.Abs(local.y);

        float fx = Falloff(dx, half.x);
        float fy = Falloff(dy, half.y);

        return Mathf.Min(fx, fy) * weight;
    }

    Vector2 WorldToLocalXZ(Vector2 worldPos)
    {
        Vector2 center = GlobalUtils.ToXZ(transform.position);
        Vector2 dir = worldPos - center;

        float rad = -transform.eulerAngles.y * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        return new Vector2(
            dir.x * cos - dir.y * sin,
            dir.x * sin + dir.y * cos
        );
    }

    float Falloff(float dist, float maxDist)
    {
        if (maxDist <= 0f) return 0f;
        float t = Mathf.Clamp01(dist / maxDist);
        return 1f - t;
    }

    Vector2 Rotate(Vector2 v, float angleDeg)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        return new Vector2(
            v.x * cos - v.y * sin,
            v.x * sin + v.y * cos
        );
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        DrawOBB(transform.position, size, transform.eulerAngles.y);
    }

    void DrawOBB(Vector3 center, Vector2 size, float angleDeg)
    {
        Vector2 half = size * 0.5f;

        Vector3[] corners = new Vector3[]
        {
            new Vector3(-half.x, 0, -half.y),
            new Vector3(-half.x, 0,  half.y),
            new Vector3( half.x, 0,  half.y),
            new Vector3( half.x, 0, -half.y),
        };

        float rad = angleDeg * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);

        Vector3 Rotate(Vector3 p)
        {
            return new Vector3(
                p.x * cos - p.z * sin,
                0f,
                p.x * sin + p.z * cos
            );
        }

        for (int i = 0; i < 4; i++)
            corners[i] = center + Rotate(corners[i]);

        Gizmos.DrawLine(corners[0], corners[1]);
        Gizmos.DrawLine(corners[1], corners[2]);
        Gizmos.DrawLine(corners[2], corners[3]);
        Gizmos.DrawLine(corners[3], corners[0]);
    }
}