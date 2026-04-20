using UnityEngine;
using System.Collections.Generic;
using System;

public class RoadGen : Singleton<RoadGen>
{
    public Bounds bounds = new Bounds(Vector3.zero, Vector3.one * 10f);
    [Header("Road Walker")]
    [SerializeField] int level1RoadCount = 5;
    [SerializeField] float level1StepSize = .6f;
    [SerializeField] float dirLerpAmount = 0.1f;  // 方向插值平滑系数
    [Header("Simplify Road")]
    public float roadMinDist;
    public float roadMinAngle;
    public float roadConnectMinDist; // used for connect road nodes of the graph
    [Header("Build Graph")]
    public float graphGridSize;
    [Header("Build Road")]
    public float roadWidth;
    int maxIterations = 10000;    // 防止无限循环
    float maxTotalDistance = 1000f; // 最大总距离

    void OnDrawGizmosSelected() {
        Gizmos.color=Color.green;
        Gizmos.DrawWireCube(bounds.center, bounds.size);
    }
    public RoadGraph GenerateRoadsMain()
    {
        List<Vector2[]> roads = RoadGen.Inst.RoadLevel2Raw();
        SimplifyRoad(roads, roadMinDist, roadMinAngle);
        IntersectionSolver.EnsureIntersect(roads);
        RoadGraph graph=RoadGraphBuilder.CreateRoadGraph(bounds, roads, graphGridSize);
        RoadGraphBuilder.ResolveFragmentation(graph, roadConnectMinDist);
        return graph;
    }
    public List<Vector2[]> RoadLevel1Raw() {
        Vector2[] points=GlobalUtils.GenerateRandomEdgePoints(bounds, level1RoadCount);
        List<Vector2[]> roads=new List<Vector2[]>(level1RoadCount);
        for(int i = 0; i < level1RoadCount; ++i) {
            roads.Add(RoadWalk(points[i], level1StepSize, GetTensorMatrix(points[i]), null, RoadWalkEndCond_OutOfBounds));
        }
        return roads;
    }
    public List<Vector2[]> RoadLevel2Raw() {
        Vector2[] points=TensorField.Inst.GetRoadWalkPoints();
        List<Vector2[]> roads=new List<Vector2[]>(points.Length*4);
        for(int i = 0; i < points.Length; ++i) {
            roads.Add(RoadWalk(points[i], level1StepSize, Mat2x2.identity, null, RoadWalkEndCond_OutOfBounds));
            roads.Add(RoadWalk(points[i], level1StepSize, Mat2x2.tangent, null, RoadWalkEndCond_OutOfBounds));
            roads.Add(RoadWalk(points[i], level1StepSize, Mat2x2.negate, null, RoadWalkEndCond_OutOfBounds));
            roads.Add(RoadWalk(points[i], level1StepSize, Mat2x2.negtangent, null, RoadWalkEndCond_OutOfBounds));
        }
        return roads;
    }
    // Walker
    /// <summary>
    /// 从起点开始沿张量场方向行走，带自定义结束条件
    /// </summary>
    /// <param name="start">起始位置</param>
    /// <param name="stepSize">每步步长</param>
    /// <param name="mat">方向变换矩阵</param>
    /// <param name="endCondition">ends when returns true. <List<Vector2> path, Vector2 worldPos></param>
    /// <returns>路径点数组</returns>
    public Vector2[] RoadWalk(Vector2 start, float stepSize, Mat2x2 mat, List<Vector2[]> existingRoads, System.Func<List<Vector2>, Vector2 ,bool> endCondition)
    {
        // constants
        float cos45=Mathf.Cos(Mathf.PI/4);

        List<Vector2> path = new List<Vector2>();
        
        Vector2 currentPos = start;
        Vector2 dir = Vector2.zero; // 初始方向
        
        path.Add(currentPos);
        
        float totalDistance = 0f;
        int iterations = 0;
        
        while (iterations < maxIterations && totalDistance < maxTotalDistance)
        {
            // 检查自定义结束条件
            if (endCondition != null && endCondition(path, currentPos)) {
                break;
            }
            
            // 采样当前位置的张量场方向
            Vector2 sampledDir = TensorField.Inst.Sample(currentPos);
            // 归一化新方向，避免零向量
            if (sampledDir.magnitude > 0.001f)
                sampledDir.Normalize();
            else
                sampledDir = dir; // 如果采样结果为零，保持原方向
            
            // 应用变换矩阵
            Vector2 newDir = mat * sampledDir;

            // if the angle between them is too big, change the matrix
            if (dir != Vector2.zero) {
                float cos_angle=Vector2.Dot(newDir, dir);
                if(Mathf.Abs(cos_angle)<cos45){
                    mat=Mat2x2.tangent*mat;
                    cos_angle=Vector2.Dot(Mat2x2.tangent*newDir, dir);
                }
                if(cos_angle<0)
                    mat=Mat2x2.negate*mat;
                newDir=mat*sampledDir;
            }
            
            // 平滑插值方向
            if(iterations==0)
                dir=newDir;
            else
                dir = Vector2.Lerp(dir, newDir, dirLerpAmount);
            
            // 归一化插值后的方向
            if (dir.magnitude > 0.001f)
                dir.Normalize();
            
            // 沿方向前进
            currentPos += dir * stepSize;
            path.Add(currentPos);
            
            totalDistance += stepSize;
            iterations++;
        }
        
        return GlobalUtils.SimplifyCurve(path.ToArray());
    }
    bool RoadWalkEndCond_OutOfBounds(List<Vector2> path, Vector2 worldPos)
    {
        return !GlobalUtils.IsInBounds(bounds, worldPos);
    }
    #region GetTensorMatrix
    /// <summary>
    /// modify the input direction so that the road walker won't directly go outside of the bounds (if the road walker starts at the boundary)
    /// </summary>
    private Mat2x2 GetTensorMatrix(Vector2 worldPos)
    {
        Vector2 dir = TensorField.Inst.Sample(worldPos);
        if (dir == Vector2.zero) return Mat2x2.identity;
        dir.Normalize();
        Mat2x2 ret;
        
        Vector2 min = new Vector2(bounds.min.x, bounds.min.z);
        Vector2 max = new Vector2(bounds.max.x, bounds.max.z);
        float width = max.x - min.x;
        float height = max.y - min.y;
        
        bool outwards = IsOutwards(worldPos, dir, min, max);
        bool alongEdge = IsAlongEdge(worldPos, dir, min, max, width, height);
        
        if (alongEdge) {
            Vector2 tangentDir = Mat2x2.tangent * dir;
            bool tangentOutwards = IsOutwards(worldPos, tangentDir, min, max);
            ret=tangentOutwards?Mat2x2.negtangent:Mat2x2.tangent;
        } else if (outwards && !alongEdge)
            ret = Mat2x2.negate;
        else
            ret = Mat2x2.identity;
        return ret;
    }

    private bool IsOutwards(Vector2 pos, Vector2 dir, Vector2 min, Vector2 max)
    {
        float distToLeft = pos.x - min.x;
        float distToRight = max.x - pos.x;
        float distToBottom = pos.y - min.y;
        float distToTop = max.y - pos.y;
        
        float minDist = Mathf.Min(distToLeft, distToRight, distToBottom, distToTop);
        float eps = 0.001f;
        
        if (Mathf.Abs(distToLeft - minDist) < eps && dir.x < 0) return true;
        if (Mathf.Abs(distToRight - minDist) < eps && dir.x > 0) return true;
        if (Mathf.Abs(distToBottom - minDist) < eps && dir.y < 0) return true;
        if (Mathf.Abs(distToTop - minDist) < eps && dir.y > 0) return true;
        return false;
    }

    private bool IsAlongEdge(Vector2 pos, Vector2 dir, Vector2 min, Vector2 max, float width, float height)
    {
        float distToLeft = pos.x - min.x;
        float distToRight = max.x - pos.x;
        float distToBottom = pos.y - min.y;
        float distToTop = max.y - pos.y;
        
        float minDist = Mathf.Min(distToLeft, distToRight, distToBottom, distToTop);
        float eps = 0.001f;
        
        Vector2 edgeDir;
        if (Mathf.Abs(distToLeft - minDist) < eps || Mathf.Abs(distToRight - minDist) < eps)
            edgeDir = new Vector2(0, 1);
        else if (Mathf.Abs(distToBottom - minDist) < eps || Mathf.Abs(distToTop - minDist) < eps)
            edgeDir = new Vector2(1, 0);
        else
            return false;
        
        float dot = Mathf.Abs(Vector2.Dot(dir, edgeDir));
        return dot > 0.70710678f;
    }
    #endregion
    #region Simplify Road
    public void SimplifyRoad(List<Vector2[]> roads, float minDist, float minAngle)
    {
        float cosThresh = Mathf.Cos(minAngle * Mathf.Deg2Rad);

        for (int r = 0; r < roads.Count; r++)
        {
            var pts = roads[r];
            if (pts == null || pts.Length < 2) continue;

            int i = 0;
            while (i < pts.Length - 1)
            {
                int j = i;
                while (j < pts.Length - 1 && ShouldRemoveSegment(pts, j, roads, r, minDist, cosThresh))
                    j++;

                if (j == i) { i++; continue; }

                var (a, b) = Split(pts, i, j);
                roads[r] = a;
                if (b.Length > 1) roads.Add(b);
                pts = a;
            }
        }
    }

    private bool ShouldRemoveSegment(Vector2[] pts, int idx, List<Vector2[]> roads, int selfIdx, float minDist, float cosThresh)
    {
        Vector2 s0 = pts[idx];
        Vector2 s1 = pts[idx + 1];
        float lenS = (s1 - s0).magnitude;
        if (lenS <= 1e-6f) return false;

        for (int r = 0; r < roads.Count; r++)
        {
            var other = roads[r];
            if (other == null || other.Length < 2) continue;

            for (int k = 0; k < other.Length - 1; k++)
            {
                if (r == selfIdx && k == idx) continue;

                Vector2 l0 = other[k];
                Vector2 l1 = other[k + 1];
                float lenL = (l1 - l0).magnitude;
                if (lenL < lenS) continue;

                if (!AngleOk(s0, s1, l0, l1, cosThresh)) continue;
                if (SegmentDist(s0, s1, l0, l1) >= minDist) continue;
                if (PercentOnS(s0, s1, l0, l1) <= 0.5f) continue;

                return true;
            }
        }
        return false;
    }

    private bool AngleOk(Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1, float cosThresh)
    {
        Vector2 da = (a1 - a0).normalized;
        Vector2 db = (b1 - b0).normalized;
        return Mathf.Abs(Vector2.Dot(da, db)) >= cosThresh;
    }

    private float SegmentDist(Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1)
    {
        if (Intersect(a0, a1, b0, b1)) return 0f;

        float d0 = PointSegDist(a0, b0, b1);
        float d1 = PointSegDist(a1, b0, b1);
        float d2 = PointSegDist(b0, a0, a1);
        float d3 = PointSegDist(b1, a0, a1);
        return Mathf.Min(Mathf.Min(d0, d1), Mathf.Min(d2, d3));
    }

    private float PercentOnS(Vector2 s0, Vector2 s1, Vector2 l0, Vector2 l1)
    {
        Vector2 ds = s1 - s0;
        float lenS = ds.magnitude;
        if (lenS <= 1e-6f) return 0f;

        Vector2 dir = ds / lenS;

        float t0 = Vector2.Dot(l0 - s0, dir);
        float t1 = Vector2.Dot(l1 - s0, dir);

        float minT = Mathf.Max(0f, Mathf.Min(t0, t1));
        float maxT = Mathf.Min(lenS, Mathf.Max(t0, t1));

        float overlap = Mathf.Max(0f, maxT - minT);
        return overlap / lenS;
    }

    private float PointSegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Vector2.Dot(p - a, ab) / ab.sqrMagnitude;
        t = Mathf.Clamp01(t);
        Vector2 proj = a + ab * t;
        return (p - proj).magnitude;
    }

    private bool Intersect(Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1)
    {
        float o1 = Orient(a0, a1, b0);
        float o2 = Orient(a0, a1, b1);
        float o3 = Orient(b0, b1, a0);
        float o4 = Orient(b0, b1, a1);
        return o1 * o2 < 0f && o3 * o4 < 0f;
    }

    private float Orient(Vector2 a, Vector2 b, Vector2 c)
    {
        return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    }

    private (Vector2[], Vector2[]) Split(Vector2[] pts, int start, int end)
    {
        List<Vector2> first = new List<Vector2>();
        List<Vector2> second = new List<Vector2>();

        for (int i = 0; i <= start; i++) first.Add(pts[i]);
        for (int i = end; i < pts.Length; i++) second.Add(pts[i]);

        return (first.ToArray(), second.ToArray());
    }
    #endregion
}
