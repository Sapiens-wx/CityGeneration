using UnityEngine;
using UnityEngine.InputSystem;

public class CarCtrl : Singleton<CarCtrl>
{
    public float acc;
    public float maxSpd;
    public float maxSteerAngle;
    public float steerSpd;
    public WheelCollider[] frontWheels;

    Rigidbody rb;

    InputSystem_Actions input;
    float maxSpdSqrd;
    protected override void Awake() {
        base.Awake();
        rb=GetComponent<Rigidbody>();
    }
    void Start()
    {
        input=new InputSystem_Actions();
        input.Enable();
        maxSpdSqrd=maxSpd*maxSpd;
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
            float t=Mathf.Clamp01((spdSqrd-maxSpdSqrd)/5);
            throttle=Mathf.Lerp(throttle, 0, t);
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