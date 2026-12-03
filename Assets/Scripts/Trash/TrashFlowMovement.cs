using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class TrashFlowMovement : MonoBehaviour
{
    [Header("ARUS SUNGAI")]
    [SerializeField]
    private Vector3 flowDirection =
        Vector3.forward;

    [SerializeField] private float currentSpeed = 1.2f;

    private float environmentSpeedMultiplier = 1f;

    private static readonly Collider[] obstacleBuffer = new Collider[8];

    private Rigidbody rb;
    private BoatMovement boatMovement;
    private Vector3 normalizedFlowDirection;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        boatMovement = FindFirstObjectByType<BoatMovement>();

        rb.useGravity = false;
        rb.isKinematic = true;

        rb.interpolation =
            RigidbodyInterpolation.Interpolate;

        rb.constraints =
            RigidbodyConstraints.FreezePositionY |
            RigidbodyConstraints.FreezeRotation;

        flowDirection.y = 0f;

        if (flowDirection.sqrMagnitude < 0.001f)
            flowDirection = Vector3.forward;

        normalizedFlowDirection =
            flowDirection.normalized;

        currentSpeed = Mathf.Max(0f, currentSpeed);
    }

    public void SetEnvironmentSpeedMultiplier(float multiplier)
    {
        environmentSpeedMultiplier = Mathf.Max(0.01f, multiplier);
    }

    private void FixedUpdate()
    {
        if (currentSpeed <= 0f)
            return;

        float slowMotionMultiplier =
            boatMovement != null ? boatMovement.CurrentSpeedMultiplier : 1f;

        float stepDist =
            currentSpeed *
            environmentSpeedMultiplier *
            slowMotionMultiplier *
            Time.fixedDeltaTime;

        Vector3 nextPos =
            rb.position + normalizedFlowDirection * stepDist;

        int hitCount = Physics.OverlapSphereNonAlloc(
            nextPos,
            0.9f,
            obstacleBuffer
        );

        for (int i = 0; i < hitCount; i++)
        {
            Collider hit = obstacleBuffer[i];

            if (hit == null || !hit.CompareTag("Obstacle"))
                continue;

            float offsetX = rb.position.x - hit.bounds.center.x;

            float side = Mathf.Abs(offsetX) > 0.05f
                ? Mathf.Sign(offsetX)
                : (rb.position.x >= 0f ? -1f : 1f);

            Vector3 deflectDir =
                new Vector3(side * 1.35f, 0f, 0.15f).normalized;

            nextPos = rb.position + deflectDir * stepDist;
            nextPos.x = Mathf.Clamp(nextPos.x, -8.2f, 8.2f);
            break;
        }

        rb.MovePosition(nextPos);
    }
}
