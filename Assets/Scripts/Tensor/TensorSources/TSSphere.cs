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
        weight=Falloff(dist, radius)*this.weight;
        return dir;
    }

    public override float SampleHeight(Vector2 worldPos, out float weight)
    {
        Vector2 center=GlobalUtils.ToXZ(transform.position);
        Vector2 dir=worldPos-center;
        float dist=dir.magnitude;
        weight=Falloff(dist, radius)*this.weight;
        return Random.Range(buildingHeightMin, buildingHeightMax);
    }

    public override Vector2[] GetRoadWalkPoints(int count)
    {
        if (count <= 0) return new Vector2[0];

        Vector2 center = new Vector2(transform.position.x, transform.position.z);
        float angleOffset = transform.eulerAngles.z * Mathf.Deg2Rad;

        // only one point → place on circumference
        if (count == 1)
            return new Vector2[] { PointOnCircle(center, radius, angleOffset) };

        Vector2[] result = new Vector2[count];

        int circleCount = count - 1;
        float step = 2f * Mathf.PI / circleCount;

        // n-1 points on circumference
        float scaledRadius=.95f*radius;
        for (int i = 0; i < circleCount; i++)
        {
            float angle = angleOffset + i * step;
            result[i] = PointOnCircle(center, scaledRadius, angle);
        }

        // last point at half radius
        result[count - 1] = PointOnCircle(center, radius * 0.5f, angleOffset);

        return result;
    }

    private Vector2 PointOnCircle(Vector2 center, float r, float angle)
    {
        return new Vector2(
            center.x + r * Mathf.Cos(angle),
            center.y + r * Mathf.Sin(angle)
        );
    }

    float Falloff(float dist, float maxDist)
    {
        if (maxDist <= 0f) return 0f;
        float t = Mathf.Clamp01(dist / maxDist);
        return 1f - t;
    }

    protected override void OnDrawGizmos_m()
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