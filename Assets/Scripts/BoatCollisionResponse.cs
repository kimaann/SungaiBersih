
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BoatCollisionResponse : MonoBehaviour
{
    [Header("Boat Knockback")]
    [SerializeField] private float boatKnockbackStrength = 4f;
    [Header("Rock Side Shift")]
    [SerializeField] private float rockSideShiftStrength = 6.8f;

    [Header("Wood Physics")]
    [SerializeField] private float logImpulse = 9f;
    [SerializeField] private float logTorque = 14f;
    [SerializeField] private float logPushDuration = 0.35f;
    [SerializeField] private float logRiverCurrentSpeed = 1.4f;

    [Header("Collision Settings")]
    [SerializeField] private float responseCooldown = 0.35f;
    [SerializeField] private float staySlideCooldown = 0.18f;
    [SerializeField] private float riverBankMarginX = 6.0f;

    private Rigidbody boatRb;
    private BoatMovement boatMovement;
    private BoatHealth boatHealth;
    private CameraFollow cameraFollow;
    private Collider[] boatColliders;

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

        // Nilai Inspector lama (5) lebih pelan dari autoForwardSpeed (6), pastikan kayu terlempar melewati kapal.
        logImpulse = Mathf.Max(logImpulse, 10f);
        rockSideShiftStrength = Mathf.Max(rockSideShiftStrength, 6.8f);
    }

    private void FixedUpdate()
    {
        float speedMult = boatMovement != null ? boatMovement.CurrentSpeedMultiplier : 1f;

        // Pulihkan tabrakan kayu yang di-reset checkpoint, dan hanyutkan kayu lepas mengikuti arus sungai (+Z).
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

            // Tunggu sebentar hingga kayu lepas dari dorongan haluan kapal, baru terbawa arus sungai (-Z).
            if (entry.rb != null && !entry.rb.isKinematic && Time.time >= entry.driftStartTime)
            {
                Vector3 vel = entry.rb.linearVelocity;
                float targetZ = -logRiverCurrentSpeed * speedMult;
                vel.z = Mathf.Lerp(vel.z, targetZ, 2.2f * Time.fixedDeltaTime);
                vel.x = Mathf.Lerp(vel.x, 0f, 1.8f * Time.fixedDeltaTime);
                vel.y = 0f;
                entry.rb.linearVelocity = vel;
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.collider.CompareTag("Obstacle"))
            return;

        if (boatHealth != null && !boatHealth.IsAlive)
            return;

        if (collision.contactCount == 0)
            return;

        bool tookDamageThisFrame = boatHealth == null || Mathf.Approximately(boatHealth.LastDamageTime, Time.time);

        ContactPoint contact = collision.GetContact(0);

        // Identifikasi jenis obstacle
        MovingObstacle movingObstacle =
            collision.collider.GetComponentInParent<MovingObstacle>();

        // berarti obstacle ini merupakan batu atau obstacle statis.
        if (movingObstacle == null)
        {
            if (Time.time < nextResponseTime)
                return;

            nextResponseTime = Time.time + responseCooldown;
            ApplyRockSideShift(collision.collider);
            if (tookDamageThisFrame)
            {
                GameSfx.PlayHitRock();
                if (cameraFollow != null)
                    cameraFollow.TriggerShake(0.18f, 0.35f);
            }
            return;
        }

        if (!movingObstacle.enabled)
            return;

        // Respons kapal tetap dijaga cooldown, tetapi kayu selalu terpental saat ditabrak.
        if (Time.time >= nextResponseTime)
        {
            nextResponseTime = Time.time + responseCooldown;

            Vector3 boatDirection =
                boatRb.worldCenterOfMass - contact.point;

            boatDirection.y = 0f;

            if (boatDirection.sqrMagnitude < 0.001f)
                boatDirection = -transform.forward;

            boatDirection.Normalize();

            if (boatMovement != null)
            {
                boatMovement.ApplyKnockback(
                    boatDirection * boatKnockbackStrength
                );
            }

            if (tookDamageThisFrame && cameraFollow != null)
                cameraFollow.TriggerShake(0.14f, 0.25f);
        }

        // Ambil Rigidbody milik kayu
        Rigidbody logRb =
            movingObstacle.GetComponent<Rigidbody>();

        // Jika tidak ditemukan, ambil dari collider
        if (logRb == null)
            logRb = collision.rigidbody;

        if (logRb == null)
            return;

        // Hentikan gerakan otomatis & abaikan tabrakan ulang agar kayu mati tidak mengganjal kapal
        movingObstacle.enabled = false;
        IgnoreLogUntilReset(movingObstacle, collision.collider, logRb);
        GameSfx.PlayHitWood();

        // Aktifkan fisika mengapung alami di permukaan air (tersibak lembut lalu hanyut ikut arus +Z)
        logRb.isKinematic = false;
        logRb.useGravity = false;
        logRb.linearDamping = 0.6f;
        logRb.angularDamping = 1.6f;

        // Kunci posisi Y & pitch/roll agar kayu tetap mengapung & berputar alami di atas air
        logRb.constraints =
            RigidbodyConstraints.FreezePositionY |
            RigidbodyConstraints.FreezeRotationX |
            RigidbodyConstraints.FreezeRotationZ;

        logRb.linearVelocity = Vector3.zero;
        logRb.angularVelocity = Vector3.zero;
        logRb.maxAngularVelocity = 8f;

        // Fase 1: ikut terdorong haluan kapal sedikit ke depan + samping, lalu fase 2 terbawa arus (-Z)
        float sideOffset = logRb.worldCenterOfMass.x - boatRb.worldCenterOfMass.x;
        float pushSide = Mathf.Abs(sideOffset) > 0.08f
            ? Mathf.Sign(sideOffset)
            : (logRb.worldCenterOfMass.x >= 0f ? 1f : -1f);

        Vector3 logDirection = new Vector3(pushSide * 1.15f, 0f, 0.55f).normalized;

        logRb.AddForce(
            logDirection * (logImpulse * 0.65f),
            ForceMode.Impulse
        );

        // Putaran yaw lembut alami di air
        logRb.AddTorque(
            Vector3.up * (-pushSide * Mathf.Max(3.5f, logTorque * 0.35f)),
            ForceMode.Impulse
        );

        logRb.WakeUp();
    }


    private void OnCollisionStay(Collision collision)
    {
        if (!collision.collider.CompareTag("Obstacle"))
            return;

        if (boatHealth != null && !boatHealth.IsAlive)
            return;

        if (Time.time < nextStaySlideTime)
            return;

        MovingObstacle movingObstacle =
            collision.collider.GetComponentInParent<MovingObstacle>();

        // Hanya bantu lepaskan kapal jika masih tertahan menempel di batu statis
        if (movingObstacle != null)
            return;

        float forwardSpeed = boatRb != null ? boatRb.linearVelocity.z : 0f;
        if (forwardSpeed > 2.2f)
            return;

        nextStaySlideTime = Time.time + staySlideCooldown;
        ApplyRockSideShift(collision.collider, includeBackNudge: true);
    }

    private void IgnoreLogUntilReset(MovingObstacle mover, Collider logCollider, Rigidbody logRb)
    {
        if (logCollider == null)
            return;

        SetIgnoreWithBoat(logCollider, true);
        ignoredLogs.Add((mover, logCollider, logRb, Time.time + logPushDuration));
    }

    private void SetIgnoreWithBoat(Collider obstacleCol, bool ignore)
    {
        if (boatColliders == null || obstacleCol == null)
            return;

        for (int i = 0; i < boatColliders.Length; i++)
        {
            if (boatColliders[i] != null && !boatColliders[i].isTrigger)
                Physics.IgnoreCollision(obstacleCol, boatColliders[i], ignore);
        }
    }

    private void ApplyRockSideShift(Collider rockCollider, bool includeBackNudge = false)
    {
        float boatX = boatRb.worldCenterOfMass.x;
        float rockX = rockCollider.bounds.center.x;
        float offsetX = boatX - rockX;

        float sideDirection;
        if (Mathf.Abs(boatX) > riverBankMarginX + 0.5f || Mathf.Abs(rockX) > riverBankMarginX)
        {
            // Dekat dinding kiri/kanan: selalu dorong ke arah tengah sungai agar tidak terjepit ke tembok.
            float refX = Mathf.Abs(boatX) > 0.1f ? boatX : rockX;
            sideDirection = -Mathf.Sign(refX);
        }
        else if (Mathf.Abs(offsetX) > 0.05f)
        {
            sideDirection = Mathf.Sign(offsetX);
        }
        else
        {
            sideDirection = rockX >= 0f ? -1f : 1f;
        }

        Vector3 sideShift = Vector3.right * sideDirection * rockSideShiftStrength;
        if (includeBackNudge)
            sideShift += Vector3.back * 1.6f;

        if (boatMovement != null)
        {
            boatMovement.ApplyKnockback(sideShift);
        }
    }

}
