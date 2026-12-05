using UnityEngine;

[RequireComponent(typeof(RaycastCarController))]
public class CarProfile : MonoBehaviour
{
    public string displayName = "Car";
    [TextArea] public string description = "";
    public Color accent = Color.red;

    RaycastCarController Controller => GetComponent<RaycastCarController>();

    public float TopSpeedKmh => Controller.maxSpeedKmh;

    public float SpeedRating => Mathf.Clamp01(Controller.maxSpeedKmh / 260f);

    public float AccelerationRating
    {
        get
        {
            float accel = Controller.engineForce / GetComponent<Rigidbody>().mass; // m/s^2
            return Mathf.Clamp01(accel / 14f);
        }
    }

    public float GripRating
    {
        get
        {
            RaycastWheel w = Controller.wheels[0];
            return Mathf.Clamp01(w.friction * w.sideGrip / 0.95f);
        }
    }

    public float SuspensionRating
    {
        get
        {
            RaycastWheel w = Controller.wheels[0];
            return Mathf.Clamp01((w.maxLength - w.minLength) / 0.5f);
        }
    }
    public float GroundOffset
    {
        get
        {
            RaycastWheel w = Controller.wheels[0];
            return w.maxLength + w.radius - w.transform.localPosition.y + 0.02f;
        }
    }
}
