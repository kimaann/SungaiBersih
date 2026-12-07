using System.Collections;
using UnityEngine;

/// <summary>
/// Menyimpan checkpoint pada awal setiap environment.
/// Urutan EnvironmentLooper.segments harus:
/// Element 0 = Environment 01
/// Element 1 = Environment 02
/// Element 2 = Environment 03
/// </summary>
public class EnvironmentCheckpointManager : MonoBehaviour
{
    [Header("REFERENSI")]
    [SerializeField] private EnvironmentLooper environmentLooper;
    [SerializeField] private Transform boat;
    [SerializeField] private BoatMovement boatMovement;
    [SerializeField] private BoatHealth boatHealth;
    [SerializeField] private RiverClarityUI claritySystem;

    [Header("CHECKPOINT")]
    [Tooltip("Jarak dari awal River untuk mengaktifkan checkpoint environment berikutnya.")]
    [SerializeField, Min(0f)] private float checkpointActivationOffset = 1.5f;

    [Tooltip("Posisi respawn dari awal River environment yang dicapai.")]
    [SerializeField, Min(0.5f)] private float checkpointSpawnOffset = 6f;

    [Tooltip("Offset horizontal dari titik tengah sungai. 0 = tengah sungai.")]
    [SerializeField] private float checkpointXOffset = 0f;

    [Header("RESPAWN")]
    [SerializeField, Min(0f)] private float respawnDelay = 0.8f; // Jeda 0,8 detik sebelum kapal muncul lagi di checkpoint

    private int currentCheckpointIndex; // Indeks checkpoint saat ini (0 = Env 1, 1 = Env 2, 2 = Env 3)
    private Vector3 checkpointPosition; // Koordinat posisi respawn tersimpan
    private Quaternion checkpointRotation;
    private float checkpointClarity;    // Nilai kejernihan air tersimpan saat masuk checkpoint (minimal 1%)
    private Transform checkpointSegment;

    private bool isInitialized;
    private Coroutine respawnRoutine;

    public int CurrentCheckpointIndex => currentCheckpointIndex;
    public int CurrentEnvironmentNumber => currentCheckpointIndex + 1;
    public bool IsRespawning => respawnRoutine != null;
    public bool IsInitialized => isInitialized;
    public Vector3 CheckpointPosition => checkpointPosition;

    /// <summary>
    /// Memulai ulang percobaan dari checkpoint terakhir yang tersimpan.
    /// Digunakan oleh tombol Retry pada Game Over.
    /// </summary>
    public bool RetryFromCheckpoint()
    {
        if (!isInitialized || boat == null)
        {
            Debug.LogWarning(
                "EnvironmentCheckpointManager: Checkpoint belum siap. Retry checkpoint dibatalkan.",
                this
            );
            return false;
        }

        if (respawnRoutine != null)
            return true;

        respawnRoutine = StartCoroutine(
            RespawnRoutine("Pemain memilih Retry dari checkpoint.")
        );

        return true;
    }

    private IEnumerator Start()
    {
        ResolveReferences();

        if (!ValidateReferences())
        {
            enabled = false;
            yield break;
        }

        // EnvironmentLooper menyusun segment di Start().
        // Tunggu satu frame agar posisi dan bounds River sudah final.
        yield return null;

        InitializeFirstCheckpoint();
    }

    private void ResolveReferences()
    {
        if (environmentLooper == null)
            environmentLooper = FindFirstObjectByType<EnvironmentLooper>();

        if (boat == null && environmentLooper != null)
            boat = environmentLooper.boat;

        if (boatMovement == null && boat != null)
            boatMovement = boat.GetComponent<BoatMovement>();

        if (boatHealth == null && boat != null)
            boatHealth = boat.GetComponent<BoatHealth>();

        if (claritySystem == null)
            claritySystem = FindFirstObjectByType<RiverClarityUI>();
    }

    private bool ValidateReferences()
    {
        if (environmentLooper == null)
        {
            Debug.LogError(
                "EnvironmentCheckpointManager: EnvironmentLooper tidak ditemukan.",
                this
            );
            return false;
        }

        if (boat == null || boatMovement == null || boatHealth == null)
        {
            Debug.LogError(
                "EnvironmentCheckpointManager: Referensi Boat, BoatMovement, atau BoatHealth belum lengkap.",
                this
            );
            return false;
        }

        if (claritySystem == null)
        {
            Debug.LogError(
                "EnvironmentCheckpointManager: RiverClarityUI tidak ditemukan.",
                this
            );
            return false;
        }

        if (environmentLooper.segments == null ||
            environmentLooper.segments.Length < 3)
        {
            Debug.LogError(
                "EnvironmentCheckpointManager: Diperlukan minimal 3 segment Environment.",
                this
            );
            return false;
        }

        for (int i = 0; i < 3; i++)
        {
            if (environmentLooper.segments[i] == null)
            {
                Debug.LogError(
                    "EnvironmentCheckpointManager: Segment pada index " + i + " belum diisi.",
                    this
                );
                return false;
            }

            if (FindRiverRenderer(environmentLooper.segments[i]) == null)
            {
                Debug.LogError(
                    "EnvironmentCheckpointManager: Renderer River tidak ditemukan pada " +
                    environmentLooper.segments[i].name,
                    this
                );
                return false;
            }
        }

        return true;
    }

    private void InitializeFirstCheckpoint()
    {
        currentCheckpointIndex = 0;
        checkpointSegment = environmentLooper.segments[0];

        // Checkpoint 1 menggunakan posisi awal kapal di scene.
        checkpointPosition = boat.position;
        checkpointRotation = boat.rotation;
        // Jangan menyimpan 0%, karena nilai itu langsung memicu kegagalan lagi
        // saat kapal respawn. Nilai checkpoint minimal 1%.
        checkpointClarity = Mathf.Max(1f, claritySystem.CurrentClarity);

        isInitialized = true;

        Debug.Log(
            "CHECKPOINT 1 AKTIF | Environment 01 | Posisi: " +
            checkpointPosition
        );
    }

    private void Update()
    {
        if (!isInitialized || IsRespawning || boat == null)
            return;

        // Checkpoint hanya bergerak maju. Tidak akan mundur meskipun
        // pemain menekan S atau kapal terdorong ke belakang.
        while (currentCheckpointIndex < 2)
        {
            int nextIndex = currentCheckpointIndex + 1;
            Transform nextSegment = environmentLooper.segments[nextIndex];

            Renderer riverRenderer = FindRiverRenderer(nextSegment);

            if (riverRenderer == null)
                return;

            float activationZ =
                riverRenderer.bounds.min.z + checkpointActivationOffset;

            if (boat.position.z < activationZ)
                break;

            ActivateCheckpoint(nextIndex, nextSegment, riverRenderer);
        }
    }

    private void ActivateCheckpoint(
        int index,
        Transform segment,
        Renderer riverRenderer)
    {
        Bounds riverBounds = riverRenderer.bounds;

        float safeSpawnOffset = Mathf.Clamp(
            checkpointSpawnOffset,
            0.5f,
            Mathf.Max(0.5f, riverBounds.size.z - 1f)
        );

        float spawnZ = Mathf.Min(
            riverBounds.min.z + safeSpawnOffset,
            riverBounds.max.z - 0.5f
        );

        // Simpan jalur horizontal kapal saat memasuki environment.
        // Ini menghindari respawn mendadak ke tengah sungai yang mungkin sedang
        // ditempati obstacle atau bukan bagian dari jalur aman.
        float spawnX = boat.position.x + checkpointXOffset;

        checkpointPosition = new Vector3(
            spawnX,
            boat.position.y,
            spawnZ
        );

        checkpointRotation = boat.rotation;
        // Jangan menyimpan 0%, karena nilai itu langsung memicu kegagalan lagi
        // saat kapal respawn. Nilai checkpoint minimal 1%.
        checkpointClarity = Mathf.Max(1f, claritySystem.CurrentClarity);
        checkpointSegment = segment;
        currentCheckpointIndex = index;

        Debug.Log(
            "CHECKPOINT " + (index + 1) +
            " AKTIF | " + segment.name +
            " | Posisi respawn: " + checkpointPosition +
            " | Clarity tersimpan: " + checkpointClarity.ToString("0") + "%"
        );
    }

    /// <summary>
    /// Dipanggil RiverFinishController ketika HP atau clarity mencapai nol.
    /// Mengembalikan true jika proses respawn berhasil dimulai atau sedang berjalan.
    /// </summary>
    public bool TryRespawnFromFailure(string reason)
    {
        if (!isInitialized)
            return false;

        if (respawnRoutine != null)
            return true;

        respawnRoutine = StartCoroutine(RespawnRoutine(reason));
        return true;
    }

    private IEnumerator RespawnRoutine(string reason)
    {
        Debug.LogWarning(
            "PLAYER GAGAL: " + reason +
            " | Respawn ke Checkpoint " + (currentCheckpointIndex + 1)
        );

        if (boatMovement != null)
        {
            boatMovement.SetSlowMotion(false);
            boatMovement.enabled = false;
        }

        BoatTrashCollector trashCollector =
            boat.GetComponent<BoatTrashCollector>();

        if (trashCollector != null)
        {
            trashCollector.CancelClassificationForRespawn();
            trashCollector.enabled = false;
        }

        Rigidbody boatRb = boat.GetComponent<Rigidbody>();

        Collider[] boatColliders =
            boat.GetComponentsInChildren<Collider>(true);

        bool[] colliderStates = new bool[boatColliders.Length];

        for (int i = 0; i < boatColliders.Length; i++)
        {
            colliderStates[i] = boatColliders[i].enabled;
            boatColliders[i].enabled = false;
        }

        if (boatRb != null)
        {
#if UNITY_6000_0_OR_NEWER
            boatRb.linearVelocity = Vector3.zero;
#else
            boatRb.velocity = Vector3.zero;
#endif
            boatRb.angularVelocity = Vector3.zero;
            boatRb.isKinematic = true;
        }

        yield return new WaitForSecondsRealtime(respawnDelay);

        boat.SetPositionAndRotation(
            checkpointPosition,
            checkpointRotation
        );

        Physics.SyncTransforms();

        if (boatRb != null)
        {
            boatRb.position = checkpointPosition;
            boatRb.rotation = checkpointRotation;
            boatRb.isKinematic = false;
        }

        if (boatMovement != null)
        {
            boatMovement.ResetMovementForCheckpoint();
            boatMovement.enabled = true;
        }

        if (boatHealth != null)
            boatHealth.RestoreToMaxHealth();

        if (claritySystem != null)
            claritySystem.RestoreClarity(checkpointClarity);

        if (checkpointSegment != null)
        {
            MovingObstacle[] obstacles =
                checkpointSegment.GetComponentsInChildren<MovingObstacle>(true);

            foreach (MovingObstacle obstacle in obstacles)
                obstacle.ResetObstacle();
        }

        for (int i = 0; i < boatColliders.Length; i++)
        {
            if (boatColliders[i] != null)
                boatColliders[i].enabled = colliderStates[i];
        }

        // StopBoat() pada RiverFinishController menonaktifkan collector.
        // Aktifkan kembali agar fitur mengambil dan mengklasifikasi sampah berjalan.
        if (trashCollector != null)
            trashCollector.enabled = true;

        Debug.Log(
            "RESPAWN BERHASIL | Checkpoint " +
            (currentCheckpointIndex + 1) +
            " | Environment " + CurrentEnvironmentNumber
        );

        yield return new WaitForFixedUpdate();

        respawnRoutine = null;
    }

    private Renderer FindRiverRenderer(Transform segment)
    {
        if (segment == null)
            return null;

        Transform[] allChildren =
            segment.GetComponentsInChildren<Transform>(true);

        foreach (Transform child in allChildren)
        {
            if (!string.Equals(
                child.name,
                "River",
                System.StringComparison.OrdinalIgnoreCase))
                continue;

            Renderer renderer = child.GetComponent<Renderer>();

            if (renderer == null)
                renderer = child.GetComponentInChildren<Renderer>(true);

            if (renderer != null)
                return renderer;
        }

        return null;
    }
}

































// =========================================================================
// CONTEKAN CEPAT: EnvironmentCheckpointManager.cs (SISTEM CHECKPOINT & RESPAWN - MILIK TEMAN)
// =========================================================================
// Tugasnya: menyimpan titik aman di awal Env 01, 02, 03 dan mengembalikan kapal ke sana saat Retry/Gagal.
//
// Ringkasan isi:
// - Update()              : Memantau posisi Z kapal -> jika masuk Env 2 atau 3, simpan posisi & kejernihan baru.
// - RetryFromCheckpoint() : Dipanggil tombol RETRY (dari Pause / Game Over) untuk mulai ulang dari checkpoint terakhir.
// - RespawnRoutine()      : Urutan respawn:
//   1) Matikan gerak & klasifikasi kapal -> jeda 0,8 detik -> pindahkan kapal ke checkpointPosition.
//   2) Panggil boatHealth.RestoreToMaxHealth() (script milikmu) agar HP penuh lagi.
//   3) Panggil claritySystem.RestoreClarity() agar kejernihan air kembali seperti saat masuk checkpoint.
//   4) Panggil obstacle.ResetObstacle() (script milikmu) agar semua kayu di segmen itu balik ke posisi awal.
//
// Cara Live-Edit cepat:
// - Ubah lama jeda respawn: ubah Respawn Delay (detik) di Inspector.
