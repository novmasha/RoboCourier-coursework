using UnityEngine;

public class SlowZone : MonoBehaviour
{
    public float speedMultiplier = 0.5f;

    void OnTriggerEnter(Collider other)
    {
        var rc = other.GetComponent<RobotController>();
        if (rc == null)
            rc = other.GetComponentInParent<RobotController>();

        if (rc != null)
        {
            rc.maxForwardSpeed *= speedMultiplier;
            rc.maxReverseSpeed *= speedMultiplier;
            Debug.Log("SlowZone ENTER: " + rc.name);
        }
    }

    void OnTriggerExit(Collider other)
    {
        var rc = other.GetComponent<RobotController>();
        if (rc == null)
            rc = other.GetComponentInParent<RobotController>();

        if (rc != null)
        {
            rc.maxForwardSpeed /= speedMultiplier;
            rc.maxReverseSpeed /= speedMultiplier;
            Debug.Log("SlowZone EXIT: " + rc.name);
        }
    }
}