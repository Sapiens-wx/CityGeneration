using UnityEngine;

public class CamCtrl : Singleton<CamCtrl>
{
    public Transform target;

    Vector3 offset;
    Quaternion rotationOffset;
    void Start() {
        offset=transform.position-target.transform.position;
        rotationOffset=target.rotation*Quaternion.Inverse(transform.rotation);
    }
    void Update() {
        transform.position=offset+target.transform.position;
        transform.rotation=rotationOffset*target.rotation;
    }
}