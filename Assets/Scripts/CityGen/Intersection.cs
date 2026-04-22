using System.Collections.Generic;
using UnityEngine;

public class Intersection : MonoBehaviour
{
    [SerializeField] Transform[] trafficLights;
    [SerializeField] Transform trafficLightsFor3;
    public void Setup(List<Vector2> dirs)
    {
        Vector3 scale=new Vector3(RoadGen.Inst.roadWidth, RoadGen.Inst.roadWidth, RoadGen.Inst.roadWidth);
        transform.localScale=scale;
        RandomizeLightsOrder();
        RandomizeLights();
        if(dirs.Count==3)
            Setup3(dirs);
        else if(dirs.Count==4)
            Setup4(dirs);
    }
    public void UpdatePosition(Vector3 worldPos) {
        transform.position=worldPos;
        foreach(Transform t in trafficLights)
            UpdatePositionRecursive(t);
        UpdatePositionRecursive(trafficLightsFor3);
    }
    void UpdatePositionRecursive(Transform t)
    {
        if(t==null) return;
        Vector3 worldPos=t.transform.position;
        worldPos.y=Terrain.Inst.SampleHeight(worldPos);
        t.position=worldPos;
        foreach(Transform c in t) {
            UpdatePositionRecursive(c);
        }
    }
    void Setup3(List<Vector2> dirs)
    {
        DestroyImmediate(trafficLights[2].gameObject);
        DestroyImmediate(trafficLights[3].gameObject);
        // make dirs[0]<->dirs[1] opposite
        float minDot=float.MaxValue;
        int minIdx1=-1, minIdx2=-1;
        int[] combinations=new int[]{0,1,0,2,1,2};
        for(int i = combinations.Length - 1; i > 0; i -= 2) {
            float dot=Vector2.Dot(dirs[combinations[i]], dirs[combinations[i-1]]);
            if (dot < minDot) {
                minIdx1=combinations[i];
                minIdx2=combinations[i-1];
                minDot=dot;
            }
        }
        if(minIdx1==0)
            Swap(dirs, minIdx2, 1);
        else if(minIdx2==0)
            Swap(dirs, minIdx1, 1);
        else if(minIdx1==1)
            Swap(dirs, minIdx2, 0);
        else if(minIdx2==1)
            Swap(dirs, minIdx1, 0);
        // align to the direction
        for(int i = 0; i < 2; ++i) {
            AlignTo(trafficLights[i], dirs[i]);
        }
        AlignTo(trafficLightsFor3, dirs[2]);
    }
    void Setup4(List<Vector2> dirs)
    {
        DestroyImmediate(trafficLightsFor3.gameObject);
        // make dirs[0]<->dirs[1] opposite, and 2 3 opposite
        int oppositeRoadIdx=-1;
        float minDot=float.MaxValue;
        for(int i = 1; i < dirs.Count; ++i) {
            float dot=Vector2.Dot(dirs[0], dirs[i]);
            if(dot < minDot) {
                minDot=dot;
                oppositeRoadIdx=i;
            }
        }
        Swap(dirs, 1, oppositeRoadIdx);
        // align to the direction
        for(int i = 0; i < 4; ++i) {
            AlignTo(trafficLights[i], dirs[i]);
        }
    }
    void AlignTo(Transform t, Vector2 dir)
    {
        Vector3 dir3=GlobalUtils.FromXZ(dir);
        t.forward=dir3;
    }
    void RandomizeLightsOrder() {
        if(Random.Range(0f, 1f) > .5f) {
            Swap<Transform>(trafficLights, 0, 2);
            Swap<Transform>(trafficLights, 1, 3);
        }
    }
    // toggle between stop sign and traffic lights
    void RandomizeLights() {
        for(int i = 0; i < 4; i += 2) {
            Transform obj1=trafficLights[i], obj2=trafficLights[i+1];
            if (Random.Range(0f, 1f) > .5f)
            {
                GameObject stopSign1=obj1.Find("StopSign").gameObject;
                GameObject stopSign2=obj2.Find("StopSign").gameObject;
                DestroyImmediate(stopSign1);
                DestroyImmediate(stopSign2);
            } else {
                GameObject light1=obj1.Find("Light").gameObject;
                GameObject light2=obj2.Find("Light").gameObject;
                DestroyImmediate(light1);
                DestroyImmediate(light2);
            }
        }
        // traffic light for 3
        if (Random.Range(0f, 1f) > .5f)
        {
            GameObject stopSign=trafficLightsFor3.Find("StopSign").gameObject;
            DestroyImmediate(stopSign);
        } else {
            GameObject light=trafficLightsFor3.Find("Light").gameObject;
            DestroyImmediate(light);
        }
    }
    void Swap<T>(T[] list, int idx1, int idx2) {
        if(idx1==idx2) return;
        T tmp=list[idx1];
        list[idx1]=list[idx2];
        list[idx2]=tmp;
    }
    void Swap<T>(List<T> list, int idx1, int idx2) {
        if(idx1==idx2) return;
        T tmp=list[idx1];
        list[idx1]=list[idx2];
        list[idx2]=tmp;
    }
}