using UnityEngine;
using UnityEngine.InputSystem;

public class CarCtrl : Singleton<CarCtrl>
{
    public float acc;
    public float maxSpd;
    public float maxSteerAngle;
    public float steerSpd;
    public WheelCollider[] frontWheels;
    public Rigidbody rb;

    public InputSystem_Actions input;
    float maxSpdSqrd;
    void Start()
    {
        input=new InputSystem_Actions();
        input.Enable();
        input.Player.ToggleMap.performed+=ctx=>Map.Inst.SwitchZoomAmount();
        maxSpdSqrd=maxSpd*maxSpd;
    }
    void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere(rb.centerOfMass+transform.position, 1f);
    }
    float steer;
    void FixedUpdate() {
        // throttle
        float throttle=input.Player.Move.ReadValue<float>();
        throttle*=acc;
        // clamp speed
        Vector3 v=rb.linearVelocity;
        float spdSqrd=Vector3.Dot(v,v);
        if (spdSqrd > maxSpdSqrd)
        {
        }
        // steer
        steer=Mathf.Lerp(steer, input.Player.Steer.ReadValue<float>()*maxSteerAngle, steerSpd);
        // apply throttle and turn wheel
        foreach(WheelCollider wheel in frontWheels)
        {
            wheel.motorTorque=throttle;
            wheel.steerAngle=steer;
        }
    }
}