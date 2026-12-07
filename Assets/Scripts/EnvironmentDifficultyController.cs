using System.Collections;
using UnityEngine;

public class EnvironmentDifficultyController : MonoBehaviour
{
    [Header("REFERENSI")]
    [SerializeField] private EnvironmentLooper environmentLooper;
    [SerializeField] private BoatMovement boatMovement;

    [Header("AUTO FORWARD SPEED KAPAL")]
    [Tooltip("Multiplier kecepatan otomatis kapal saat Environment 02. 1.2 = 20% lebih cepat.")]
    [SerializeField, Min(0.01f)]
    private float environment2BoatSpeedMultiplier = 1.2f; // Stage 2: kapal 1.2x lebih cepat

    [Tooltip("Multiplier kecepatan otomatis kapal saat Environment 03. 1.4 = 40% lebih cepat.")]
    [SerializeField, Min(0.01f)]
    private float environment3BoatSpeedMultiplier = 1.4f; // Stage 3: kapal 1.4x lebih cepat

    [Header("KESULITAN TAMBAHAN")]
    [Tooltip("Multiplier arus/sampah pada Environment 02. Isi 1 jika tidak ingin mempercepat arus.")]
    [SerializeField, Min(0.01f)]
    private float environment2RiverSpeedMultiplier = 1.8f; // Stage 2: arus sampah 1.8x lebih cepat

    [Tooltip("Multiplier gerakan kayu/obstacle pada Environment 03. Isi 1 jika tidak ingin mempercepat obstacle.")]
    [SerializeField, Min(0.01f)]
    private float environment3ObstacleSpeedMultiplier = 1.7f; // Stage 3: kayu gerak 1.7x lebih cepat

    private int lastActiveSegmentIndex = -1;

    private IEnumerator Start()
    {
        if (environmentLooper == null)
            environmentLooper = FindFirstObjectByType<EnvironmentLooper>();

        if (environmentLooper == null)
        {
            Debug.LogError(
                "EnvironmentDifficultyController: EnvironmentLooper tidak ditemukan.",
                this
            );
            enabled = false;
            yield break;
        }

        if (boatMovement == null && environmentLooper.boat != null)
            boatMovement = environmentLooper.boat.GetComponent<BoatMovement>();

        if (boatMovement == null)
            boatMovement = FindFirstObjectByType<BoatMovement>();

        if (boatMovement == null)
        {
            Debug.LogError(
                "EnvironmentDifficultyController: BoatMovement tidak ditemukan.",
                this
            );
            enabled = false;
            yield break;
        }

        if (environmentLooper.segments == null ||
            environmentLooper.segments.Length < 3)
        {
            Debug.LogError(
                "EnvironmentDifficultyController: Pastikan EnvironmentLooper memiliki minimal 3 segment dan urutannya 01, 02, 03.",
                this
            );
            enabled = false;
            yield break;
        }

        // EnvironmentLooper memiliki execution order -100 dan
        // NaturalRiverObstacles memiliki execution order -50.
        // Tunggu satu frame agar semua segment dan obstacle selesai dibuat.
        yield return null;

        ApplyRiverAndObstacleDifficulty();
        UpdateBoatSpeedByCurrentEnvironment(true);
    }

    private void Update()
    {
        if (environmentLooper == null || boatMovement == null)
            return;

        UpdateBoatSpeedByCurrentEnvironment(false);
    }

    private void UpdateBoatSpeedByCurrentEnvironment(bool forceUpdate)
    {
        int activeIndex = GetActiveSegmentIndex();

        if (!forceUpdate && activeIndex == lastActiveSegmentIndex)
            return;

        float multiplier = GetBoatSpeedMultiplier(activeIndex);

        boatMovement.SetEnvironmentForwardSpeedMultiplier(multiplier);

        lastActiveSegmentIndex = activeIndex;

        Debug.Log(
            "Environment " + (activeIndex + 1) +
            " aktif | Auto Forward Speed: " +
            boatMovement.autoForwardSpeed.ToString("0.00") +
            " x " + multiplier.ToString("0.00") +
            " = " + boatMovement.CurrentAutoForwardSpeed.ToString("0.00")
        );
    }

    private int GetActiveSegmentIndex()
    {
        Transform[] segments = environmentLooper.segments;

        Transform boatTransform = environmentLooper.boat != null
            ? environmentLooper.boat
            : boatMovement.transform;

        float boatZ = boatTransform.position.z;

        // Segments pada EnvironmentLooper harus berurutan:
        // index 0 = Environment 01
        // index 1 = Environment 02
        // index 2 = Environment 03
        //
        // Posisi root segment adalah titik tengah panjang segment.
        // Karena itu batas perpindahan dihitung dari titik tengah
        // antara posisi root dua segment yang bersebelahan.
        for (int i = 0; i < segments.Length - 1; i++)
        {
            if (segments[i] == null || segments[i + 1] == null)
                continue;

            float transitionBoundary =
                (segments[i].position.z + segments[i + 1].position.z) * 0.5f;

            if (boatZ < transitionBoundary)
                return i;
        }

        return segments.Length - 1;
    }

    private float GetBoatSpeedMultiplier(int segmentIndex)
    {
        if (segmentIndex <= 0)
            return 1f;

        if (segmentIndex == 1)
            return environment2BoatSpeedMultiplier;

        return environment3BoatSpeedMultiplier;
    }

    private void ApplyRiverAndObstacleDifficulty()
    {
        Transform[] segments = environmentLooper.segments;

        for (int i = 0; i < segments.Length; i++)
        {
            Transform segment = segments[i];

            if (segment == null)
                continue;

            float riverMultiplier = i == 1
                ? environment2RiverSpeedMultiplier
                : 1f;

            float obstacleMultiplier = i == 2
                ? environment3ObstacleSpeedMultiplier
                : 1f;

            TrashFlowMovement[] riverFlows =
                segment.GetComponentsInChildren<TrashFlowMovement>(true);

            foreach (TrashFlowMovement flow in riverFlows)
                flow.SetEnvironmentSpeedMultiplier(riverMultiplier);

            MovingObstacle[] obstacles =
                segment.GetComponentsInChildren<MovingObstacle>(true);

            foreach (MovingObstacle obstacle in obstacles)
                obstacle.SetEnvironmentSpeedMultiplier(obstacleMultiplier);
        }

        Debug.Log(
            "Environment difficulty diterapkan: " +
            "E2 river x" + environment2RiverSpeedMultiplier.ToString("0.00") +
            ", E3 obstacle x" + environment3ObstacleSpeedMultiplier.ToString("0.00")
        );
    }
}


























// =========================================================================
// CONTEKAN CEPAT: EnvironmentDifficultyController.cs (PENGATUR KESULITAN STAGE - MILIK TEMAN)
// =========================================================================
// Tugasnya: bikin permainan makin menantang saat kapal masuk Stage 2 dan Stage 3.
//
// Ringkasan isi:
// - Start()                            : Tunggu 1 frame sampai semua segmen & obstacle siap, lalu setel pengali arus & kayu.
// - Update()                           : Cek kapal sedang di segmen 1, 2, atau 3 -> ubah kecepatan maju kapal otomatis.
// - ApplyRiverAndObstacleDifficulty()  : Mempercepat TrashFlowMovement di Env 2 (1.8x) dan MovingObstacle di Env 3 (1.7x).
//
// Cara Live-Edit cepat:
// - Ubah tingkat kesulitan tiap stage: cukup ubah 4 angka multiplier di Inspector (1.0 = normal, 2.0 = 2x lipat).
