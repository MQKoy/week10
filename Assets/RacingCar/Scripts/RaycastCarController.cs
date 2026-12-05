using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody))]
public class RaycastCarController : MonoBehaviour
{
    public RaycastWheel[] wheels = new RaycastWheel[4];

    public float engineForce = 9000f;
    public float brakeForce = 14000f;
    public float maxSpeedKmh = 180f;
    public float maxReverseKmh = 35f;

    public float maxSteerAngle = 32f;
    public float highSpeedSteerAngle = 8f;
    public float steerSpeed = 120f;
    public float visualSteerSpeed = 360f;

    public Vector3 centerOfMass = new Vector3(0f, -0.15f, 0f);
    public float antiRollStrength = 9000f;
    public float downforce = 2.5f;


    public bool inputLocked;

    public bool externalInput;
    [Range(-1f, 1f)] public float externalThrottle;
    [Range(-1f, 1f)] public float externalSteer;

    Rigidbody body;
    float throttle, steerInput, steerAngle, visualSteer;
    bool handbrake;

    public float SpeedKmh => body != null ? body.linearVelocity.magnitude * 3.6f : 0f;
    public float ForwardSpeed => Vector3.Dot(body.linearVelocity, transform.forward);

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.centerOfMass = centerOfMass;
    }

    void Update()
    {
        bool flip = false;
        float t = 0f, s = 0f;
        bool hb = false;

        if (inputLocked)
        {
           
        }
        else if (externalInput)
        {
            t = externalThrottle;
            s = externalSteer;
        }
        else
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;
            if (k != null)
            {
                t = Axis(k.wKey.isPressed || k.upArrowKey.isPressed,
                         k.sKey.isPressed || k.downArrowKey.isPressed);
                s = Axis(k.dKey.isPressed || k.rightArrowKey.isPressed,
                         k.aKey.isPressed || k.leftArrowKey.isPressed);
                hb = k.spaceKey.isPressed;
                flip = k.rKey.wasPressedThisFrame;
            }
#else
            t = Input.GetAxisRaw("Vertical");
            s = Input.GetAxisRaw("Horizontal");
            hb = Input.GetKey(KeyCode.Space);
            flip = Input.GetKeyDown(KeyCode.R);
#endif
        }

        throttle = t;
        steerInput = s;
        handbrake = hb;
        if (flip) FlipUpright();

        UpdateWheelSteeringVisuals();
    }

    void UpdateWheelSteeringVisuals()
    {
        float target = steerInput * maxSteerAngle;
        visualSteer = Mathf.MoveTowards(visualSteer, target, visualSteerSpeed * Time.deltaTime);

        foreach (RaycastWheel w in wheels)
            w.visualYawOffset = w.steers ? visualSteer - steerAngle : 0f;
    }

    static float Axis(bool positive, bool negative)
    {
        return (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }

    void FixedUpdate()
    {
        float speed = ForwardSpeed;
        float maxSpeed = maxSpeedKmh / 3.6f;

        float limit = Mathf.Lerp(maxSteerAngle, highSpeedSteerAngle, Mathf.Abs(speed) / maxSpeed);
        steerAngle = Mathf.MoveTowards(steerAngle, steerInput * limit, steerSpeed * Time.fixedDeltaTime);

        foreach (RaycastWheel w in wheels)
        {
            if (w.steers) w.transform.localRotation = Quaternion.Euler(0f, steerAngle, 0f);
            w.SimulateSuspension(body);
        }

        ApplyAntiRoll(wheels[0], wheels[1]);
        ApplyAntiRoll(wheels[2], wheels[3]);

        float drive = 0f;
        float brake = 0f;

        if (Mathf.Abs(throttle) < 0.05f)
            brake = inputLocked || Mathf.Abs(speed) < 1f ? brakeForce : brakeForce * 0.04f;
        else if (throttle * speed < -0.5f)
            brake = brakeForce;
        else
        {
            float top = throttle > 0f ? maxSpeed : maxReverseKmh / 3.6f;
            float fade = 1f - Mathf.Pow(Mathf.Clamp01(Mathf.Abs(speed) / top), 2f);
            drive = throttle * engineForce * fade;
        }

        int drivenCount = 0;
        foreach (RaycastWheel w in wheels)
            if (w.driven) drivenCount++;

        foreach (RaycastWheel w in wheels)
        {
            bool locked = handbrake && w.handbrakeWheel;
            float wheelDrive = locked ? 0f : drive / Mathf.Max(1, drivenCount);
            float wheelBrake = locked ? brakeForce * 0.5f : brake * 0.25f;
            w.SimulateTire(body, wheelDrive, wheelBrake, locked);
        }

        if (IsAnyWheelGrounded())
            body.AddForce(-transform.up * downforce * speed * speed);
    }

    void ApplyAntiRoll(RaycastWheel left, RaycastWheel right)
    {
        float force = (left.Compression - right.Compression) * antiRollStrength;
        left.AddAntiRollForce(body, force);
        right.AddAntiRollForce(body, -force);
    }

    bool IsAnyWheelGrounded()
    {
        foreach (RaycastWheel w in wheels)
            if (w.IsGrounded) return true;
        return false;
    }
    public void FlipUpright()
    {
        TeleportTo(transform.position + Vector3.up * 1.5f, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
    }

    public void TeleportTo(Vector3 position, Quaternion rotation)
    {
        if (body == null) body = GetComponent<Rigidbody>();

        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.position = position;
        body.rotation = rotation;
        transform.SetPositionAndRotation(position, rotation);
        Physics.SyncTransforms();

        steerAngle = 0f;
        visualSteer = 0f;
        foreach (RaycastWheel w in wheels)
            if (w.steers) w.transform.localRotation = Quaternion.identity;
    }
}
