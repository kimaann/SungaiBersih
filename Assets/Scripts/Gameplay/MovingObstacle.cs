using UnityEngine;

// Menggerakkan kayu melintasi sungai dengan kurva kosinus halus + bobbing/sway air, mendukung speed Env & reset checkpoint.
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
    private BoatMovement boatMovement;
    private Vector3 initialLocalPosition;
    private Quaternion initialLocalRotation;
    private float elapsed;
    private float phaseOffset;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        boatMovement = FindFirstObjectByType<BoatMovement>();
        Configure(direction, speed, travelDistance);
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

    public void SetEnvironmentSpeedMultiplier(float multiplier) =>
        environmentSpeedMultiplier = Mathf.Max(0.01f, multiplier);

    public void ResetObstacle()
    {
        rb ??= GetComponent<Rigidbody>();
        enabled = true;
        elapsed = 0f;

        if (rb != null)
        {
            if (!rb.isKinematic) rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.linearDamping = 0f;
            rb.angularDamping = 0.05f;
            rb.useGravity = false;
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        }

        if (TryGetComponent(out Collider mainCol))
            mainCol.enabled = true;

        transform.SetLocalPositionAndRotation(initialLocalPosition, initialLocalRotation);
    }

    private void FixedUpdate()
    {
        float slowMult = boatMovement != null ? boatMovement.CurrentSpeedMultiplier : 1f;
        elapsed += Time.fixedDeltaTime * slowMult * environmentSpeedMultiplier;

        // Kurva kosinus halus agar kayu melambat alami di tiap ujung lintasan.
        float omega = (speed * Mathf.PI) / Mathf.Max(0.1f, travelDistance);
        float distance = (0.5f - 0.5f * Mathf.Cos(elapsed * omega + phaseOffset)) * travelDistance;
        float bobY = Mathf.Sin(elapsed * bobFrequency + phaseOffset) * bobAmplitude;

        Vector3 localPos = initialLocalPosition + direction * distance + Vector3.up * bobY;
        Vector3 worldPos = transform.parent != null ? transform.parent.TransformPoint(localPos) : localPos;

        float sway = Mathf.Sin(elapsed * (bobFrequency * 0.7f) + phaseOffset) * swayAngle;
        Quaternion localRot = Quaternion.Euler(0f, sway, 0f) * initialLocalRotation;
        Quaternion worldRot = transform.parent != null ? transform.parent.rotation * localRot : localRot;

        rb.MovePosition(worldPos);
        rb.MoveRotation(worldRot);
    }
}


// =========================================================================
// CONTEKAN CEPAT: MovingObstacle.cs (GERAK KAYU MENGAPUNG)
// =========================================================================
// Nempel di: Template "Log_01" di dalam EnvironmentSegment (lalu diduplikat oleh NaturalRiverObstacles).
//
// Ringkasan isi:
// - Configure()                     : Terima arah, kecepatan, dan jarak tempuh dari NaturalRiverObstacles.
// - SetEnvironmentSpeedMultiplier() : Dipanggil script difficulty teman (Stage 3 kayu jadi 1.7x lebih cepat).
// - ResetObstacle()                 : Dipanggil checkpoint teman saat respawn -> pulangkan kayu ke posisi awal.
// - FixedUpdate()                   : Gabungkan 3 gerakan halus:
//     1) Geser kiri-kanan pakai Cos (melambat halus di ujung seperti ayunan).
//     2) Naik-turun pelan pakai Sin (bobY, ±4,5 cm seperti pelampung).
//     3) Goyang miring pelan (sway, ±3,5 derajat).
//     Lalu ubah posisi/rotasi lokal ke dunia (TransformPoint) & gerakkan lewat rb.MovePosition.
//
// Cara Live-Edit cepat:
// - Ubah tinggi naik-turun / goyang air: ubah bobAmplitude, bobFrequency, swayAngle di Inspector Log_01.
// - Ubah kecepatan kayu hasil spawn: ubah Random.Range(1.4f, 2.6f) di NaturalRiverObstacles.cs (SpawnLog).
