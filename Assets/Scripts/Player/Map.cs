using UnityEngine;

public class Map : Singleton<Map>
{
    public float zoomAmount;
    public RectTransform map;
    public Camera mapCam;
    void Start()
    {
        mapCam.Render();
        mapCam.targetTexture=null;
        mapCam.gameObject.SetActive(false);
    }
    Vector2 World2MapPos(Vector3 worldPos) {
        float width=mapCam.orthographicSize;
        // normalized position
        Vector2 normalizedPos=new Vector2(worldPos.x-mapCam.transform.position.x, worldPos.z-mapCam.transform.position.z)/width;
        normalizedPos.x*=map.sizeDelta.x/2*zoomAmount;
        normalizedPos.y*=map.sizeDelta.y/2*zoomAmount;
        return normalizedPos;
    }
    void FixedUpdate()
    {
        Vector2 playerMapPos=World2MapPos(CarCtrl.Inst.transform.position);
        map.localPosition=-playerMapPos;
        map.localScale=new Vector3(zoomAmount, zoomAmount, zoomAmount);
        // direction
        float dir=Vector3.SignedAngle(mapCam.transform.up, CarCtrl.Inst.transform.forward, Vector3.up);
        map.parent.transform.eulerAngles=new Vector3(0,0,dir);
    }
}