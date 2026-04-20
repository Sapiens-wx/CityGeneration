using UnityEngine;

public class TSRect : TensorSource
{
    [SerializeField] float roadWalkPointDistributeRatio=.6f;
    [SerializeField] Vector2 size = new Vector2(5f, 5f);

    public override Vector2 Sample(Vector2 worldPos, out float weight)
    {
        weight = ComputeWeight(worldPos);
        return GetDirection();
    }
    public override float SampleHeight(Vector2 worldPos, out float weight)
    {
        weight = ComputeWeight(worldPos);
        return Random.Range(buildingHeightMin, buildingHeightMax);
    }

    public override Vector2[] GetRoadWalkPoints(int count) {
        if (count <= 0) return new Vector2[0];

        Vector2 center = new Vector2(transform.position.x, transform.position.z);
        Vector2 half = size * 0.49f;

        float angleRad = transform.eulerAngles.y * Mathf.Deg2Rad;

        Vector2 localStart = new Vector2(-half.x, -half.y);
        Vector2 localCorner = new Vector2(half.x, -half.y);
        Vector2 localEnd = new Vector2(half.x, half.y);

        Vector2 start = ToWorld(localStart, center, angleRad);
        Vector2 corner = ToWorld(localCorner, center, angleRad);
        Vector2 end = ToWorld(localEnd, center, angleRad);

        float lenA = Vector2.Distance(start, corner);
        float lenB = Vector2.Distance(corner, end);

        float weightedA = lenA;
        float weightedB = lenB * roadWalkPointDistributeRatio;
        float totalWeighted = weightedA + weightedB;

        if (count == 1) return new Vector2[] { start };

        Vector2[] result = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / (count - 1);
            float dist = t * totalWeighted;

            result[i] = dist <= weightedA
                ? Vector2.Lerp(start, corner, dist / weightedA)
                : Vector2.Lerp(corner, end, (dist - weightedA) / weightedB);
        }
        return result;
    }

    private Vector2 ToWorld(Vector2 local, Vector2 center, float angleRad)
    {
        float cos = Mathf.Cos(angleRad);
        float sin = Mathf.Sin(angleRad);
        return new Vector2(
            local.x * cos - local.y * sin,
            local.x * sin + local.y * cos
        ) + center;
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
        return dist>maxDist?0f:1f;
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

    protected override void OnDrawGizmos_m()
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