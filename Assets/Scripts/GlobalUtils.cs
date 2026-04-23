using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class GlobalUtils
{
    public static IEnumerator Interpolate(float from, float to, float duration, System.Action<float> cb, System.Action onComplete)
    {
        float startTime=Time.time;
        float toTime=startTime+duration;
        while (Time.time <= toTime) {
            float t=(Time.time-startTime)/duration;
            cb(Mathf.Lerp(from, to, t));
            yield return 0;
        }
        onComplete?.Invoke();
    }
    public static Vector2 ToXZ(Vector3 v) {
        return new Vector2(v.x, v.z);
    }
    public static Vector3 FromXZ(Vector2 v, float y=0f) {
        return new Vector3(v.x, y, v.y);
    }
    public static bool IsInBounds(Bounds bounds, Vector2 point)
    {
        return point.x >= bounds.min.x && point.x <= bounds.max.x && 
            point.y >= bounds.min.z && point.y <= bounds.max.z;
    }
    public static Vector2[] GenerateRandomEdgePoints(Bounds bounds, int pointCount)
    {
        if (pointCount <= 0) return new Vector2[0];
        Vector2[] points = new Vector2[pointCount];
        Vector2 min = new Vector2(bounds.min.x, bounds.min.z);
        Vector2 max = new Vector2(bounds.max.x, bounds.max.z);
        float width = max.x - min.x;
        float height = max.y - min.y;
        float perimeter = 2 * (width + height);
        float segmentLength = perimeter / pointCount;
        float maxOffset = segmentLength * 0.4f;
        
        for (int i = 0; i < pointCount; i++)
        {
            float baseDist = (i + 0.5f) * segmentLength;
            float offset = (Random.value * 2 - 1) * maxOffset;
            float dist = Mathf.Clamp(baseDist + offset, 0, perimeter);
            points[i] = GetPointOnPerimeter(dist, min, max, width, height, perimeter);
        }
        return points;
    }

    private static Vector2 GetPointOnPerimeter(float dist, Vector2 min, Vector2 max, float width, float height, float perimeter)
    {
        if (dist < width)
            return new Vector2(min.x + dist, min.y);
        else if (dist < width + height)
            return new Vector2(max.x, min.y + dist - width);
        else if (dist < 2 * width + height)
            return new Vector2(max.x - (dist - width - height), max.y);
        else
            return new Vector2(min.x, max.y - (dist - 2 * width - height));
    }
    public static Vector2[] SimplifyCurve(Vector2[] points, float angleThreshold = 7f, float minDistance = 1f)
    {
        if (points == null || points.Length < 3) return points;
        
        List<Vector2> simplified = new List<Vector2>();
        simplified.Add(points[0]);
        
        float cosThreshold = Mathf.Cos(angleThreshold * Mathf.Deg2Rad);
        Vector2 lastKept = points[0];
        
        for (int i = 1; i < points.Length - 1; i++)
        {
            Vector2 prev = points[i - 1];
            Vector2 curr = points[i];
            Vector2 next = points[i + 1];
            
            Vector2 dir1 = (curr - prev).normalized;
            Vector2 dir2 = (next - curr).normalized;
            float dot = Vector2.Dot(dir1, dir2);
            
            float distanceFromLast = Vector2.Distance(lastKept, curr);
            float distanceToNext = Vector2.Distance(curr, next);
            float segmentLength = Mathf.Min(distanceFromLast, distanceToNext);
            float adaptiveMinDist = dot > 0.999f ? float.MaxValue : minDistance;
            
            if (dot < cosThreshold || distanceFromLast > adaptiveMinDist)
            {
                simplified.Add(curr);
                lastKept = curr;
            }
        }
        
        simplified.Add(points[points.Length - 1]);
        return simplified.ToArray();
    }
}

public struct Mat2x2
{
    public float m00, m01;
    public float m10, m11;

    public Mat2x2(float m00, float m01, float m10, float m11)
    {
        this.m00 = m00;
        this.m01 = m01;
        this.m10 = m10;
        this.m11 = m11;
    }

    public float this[int row, int col] {
        get {
            return (row, col) switch
            {
            (0, 0) => m00,
            (0, 1) => m01,
            (1, 0) => m10,
            (1, 1) => m11,
            _ => 0f
            };
        }
        set {
            switch (row, col) {
            case (0, 0): m00 = value; break;
            case (0, 1): m01 = value; break;
            case (1, 0): m10 = value; break;
            case (1, 1): m11 = value; break;
            }
        }
    }

    public static Vector2 operator *(Mat2x2 m, Vector2 v) {
        // 快速路径：单位矩阵
        if (m.m00 == 1 && m.m01 == 0 && m.m10 == 0 && m.m11 == 1) return v;
        // negate
        if (m.m00 == -1 && m.m01 == 0 && m.m10 == 0 && m.m11 == -1) return new Vector2(-v.x, -v.y);
        // tangent: 向右转90度
        if (m.m00 == 0 && m.m01 == 1 && m.m10 == -1 && m.m11 == 0) return new Vector2(v.y, -v.x);
        // negtangent: 向左转90度
        if (m.m00 == 0 && m.m01 == -1 && m.m10 == 1 && m.m11 == 0) return new Vector2(-v.y, v.x);
        
        return new Vector2(
            m.m00 * v.x + m.m01 * v.y,
            m.m10 * v.x + m.m11 * v.y
        );
    }

    public static Mat2x2 operator *(Mat2x2 a, Mat2x2 b)
    {
        // 快速路径：单位矩阵
        if (a.m00 == 1 && a.m01 == 0 && a.m10 == 0 && a.m11 == 1) return b;
        if (b.m00 == 1 && b.m01 == 0 && b.m10 == 0 && b.m11 == 1) return a;
        
        // 通用计算
        return new Mat2x2(
            a.m00 * b.m00 + a.m01 * b.m10,
            a.m00 * b.m01 + a.m01 * b.m11,
            a.m10 * b.m00 + a.m11 * b.m10,
            a.m10 * b.m01 + a.m11 * b.m11
        );
    }

    public static Mat2x2 identity => new Mat2x2(1f, 0f, 0f, 1f);
    public static Mat2x2 tangent => new Mat2x2(0f, 1f, -1f, 0f);
    public static Mat2x2 negate => new Mat2x2(-1f, 0f, 0f, -1f);
    public static Mat2x2 negtangent => new Mat2x2(0f, -1f, 1f, 0f);
    public bool IsIdentity() => m00 == 1 && m01 == 0 && m10 == 0 && m11 == 1;
    public bool IsTangent() => m00 == 0 && m01 == 1 && m10 == -1 && m11 == 0;
    public bool IsNegate() => m00 == -1 && m01 == 0 && m10 == 0 && m11 == -1;
    public bool IsNegtangent() => m00 == 0 && m01 == -1 && m10 == 1 && m11 == 0;
    public override string ToString()
    {
        return $"[{m00},{m01},{m10},{m11}]";
    }
}
