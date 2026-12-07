using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BoatMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 7f;        // Kecepatan belok kiri/kanan & maju/mundur saat tekan WASD
    public float autoForwardSpeed = 6f; // Kecepatan maju otomatis kapal (+Z)
    public float acceleration = 20f;    // Seberapa cepat kapal ngebut saat mulai digerakkan
    public float deceleration = 28f;    // Seberapa cepat kapal melambat saat tombol dilepas

    [Header("Environment Speed")]
    [Tooltip("Multiplier kecepatan otomatis berdasarkan environment. Diatur oleh EnvironmentDifficultyController.")]
    [SerializeField, Min(0.01f)]
    private float environmentForwardSpeedMultiplier = 1f; // Pengali kecepatan per stage (Env 2 = 1.2x, Env 3 = 1.4x)

    [Header("Slow Motion")]
    [Range(0.01f, 1f)]
    public float slowMotionMultiplier = 0.15f; // Kecepatan saat slow-motion (popup klasifikasi muncul = 15% speed)

    private bool isSlowMotion; // Penanda apakah game sedang slow-motion

    [Header("Knockback")]
    [SerializeField] private float knockbackRecovery = 8f; // Seberapa cepat efek mental tabrakan hilang
    [SerializeField] private float maxKnockbackSpeed = 9f; // Batas maksimal kecepatan mental

    [Header("Visual Tilt")]
    [SerializeField] private float bankAngle = 12f;         // Sudut miring kiri-kanan kapal saat belok
    [SerializeField] private float forwardPitchAngle = 10f; // Sudut dongak/menukik kapal saat tekan W/S
    [SerializeField] private float visualRotationSpeed = 8f; // Kehalusan animasi miring kapal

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

        if (Input.GetKey(KeyCode.W)) z += 1f; // W = lebih cepat maju
        if (Input.GetKey(KeyCode.S)) z -= 1f; // S = melambat / rem
        if (Input.GetKey(KeyCode.A)) x -= 1f; // A = belok kiri
        if (Input.GetKey(KeyCode.D)) x += 1f; // D = belok kanan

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

// =========================================================================
// CONTEKAN CEPAT: BoatMovement.cs (GERAK & SETIR KAPAL - MILIK TEMAN)
// =========================================================================
// Nempel di: GameObject "Boat" (Inspector -> komponen "Boat Movement").
//
// Ringkasan isi:
// - Update()                    : Baca tombol keyboard W/A/S/D dan miringkan badan kapal (UpdateVisualTilt).
// - FixedUpdate()               : Gerakkan kapal maju otomatis (+Z) + input WASD + efek dorongan tabrakan (externalVelocity).
// - SetSlowMotion(bool)         : Dipanggil saat popup klasifikasi muncul supaya kapal melambat jadi 15%.
// - ApplyKnockback(Vector3)     : Dipanggil BoatCollisionResponse.cs saat nabrak batu/kayu.
// - ResetMovementForCheckpoint(): Hentikan semua kecepatan & luruskan kapal saat respawn.
//
// Cara Live-Edit cepat:
// - Ubah kecepatan maju / belok: langsung ubah Move Speed & Auto Forward Speed di Inspector Boat.
// - Ubah tombol setir (misal tambah Panah): ubah Input.GetKey(KeyCode.W/A/S/D) di fungsi Update().
