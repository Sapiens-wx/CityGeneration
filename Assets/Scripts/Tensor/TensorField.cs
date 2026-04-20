using System;
using UnityEngine;

public class TensorField:Singleton<TensorField>
{
    [SerializeField] float defaultDir, defaultDirWeight;
    [SerializeField] TensorSource[] tensorSources;
    public Vector2 Sample(Vector2 worldPos)
    {
        if (tensorSources == null || tensorSources.Length == 0)
            return DefaultDir();

        Vector2 weightedSum = Vector2.zero;
        float totalWeight = 0f;

        for (int i = 0; i < tensorSources.Length; i++)
        {
            if (tensorSources[i] == null) continue;

            float w;
            Vector2 val = tensorSources[i].Sample(worldPos, out w);

            if (w <= 0f) continue;

            weightedSum += val * w;
            totalWeight += w;
        }
        //apply default dir
        totalWeight+=defaultDirWeight;
        weightedSum+=Rad2Dir(defaultDir)*defaultDirWeight;
        
        if (totalWeight <= 1e-6f)
            return DefaultDir();

        return (weightedSum / totalWeight).normalized;
    }
    public float SampleHeight(Vector2 worldPos)
    {
        if (tensorSources == null || tensorSources.Length == 0)
            return 0;

        float weightedSum = 0f;
        float totalWeight = 0f;

        for (int i = 0; i < tensorSources.Length; i++)
        {
            if (tensorSources[i] == null) continue;

            float w;
            float val = tensorSources[i].SampleHeight(worldPos, out w);

            if (w <= 0f) continue;

            weightedSum += val * w;
            totalWeight += w;
        }
        
        if (totalWeight <= 1e-6f)
            return 0;

        return weightedSum / totalWeight;
    }
    public Vector2[] GetRoadWalkPoints()
    {
        int pointCount=0;
        foreach(TensorSource ts in tensorSources)
            pointCount+=ts.roadWalkPointCount;
        Vector2[] res=new Vector2[pointCount];
        int i=0;
        foreach(TensorSource ts in tensorSources)
        {
            Array.Copy(ts.GetRoadWalkPoints(ts.roadWalkPointCount), 0, res, i, ts.roadWalkPointCount);
            i+=ts.roadWalkPointCount;
        }
        return res;
    }
    Vector2 Rad2Dir(float rad) {
        return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
    }
    Vector2 DefaultDir()
    {
        return Rad2Dir(defaultDir);
    }
}