using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class MovingObstacle : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private Vector3 direction = Vector3.right;
    [SerializeField] private float speed = 2f;
    [SerializeField] private float travelDistance = 10f;

    [Header("Water Float")]
    [SerializeField] private float bobAmplitude = 0.045f;
    [SerializeField] private float bobFrequency = 2.1f;
    [SerializeField] private float swayAngle = 3.5f;

    private float environmentSpeedMultiplier = 1f;

    private Rigidbody rb;
    private Vector3 initialLocalPosition;
    private Quaternion initialLocalRotation;
    private float elapsed;
    private float phaseOffset;
    private BoatMovement boatMovement;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        boatMovement = FindFirstObjectByType<BoatMovement>();

        initialLocalPosition = transform.localPosition;
        initialLocalRotation = transform.localRotation;
        phaseOffset = Random.Range(0f, Mathf.PI * 2f);

        if (direction.sqrMagnitude < 0.001f)
            direction = Vector3.right;

        direction.Normalize();

        speed = Mathf.Max(0.1f, speed);
        travelDistance = Mathf.Max(0.1f, travelDistance);

        ResetObstacle();
    }

    public void Configure(Vector3 newDirection, float newSpeed, float newTravelDistance)
    {
        direction = newDirection.sqrMagnitude > 0.001f ? newDirection.normalized : Vector3.right;
        speed = Mathf.Max(0.1f, newSpeed);
        travelDistance = Mathf.Max(0.1f, newTravelDistance);
        initialLocalPosition = transform.localPosition;
        initialLocalRotation = transform.localRotation;
        phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        ResetObstacle();
    }

    public void SetEnvironmentSpeedMultiplier(float multiplier)
    {
        environmentSpeedMultiplier = Mathf.Max(0.01f, multiplier);
    }

    public void ResetObstacle()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody>();

        enabled = true;
        elapsed = 0f;

        if (rb != null)
        {
#if UNITY_6000_0_OR_NEWER
            if (!rb.isKinematic)
                rb.linearVelocity = Vector3.zero;
            rb.linearDamping = 0f;
            rb.angularDamping = 0.05f;
#else
            if (!rb.isKinematic)
                rb.velocity = Vector3.zero;
#endif
            rb.angularVelocity = Vector3.zero;
            rb.useGravity = false;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        if (TryGetComponent(out Collider mainCol))
            mainCol.enabled = true;

        transform.localPosition = initialLocalPosition;
        transform.localRotation = initialLocalRotation;
    }

    private void FixedUpdate()
    {
        float slowMotionMultiplier =
            boatMovement != null ? boatMovement.CurrentSpeedMultiplier : 1f;

        elapsed += Time.fixedDeltaTime *
                   slowMotionMultiplier *
                   environmentSpeedMultiplier;

        // Kurva sinus halus agar kayu melambat alami di tiap ujung lintasan (bukan memantul patah seperti PingPong).
        float omega = (speed * Mathf.PI) / Mathf.Max(0.1f, travelDistance);
        float t = 0.5f - 0.5f * Mathf.Cos(elapsed * omega + phaseOffset);
        float distance = t * travelDistance;

        float bobY = Mathf.Sin(elapsed * bobFrequency + phaseOffset) * bobAmplitude;
        Vector3 localPos = initialLocalPosition + direction * distance + Vector3.up * bobY;

        Vector3 worldPos = transform.parent != null
            ? transform.parent.TransformPoint(localPos)
            : localPos;

        float sway = Mathf.Sin(elapsed * (bobFrequency * 0.7f) + phaseOffset) * swayAngle;
        Quaternion localRot = Quaternion.Euler(0f, sway, 0f) * initialLocalRotation;
        Quaternion worldRot = transform.parent != null
            ? transform.parent.rotation * localRot
            : localRot;

        rb.MovePosition(worldPos);
        rb.MoveRotation(worldRot);
    }
}
