using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class RobotController : MonoBehaviour
{
    public float maxForwardSpeed = 10f;
    public float maxReverseSpeed = 5f;
    public float acceleration = 15f;
    public float deceleration = 20f;
    public float turnSpeed = 120f;

    public float turboMultiplier = 1.5f;
    public float turboEnergyCostPerSecond = 5f;

    public float gravity = 20f;

    public EnergySystem energySystem;

    CharacterController controller;
    float currentSpeed;
    float moveInput;
    float turnInput;
    bool turbo;
    float verticalVelocity;
    public bool controlsEnabled = true;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        if (!controlsEnabled)
        {
            moveInput = 0f;
            turnInput = 0f;
            return;
        }

        moveInput = Input.GetAxisRaw("Vertical");
        turnInput = Input.GetAxisRaw("Horizontal");
        turbo = Input.GetKey(KeyCode.LeftShift);

        bool noEnergy = energySystem != null && energySystem.CurrentEnergy <= 0.01f;

        float targetSpeed = 0f;

        if (!noEnergy && Mathf.Abs(moveInput) > 0.01f)
        {
            if (moveInput > 0f)
                targetSpeed = maxForwardSpeed;
            else
                targetSpeed = -maxReverseSpeed;

            if (turbo && energySystem != null && energySystem.CanUseTurbo())
            {
                targetSpeed *= turboMultiplier;
                energySystem.ConsumeTurboEnergy(turboEnergyCostPerSecond * Time.deltaTime);
            }
        }

        if (noEnergy)
            targetSpeed = 0f;

        float accel = Mathf.Abs(targetSpeed) > Mathf.Abs(currentSpeed) ? acceleration : deceleration;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, accel * Time.deltaTime);

        if (energySystem != null)
            energySystem.SetMoving(Mathf.Abs(currentSpeed) > 0.1f);

        if (Mathf.Abs(currentSpeed) > 0.01f && Mathf.Abs(turnInput) > 0.01f)
        {
            float directionSign = currentSpeed >= 0f ? 1f : -1f;
            float turn = turnInput * turnSpeed * directionSign * Time.deltaTime;
            transform.Rotate(0f, turn, 0f);
        }

        float dt = Time.deltaTime;
        bool wasGrounded = controller.isGrounded;
        if (wasGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        verticalVelocity -= gravity * dt;
        Vector3 horizontal = transform.forward * (currentSpeed * dt);
        horizontal.y = 0f;
        Vector3 displacement = horizontal;
        displacement.y = verticalVelocity * dt;

        if (wasGrounded)
            displacement.y += GetDownhillDisplacement(horizontal);

        controller.Move(displacement);
    }

    float GetDownhillDisplacement(Vector3 horizontal)
    {
        if (horizontal.sqrMagnitude < 0.000001f || controller.stepOffset <= 0f)
            return 0f;

        Bounds bounds = controller.bounds;
        Vector3 probeOrigin = bounds.center + horizontal;
        float probeDistance = bounds.extents.y + controller.stepOffset;
        if (!Physics.Raycast(probeOrigin, Vector3.down, out RaycastHit hit, probeDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
            hit.collider.transform.IsChildOf(transform) || hit.collider.CompareTag("TrafficCar"))
            return 0f;

        float minGroundY = Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad);
        if (hit.normal.y <= 0f || hit.normal.y < minGroundY)
            return 0f;

        // Compute how far the road plane descends over this frame's horizontal move.
        float drop = Vector3.Dot(horizontal, hit.normal) / hit.normal.y;
        return -Mathf.Clamp(drop, 0f, controller.stepOffset);
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!hit.collider.CompareTag("TrafficCar"))
            return;

        if (DeliveryManager.Instance != null)
            DeliveryManager.Instance.RegisterCollision();
    }
}