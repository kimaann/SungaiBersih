using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BoatMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 7f;
    public float autoForwardSpeed = 6f;
    public float acceleration = 20f;
    public float deceleration = 28f;

    [Header("Environment Speed")]
    [Tooltip("Multiplier kecepatan otomatis berdasarkan environment. Diatur oleh EnvironmentDifficultyController.")]
    [SerializeField, Min(0.01f)]
    private float environmentForwardSpeedMultiplier = 1f;

    [Header("Slow Motion")]
    [Range(0.01f, 1f)]
    public float slowMotionMultiplier = 0.15f;

    private bool isSlowMotion;

    [Header("Knockback")]
    [SerializeField] private float knockbackRecovery = 8f;
    [SerializeField] private float maxKnockbackSpeed = 9f;

    [Header("Visual Tilt")]
    [SerializeField] private float bankAngle = 12f;
    [SerializeField] private float forwardPitchAngle = 10f;
    [SerializeField] private float visualRotationSpeed = 8f;

    private Rigidbody rb;
    private Transform visualTransform;

    private Vector3 inputDirection;
    private Vector3 movementVelocity;
    private Vector3 externalVelocity;

    private Quaternion initialVisualRotation;

    public float CurrentSpeedMultiplier =>
        isSlowMotion ? slowMotionMultiplier : 1f;

    public float CurrentAutoForwardSpeed =>
        autoForwardSpeed * environmentForwardSpeedMultiplier;

    public void SetEnvironmentForwardSpeedMultiplier(float multiplier)
    {
        environmentForwardSpeedMultiplier = Mathf.Max(0.01f, multiplier);
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        visualTransform = transform.Find("Boatvisual");

        if (visualTransform != null)
        {
            initialVisualRotation = visualTransform.localRotation;
        }
        else
        {
            Debug.LogError(
                "BoatMovement: Boatvisual tidak ditemukan!"
            );
        }

        Transform colliderTransform = transform.Find("BoatCollider");

        if (colliderTransform != null &&
            colliderTransform.TryGetComponent(out MeshRenderer mr))
        {
            mr.enabled = false;
        }

        rb.useGravity = false;
        rb.isKinematic = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode =
            CollisionDetectionMode.ContinuousDynamic;

        rb.constraints =
            RigidbodyConstraints.FreezePositionY |
            RigidbodyConstraints.FreezeRotation;

#if UNITY_6000_0_OR_NEWER
        Vector3 initialVelocity = rb.linearVelocity;
#else
        Vector3 initialVelocity = rb.velocity;
#endif

        movementVelocity = new Vector3(
            initialVelocity.x,
            0f,
            initialVelocity.z
        );
    }

    // =====================================
    // SLOW MOTION
    // =====================================

    public void SetSlowMotion(bool active)
    {
        isSlowMotion = active;
    }

    // =====================================
    // INPUT
    // =====================================

    private void Update()
    {
        float x = 0f;
        float z = 0f;

        if (Input.GetKey(KeyCode.W)) z += 1f;
        if (Input.GetKey(KeyCode.S)) z -= 1f;
        if (Input.GetKey(KeyCode.A)) x -= 1f;
        if (Input.GetKey(KeyCode.D)) x += 1f;

        inputDirection = Vector3.ClampMagnitude(
            new Vector3(x, 0f, z),
            1f
        );

        UpdateVisualTilt();
    }

    // =====================================
    // VISUAL ROTATION
    // =====================================

    private void UpdateVisualTilt()
    {
        if (visualTransform == null)
            return;

        // Kapal memiliki orientasi induk sekitar Y = 90 derajat.
        // Local X = sumbu panjang kapal (roll/bank).
        // Local Z = sumbu samping kapal (pitch).

        Quaternion bankRotation = Quaternion.AngleAxis(
            inputDirection.x * bankAngle,
            Vector3.right
        );

        Quaternion pitchRotation = Quaternion.AngleAxis(
            inputDirection.z * forwardPitchAngle,
            Vector3.forward
        );

        Quaternion targetRotation =
            initialVisualRotation *
            bankRotation *
            pitchRotation;

        float smoothFactor = 1f - Mathf.Exp(
            -visualRotationSpeed * Time.deltaTime
        );

        visualTransform.localRotation = Quaternion.Slerp(
            visualTransform.localRotation,
            targetRotation,
            smoothFactor
        );
    }

    // =====================================
    // AXIS ACCELERATION
    // =====================================

    private float GetAxisRate(float current, float target)
    {
        bool reversing = current * target < -0.0001f;

        bool acceleratingNow =
            !reversing &&
            Mathf.Abs(target) > Mathf.Abs(current);

        return acceleratingNow ? acceleration : deceleration;
    }

    // =====================================
    // PHYSICS MOVEMENT
    // =====================================

    private void FixedUpdate()
    {
        float speedMultiplier = isSlowMotion
            ? Mathf.Clamp(slowMotionMultiplier, 0.01f, 1f)
            : 1f;

        // Hanya kecepatan otomatis ke depan yang dikalikan.
        // Input W/S dan A/D tetap menggunakan nilai moveSpeed semula.
        float adjustedAutoForwardSpeed =
            autoForwardSpeed * environmentForwardSpeedMultiplier;

        Vector3 targetVelocity = new Vector3(
            inputDirection.x * moveSpeed,
            0f,
            inputDirection.z * moveSpeed + adjustedAutoForwardSpeed
        ) * speedMultiplier;

        float xRate = GetAxisRate(
            movementVelocity.x,
            targetVelocity.x
        );

        float zRate = GetAxisRate(
            movementVelocity.z,
            targetVelocity.z
        );

        movementVelocity.x = Mathf.MoveTowards(
            movementVelocity.x,
            targetVelocity.x,
            xRate * speedMultiplier * Time.fixedDeltaTime
        );

        movementVelocity.z = Mathf.MoveTowards(
            movementVelocity.z,
            targetVelocity.z,
            zRate * speedMultiplier * Time.fixedDeltaTime
        );

        externalVelocity = Vector3.MoveTowards(
            externalVelocity,
            Vector3.zero,
            knockbackRecovery *
            speedMultiplier *
            Time.fixedDeltaTime
        );

        Vector3 finalVelocity =
            movementVelocity +
            externalVelocity * speedMultiplier;

#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = new Vector3(
            finalVelocity.x,
            0f,
            finalVelocity.z
        );
#else
        rb.velocity = new Vector3(
            finalVelocity.x,
            0f,
            finalVelocity.z
        );
#endif
    }

    // =====================================
    // CHECKPOINT RESET
    // =====================================

    public void ResetMovementForCheckpoint()
    {
        inputDirection = Vector3.zero;
        movementVelocity = Vector3.zero;
        externalVelocity = Vector3.zero;
        isSlowMotion = false;

        if (rb != null)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector3.zero;
#else
            rb.velocity = Vector3.zero;
#endif
            rb.angularVelocity = Vector3.zero;
        }

        if (visualTransform != null)
            visualTransform.localRotation = initialVisualRotation;
    }

    // =====================================
    // KNOCKBACK
    // =====================================

    public void ApplyKnockback(Vector3 velocityChange)
    {
        velocityChange.y = 0f;

        externalVelocity += velocityChange;

        externalVelocity = Vector3.ClampMagnitude(
            externalVelocity,
            maxKnockbackSpeed
        );
    }
}
