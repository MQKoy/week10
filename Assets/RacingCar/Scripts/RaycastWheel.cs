using UnityEngine;

public class RaycastWheel : MonoBehaviour
{
    [Header("Wheel")]
    public Transform visual;
    public float radius = 0.38f;
    public bool steers;
    public bool driven = true;
    public bool handbrakeWheel;

    [Header("Suspension (distance from mount to wheel centre)")]
    public float maxLength = 0.40f;
    public float minLength = 0.10f;
    public float springStrength = 30000f;
    public float damperStrength = 4000f;
    public float bumpStopStrength = 80000f;
    public LayerMask groundMask = Physics.DefaultRaycastLayers;

    [Header("Tire")]
    [Range(0f, 1f)] public float sideGrip = 0.5f;
    public float friction = 1.4f;
    public float forceHeight = 0.25f;

    [Header("Visual")]
    public float droopSpeed = 3f;
    public bool IsGrounded { get; private set; }
    public float Compression { get; private set; }
    public float Load { get; private set; }

    [HideInInspector] public float visualYawOffset;

    RaycastHit hit;
    float length;
    float visualLength;
    float spinSpeed;
    float spinAngle;

    void Awake()
    {
        length = visualLength = maxLength;
    }

    public void SimulateSuspension(Rigidbody body)
    {
        float rayLength = maxLength + radius;
        IsGrounded = Physics.Raycast(transform.position, -transform.up, out hit,
                                     rayLength, groundMask, QueryTriggerInteraction.Ignore);

        if (!IsGrounded)
        {
            length = maxLength;
            Compression = 0f;
            Load = 0f;
            return;
        }

        float rawLength = hit.distance - radius;
        length = Mathf.Clamp(rawLength, minLength, maxLength);
        Compression = maxLength - length;

        Vector3 relativeVelocity = body.GetPointVelocity(transform.position) - GroundVelocity();
        float upSpeed = Vector3.Dot(relativeVelocity, transform.up);

        float force = Compression * springStrength - upSpeed * damperStrength;
        if (rawLength < minLength)
            force += (minLength - rawLength) * bumpStopStrength;

        Load = Mathf.Max(0f, force);
        body.AddForceAtPosition(transform.up * Load, transform.position);
    }

    public void AddAntiRollForce(Rigidbody body, float force)
    {
        if (!IsGrounded) return;
        body.AddForceAtPosition(transform.up * force, transform.position);
        Load = Mathf.Max(0f, Load + force);
    }

    public void SimulateTire(Rigidbody body, float driveForce, float brakeForce, bool locked)
    {
        UpdateSpinSpeed(body, locked);
        if (!IsGrounded) return;

        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, hit.normal).normalized;
        Vector3 right = Vector3.Cross(hit.normal, forward);
        Vector3 velocity = body.GetPointVelocity(hit.point) - GroundVelocity();

        float forwardSpeed = Vector3.Dot(velocity, forward);
        float sideSpeed = Vector3.Dot(velocity, right);
        float massPerWheel = body.mass * 0.25f;

        float grip = locked ? sideGrip * 0.25f : sideGrip;
        float sideForce = -sideSpeed * grip * massPerWheel / Time.fixedDeltaTime;

        float forwardForce = driven ? driveForce : 0f;
        if (brakeForce > 0f)
        {
            float stopForce = -forwardSpeed * massPerWheel / Time.fixedDeltaTime;
            forwardForce += Mathf.Clamp(stopForce, -brakeForce, brakeForce);
        }

        float maxForce = Load * friction * (locked ? 0.7f : 1f);
        Vector3 tireForce = Vector3.ClampMagnitude(forward * forwardForce + right * sideForce, maxForce);

        body.AddForceAtPosition(tireForce, hit.point + transform.up * forceHeight);
    }

    void UpdateSpinSpeed(Rigidbody body, bool locked)
    {
        if (locked && IsGrounded)
        {
            spinSpeed = 0f;
            return;
        }

        Vector3 point = IsGrounded ? hit.point : transform.position;
        Vector3 velocity = body.GetPointVelocity(point);
        Vector3 forward = transform.forward;

        if (IsGrounded)
        {
            velocity -= GroundVelocity();
            forward = Vector3.ProjectOnPlane(forward, hit.normal).normalized;
        }

        spinSpeed = Vector3.Dot(velocity, forward) / radius * Mathf.Rad2Deg;
    }

    Vector3 GroundVelocity()
    {
        return hit.rigidbody != null ? hit.rigidbody.GetPointVelocity(hit.point) : Vector3.zero;
    }

    void Update()
    {
        if (visual == null) return;

        visualLength = length < visualLength
            ? length
            : Mathf.MoveTowards(visualLength, length, droopSpeed * Time.deltaTime);

        spinAngle = Mathf.Repeat(spinAngle + spinSpeed * Time.deltaTime, 360f);

        visual.localPosition = Vector3.down * visualLength;
        visual.localRotation = Quaternion.Euler(0f, visualYawOffset, 0f) * Quaternion.Euler(spinAngle, 0f, 0f);
    }

    void OnDrawGizmos()
    {
        bool grounded = Application.isPlaying && IsGrounded;
        Gizmos.color = grounded ? Color.green : Color.red;
        Vector3 end = grounded ? hit.point : transform.position - transform.up * (maxLength + radius);
        Gizmos.DrawLine(transform.position, end);
        Gizmos.DrawSphere(end, 0.05f);
    }
}
