using System;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class FinishLine : MonoBehaviour
{
    public Action<RaycastCarController> onCrossed;

    void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        RaycastCarController car = other.GetComponentInParent<RaycastCarController>();
        if (car != null && onCrossed != null) onCrossed(car);
    }
}
