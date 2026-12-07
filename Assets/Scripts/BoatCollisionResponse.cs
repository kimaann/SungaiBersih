using System.Collections.Generic;
using UnityEngine;

// Menangani respons fisik tabrakan kapal terhadap batu (geser anti-stuck) dan kayu (2-fase: dorong lalu hanyut -Z).
[RequireComponent(typeof(Rigidbody))]
public class BoatCollisionResponse : MonoBehaviour
{
    [Header("Boat Knockback")]
    [SerializeField] private float boatKnockbackStrength = 4f; // Kekuatan mental kapal saat nabrak kayu
    [Header("Rock Side Shift")]
    [SerializeField] private float rockSideShiftStrength = 6.8f; // Kekuatan geser samping kapal saat nabrak batu

    [Header("Wood Physics")]
    [SerializeField] private float logImpulse = 9f;            // Kekuatan dorongan kayu saat ditabrak
    [SerializeField] private float logTorque = 14f;            // Kekuatan putaran kayu saat ditabrak
    [SerializeField] private float logPushDuration = 0.35f;    // Lama Fase 1 (kayu terdorong haluan) sebelum hanyut
    [SerializeField] private float logRiverCurrentSpeed = 1.4f; // Kecepatan kayu hanyut ke belakang (-Z) di Fase 2

    [Header("Collision Settings")]
    [SerializeField] private float responseCooldown = 0.35f; // Jeda antar dorongan tabrakan
    [SerializeField] private float staySlideCooldown = 0.18f; // Jeda dorongan anti-stuck saat menempel batu
    [SerializeField] private float riverBankMarginX = 6.0f;  // Batas jarak yang dianggap dekat dinding sungai

    private Rigidbody boatRb;
    private BoatMovement boatMovement;
    private BoatHealth boatHealth;
    private CameraFollow cameraFollow;
    private Collider[] boatColliders; // Semua collider milik kapal

    // Catatan daftar kayu yang baru ditabrak (collider di-ignore sementara lalu dihanyutkan).
    private readonly List<(MovingObstacle mover, Collider col, Rigidbody rb, float driftStartTime)> ignoredLogs =
        new List<(MovingObstacle, Collider, Rigidbody, float)>();

    private float nextResponseTime;
    private float nextStaySlideTime;

    private void Awake()
    {
        boatRb = GetComponent<Rigidbody>();
        boatMovement = GetComponent<BoatMovement>();
        boatHealth = GetComponent<BoatHealth>();
        cameraFollow = FindFirstObjectByType<CameraFollow>();
        boatColliders = GetComponentsInChildren<Collider>(true);

        // Pastikan lantai nilai Inspector lama cukup kuat di kecepatan Env 1-3.
        logImpulse = Mathf.Max(logImpulse, 10f);
        rockSideShiftStrength = Mathf.Max(rockSideShiftStrength, 6.8f);
    }

    private void Start()
    {
        // Abaikan MeshCollider permukaan River agar dasar kapal (Y=-0.01) tidak tersangkut di sambungan antar stage.
        EnvironmentLooper looper = FindFirstObjectByType<EnvironmentLooper>();
        if (looper == null || looper.segments == null) return;

        foreach (Transform seg in looper.segments)
        {
            if (seg == null) continue;
            foreach (Collider col in seg.GetComponentsInChildren<Collider>(true))
                if (col.gameObject.name.Equals("River", System.StringComparison.OrdinalIgnoreCase))
                    SetIgnoreWithBoat(col, true);
        }
    }

    private void FixedUpdate()
    {
        float speedMult = boatMovement != null ? boatMovement.CurrentSpeedMultiplier : 1f;

        // Pulihkan tabrakan kayu saat checkpoint me-resetnya, dan hanyutkan kayu lepas ke arus (-Z).
        for (int i = ignoredLogs.Count - 1; i >= 0; i--)
        {
            var entry = ignoredLogs[i];
            if (entry.mover == null || entry.col == null)
            {
                ignoredLogs.RemoveAt(i);
                continue;
            }

            if (entry.mover.enabled)
            {
                SetIgnoreWithBoat(entry.col, false);
                ignoredLogs.RemoveAt(i);
                continue;
            }

            // Fase 2: setelah lepas dari dorongan haluan kapal, kayu terbawa arus sungai (-Z).
            if (entry.rb != null && !entry.rb.isKinematic && Time.time >= entry.driftStartTime)
            {
                Vector3 vel = entry.rb.linearVelocity;
                vel.z = Mathf.Lerp(vel.z, -logRiverCurrentSpeed * speedMult, 2.2f * Time.fixedDeltaTime);
                vel.x = Mathf.Lerp(vel.x, 0f, 1.8f * Time.fixedDeltaTime);
                vel.y = 0f;
                entry.rb.linearVelocity = vel;
            }
        }
    }

    // Jalan saat kapal baru menyentuh obstacle: bedakan antara batu statis dan kayu bergerak.
    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.collider.CompareTag("Obstacle") || collision.contactCount == 0) return;
        if (boatHealth != null && !boatHealth.IsAlive) return;

        // Cek apakah BoatHealth baru saja mengurangi HP di frame ini (biar SFX tidak bunyi saat kebal).
        bool tookDamageThisFrame = boatHealth == null || Mathf.Approximately(boatHealth.LastDamageTime, Time.time);
        MovingObstacle movingObstacle = collision.collider.GetComponentInParent<MovingObstacle>();

        // 1. Batu statis (tidak punya MovingObstacle): geser ke sisi aman + bunyi & getar kamera.
        if (movingObstacle == null)
        {
            if (Time.time < nextResponseTime) return;
            nextResponseTime = Time.time + responseCooldown;

            ApplyRockSideShift(collision.collider);
            if (tookDamageThisFrame)
            {
                GameSfx.PlayHitRock();
                if (cameraFollow != null) cameraFollow.TriggerShake(0.65f, 3.0f); // Getar kuat seperti gempa saat nabrak batu
            }
            return;
        }

        if (!movingObstacle.enabled) return; // Abaikan kayu yang sudah terpental

        // 2. Kayu bergerak: dorong kapal sedikit + lepaskan kayu agar mengapung alami.
        if (Time.time >= nextResponseTime)
        {
            nextResponseTime = Time.time + responseCooldown;
            Vector3 dir = boatRb.worldCenterOfMass - collision.GetContact(0).point; // Arah menjauh dari titik tabrak
            dir.y = 0f;
            dir = dir.sqrMagnitude < 0.001f ? -transform.forward : dir.normalized;

            if (boatMovement != null) boatMovement.ApplyKnockback(dir * boatKnockbackStrength);
            if (tookDamageThisFrame && cameraFollow != null) cameraFollow.TriggerShake(0.45f, 2.0f); // Getar seperti gempa saat nabrak kayu
        }

        // Matikan gerak otomatis kayu & buat tembus dari kapal agar tidak mengganjal.
        Rigidbody logRb = movingObstacle.GetComponent<Rigidbody>();
        movingObstacle.enabled = false;
        SetIgnoreWithBoat(collision.collider, true);
        ignoredLogs.Add((movingObstacle, collision.collider, logRb, Time.time + logPushDuration));
        GameSfx.PlayHitWood();

        // Fase 1: bangunkan fisika kayu, kunci posisi Y & miringnya agar tetap mengapung datar.
        logRb.isKinematic = false;
        logRb.useGravity = false;
        logRb.linearDamping = 0.6f;  // Rem air untuk gerak lurus
        logRb.angularDamping = 1.6f; // Rem air untuk putaran
        logRb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        logRb.linearVelocity = Vector3.zero;
        logRb.angularVelocity = Vector3.zero;
        logRb.maxAngularVelocity = 8f;

        // Tentukan kayu terdorong ke kanan (+1) atau kiri (-1) dari haluan kapal.
        float sideOffset = logRb.worldCenterOfMass.x - boatRb.worldCenterOfMass.x;
        float pushSide = Mathf.Abs(sideOffset) > 0.08f ? Mathf.Sign(sideOffset) : (logRb.worldCenterOfMass.x >= 0f ? 1f : -1f);
        Vector3 logDir = new Vector3(pushSide * 1.15f, 0f, 0.55f).normalized;

        logRb.AddForce(logDir * (logImpulse * 0.65f), ForceMode.Impulse);                               // Dorong kayu
        logRb.AddTorque(Vector3.up * (-pushSide * Mathf.Max(3.5f, logTorque * 0.35f)), ForceMode.Impulse); // Putar kayu
        logRb.WakeUp();
    }

    // Jalan terus selama kapal masih menempel di batu (anti-stuck).
    private void OnCollisionStay(Collision collision)
    {
        if (!collision.collider.CompareTag("Obstacle") || Time.time < nextStaySlideTime) return;
        if (boatHealth != null && !boatHealth.IsAlive) return;
        if (collision.collider.GetComponentInParent<MovingObstacle>() != null) return; // Hanya untuk batu

        // Jika kapal masih melaju normal (> 2.2), berarti tidak nyangkut.
        if (boatRb != null && boatRb.linearVelocity.z > 2.2f) return;

        nextStaySlideTime = Time.time + staySlideCooldown;
        ApplyRockSideShift(collision.collider, includeBackNudge: true); // Geser samping + sedikit mundur
    }

    // Nyalakan/matikan tabrakan antara sebuah collider dengan seluruh collider kapal.
    private void SetIgnoreWithBoat(Collider obstacleCol, bool ignore)
    {
        if (boatColliders == null || obstacleCol == null) return;
        for (int i = 0; i < boatColliders.Length; i++)
            if (boatColliders[i] != null && !boatColliders[i].isTrigger)
                Physics.IgnoreCollision(obstacleCol, boatColliders[i], ignore);
    }

    // Geser kapal ke samping saat menabrak batu (sadar tepi sungai agar tidak terjepit).
    private void ApplyRockSideShift(Collider rockCollider, bool includeBackNudge = false)
    {
        float boatX = boatRb.worldCenterOfMass.x;
        float rockX = rockCollider.bounds.center.x;
        float offsetX = boatX - rockX;

        // Dekat dinding kiri/kanan: selalu dorong ke tengah sungai agar kapal tidak terjepit ke tembok.
        float sideDir;
        if (Mathf.Abs(boatX) > riverBankMarginX + 0.5f || Mathf.Abs(rockX) > riverBankMarginX)
            sideDir = -Mathf.Sign(Mathf.Abs(boatX) > 0.1f ? boatX : rockX);
        else if (Mathf.Abs(offsetX) > 0.05f)
            sideDir = Mathf.Sign(offsetX);
        else
            sideDir = rockX >= 0f ? -1f : 1f;

        Vector3 shift = Vector3.right * sideDir * rockSideShiftStrength;
        if (includeBackNudge) shift += Vector3.back * 1.6f;

        if (boatMovement != null) boatMovement.ApplyKnockback(shift);
    }
}


// =========================================================================
// CONTEKAN CEPAT: BoatCollisionResponse.cs (FISIKA TABRAKAN BATU & KAYU)
// =========================================================================
// Nempel di: GameObject "Boat" (cek Inspector -> komponen "Boat Collision Response").
//
// Cara bedakan Batu vs Kayu: cek komponen MovingObstacle pada benda yang ditabrak.
// - Tidak punya (null) = BATU -> geser kapal ke samping (ApplyRockSideShift). Jika dekat dinding sungai
//   (> riverBankMarginX), selalu dorong ke tengah (X = 0) biar tidak kejepit.
//   OnCollisionStay() bantu dorong lagi kalau kapal masih nyangkut di batu (anti-stuck).
// - Punya MovingObstacle = KAYU (2 Fase alami):
//   * Fase 1 (0 - 0.35 detik): matikan MovingObstacle, collider kayu di-ignore dari kapal,
//     nyalakan fisika (isKinematic = false), lalu dorong (AddForce) & putar (AddTorque).
//   * Fase 2 (> 0.35 detik di FixedUpdate): kayu hanyut perlahan ke belakang (-Z) ikut arus sungai.
//   * Saat respawn checkpoint, kayu otomatis pulih tabrakannya begitu mover.enabled == true lagi.
// - Start(): abaikan collider permukaan "River" agar dasar kapal tidak nyangkut di sambungan antar stage.
//
// Cara Live-Edit cepat:
// - Ubah kekuatan dorongan batu / kayu / kecepatan hanyut: langsung edit di Inspector Boat.
