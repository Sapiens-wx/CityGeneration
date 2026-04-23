using UnityEngine;

public class Customer : MonoBehaviour {
    void Update()
    {
        Vector3 dist=CarCtrl.Inst.transform.position-transform.position;
        if(dist.sqrMagnitude<RoadGen.Inst.roadWidth)
            PathFinder.Inst.NewCustomer();
    }
}