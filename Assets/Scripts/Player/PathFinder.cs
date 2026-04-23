using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PathFinder : Singleton<PathFinder>
{
    public LineRenderer line;
    public Customer customerPrefab;
    void Start() {
        NewCustomer();
    }
    Customer customer;
    Coroutine navigateCoro;
    public void NewCustomer() {
        if(customer!=null)
            Destroy(customer.gameObject);
        RoadNode toNode;
        Vector2 toPos=GetRandomPointOnRoad(out toNode);
        customer=Instantiate(customerPrefab);
        customer.transform.position=GlobalUtils.FromXZ(toPos, Terrain.Inst.SampleHeight(toPos));
        navigateCoro=StartCoroutine(DisplayPathToCustomer(toNode, toPos));
    }
    IEnumerator DisplayPathToCustomer(RoadNode toNode, Vector2 toPos)
    {
        Customer curCustomer=customer;
        WaitForSeconds wait=new WaitForSeconds(1);
        RoadNode lastFromNode=null;
        List<RoadNode> lastPath=null;
        while (curCustomer == customer)
        {
            RoadNode fromNode=CityGen.Inst.graph.GetRoadNode(GlobalUtils.ToXZ(CarCtrl.Inst.transform.position));
            List<RoadNode> path=lastPath;
            if(fromNode!=lastFromNode)
                path=CityGen.Inst.graph.FindPath(fromNode, toNode);
            DisplayRoad(path, toPos);
            lastPath=path;
            lastFromNode=fromNode;
            yield return wait;
        }
    }
    public void DisplayRoad(List<RoadNode> path, Vector2 toPos)
    {
        LineRenderer lr = line;
        Vector3 fromPos = CarCtrl.Inst.transform.position;

        List<Vector3> pts = new();

        void AddIfValid(Vector3 a, Vector3 b)
        {
            a.y=20;
            b.y=20;
            if ((a - b).sqrMagnitude >= 0.01f)
            {
                if (pts.Count == 0 || pts[^1] != a) pts.Add(a);
                pts.Add(b);
            }
        }

        if (path == null || path.Count == 0)
        {
            AddIfValid(fromPos, GlobalUtils.FromXZ(toPos));
        }
        else
        {
            Vector3 p0 = GlobalUtils.FromXZ(path[0].worldPos);
            Vector3 p1 = GlobalUtils.FromXZ(path[^1].worldPos);
            Vector3 end = GlobalUtils.FromXZ(toPos);

            AddIfValid(fromPos, p0);

            for (int i = 0; i < path.Count - 1; i++)
            {
                AddIfValid(GlobalUtils.FromXZ(path[i].worldPos),
                        GlobalUtils.FromXZ(path[i + 1].worldPos));
            }

            AddIfValid(p1, end);
        }

        lr.positionCount = pts.Count;
        for (int i = 0; i < pts.Count; i++)
            lr.SetPosition(i, pts[i]);
    }
    Vector2 GetRandomPointOnRoad(out RoadNode closestNode)
    {
        closestNode = null;

        var a = GetRandomRoadNode();
        if (a == null || a.neighbors.Count == 0)
            return Vector2.zero;

        RoadNode b = null;
        int i = 0;
        int idx = Random.Range(0, a.neighbors.Count);

        foreach (var n in a.neighbors)
        {
            if (i++ == idx)
            {
                b = n;
                break;
            }
        }

        if (b == null)
            return a.worldPos;

        float t = Random.value;
        Vector2 p = Vector2.Lerp(a.worldPos, b.worldPos, t);

        closestNode = (t < 0.5f) ? a : b;

        return p;
    }
    RoadNode GetRandomRoadNode()
    {
        RoadGraph graph=CityGen.Inst.graph;
        if (graph.nodes.Count == 0) return null;

        int index = UnityEngine.Random.Range(0, graph.nodes.Count);
        int i = 0;

        foreach (var n in graph.nodes.Values)
        {
            if (i++ == index)
                return n;
        }

        return null;
    }
}