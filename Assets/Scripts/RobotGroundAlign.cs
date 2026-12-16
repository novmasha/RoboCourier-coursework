using UnityEngine;

public class RobotGroundAlign : MonoBehaviour
{
    public Transform visualRoot;
    public float alignSpeed = 10f;
    public float raycastDistance = 2f;
    public LayerMask groundMask = ~0;

    Quaternion baseLocalRotation;

    void Awake()
    {
        if (visualRoot != null)
            baseLocalRotation = visualRoot.localRotation;
        else
            baseLocalRotation = Quaternion.identity;
    }

    void LateUpdate()
    {
        if (!visualRoot) return;

        Ray ray = new Ray(transform.position + Vector3.up * 0.5f, Vector3.down);
        if (Physics.Raycast(ray, out RaycastHit hit, raycastDistance, groundMask, QueryTriggerInteraction.Ignore))
        {
            Vector3 projectedForward = Vector3.ProjectOnPlane(transform.forward, hit.normal).normalized;
            if (projectedForward.sqrMagnitude < 0.001f)
                projectedForward = transform.forward;

            Quaternion worldRotation = Quaternion.LookRotation(projectedForward, hit.normal);

            Quaternion targetRotation = worldRotation * baseLocalRotation;

            visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, targetRotation, alignSpeed * Time.deltaTime);
        }
        else
        {
            Quaternion worldRotation = Quaternion.LookRotation(transform.forward, Vector3.up);
            Quaternion targetRotation = worldRotation * baseLocalRotation;
            visualRoot.rotation = Quaternion.Slerp(visualRoot.rotation, targetRotation, alignSpeed * Time.deltaTime);
        }
    }
}