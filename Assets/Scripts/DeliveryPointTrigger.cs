using UnityEngine;

public class DeliveryPointTrigger : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (DeliveryManager.Instance == null) return;

        Transform point = transform.parent != null ? transform.parent : transform;

        if (DeliveryManager.Instance.IsCurrentDeliveryPoint(point))
        {
            DeliveryManager.Instance.CompleteCurrentTask();
        }
    }
}