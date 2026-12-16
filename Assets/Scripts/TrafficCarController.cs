using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class TrafficCarController : MonoBehaviour
{
    public TrafficPath path;
    public float speed = 5f;
    public float turnSpeed = 180f;

    CharacterController controller;
    int currentIndex;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void Start()
    {
        currentIndex = 0;
        SnapToWaypoint();
    }

    void Update()
    {
        if (path == null || path.waypoints == null || path.waypoints.Length == 0) return;

        Transform target = path.waypoints[currentIndex];
        if (!target) return;

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;

        if (distance < 0.5f)
        {
            currentIndex = (currentIndex + 1) % path.waypoints.Length;
            return;
        }

        Vector3 dir = toTarget.normalized;
        if (dir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.deltaTime);
        }

        controller.Move(transform.forward * speed * Time.deltaTime);
    }

    void SnapToWaypoint()
    {
        if (path == null || path.waypoints == null || path.waypoints.Length == 0) return;
        Transform wp = path.waypoints[0];
        if (!wp) return;
        transform.position = wp.position;
    }
}