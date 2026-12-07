using System.Collections.Generic;
using UnityEngine;

public class TrashSpawner : MonoBehaviour
{
    [Header("Prefab Sampah")]
    [SerializeField] private TrashItem[] trashPrefabs; // Daftar prefab sampah yang akan di-spawn acak

    [Header("Jumlah Sampah")]
    [SerializeField] private int spawnCount = 25; // Jumlah sampah yang dimunculkan per segmen

    [Header("Area Spawn")]
    [SerializeField] private Vector2 spawnAreaSize =
        new Vector2(16f, 180f); // Lebar (X) & panjang (Z) area penyebaran sampah

    [Tooltip("Offset dari permukaan River. Gunakan 0 untuk tepat di permukaan air.")]
    [SerializeField] private float spawnHeight = 0f; // Ketinggian tambahan dari permukaan air

    [Tooltip("Isi jika nama objek air bukan 'River'. Jika kosong, script mencari child 'River' pada parent segment.")]
    [SerializeField] private Transform riverSurface;

    [Header("Jarak Antar Sampah")]
    [SerializeField] private float minDistance = 3f;         // Jarak minimal antar 2 sampah biar tidak menumpuk
    [SerializeField] private int maxAttemptsPerTrash = 30;   // Maksimal percobaan cari posisi kosong per sampah

    private readonly List<Vector3> spawnedPositions =
        new List<Vector3>();

    private float cachedWaterY;
    private bool hasWaterSurface;

    private void Start()
    {
        ResolveRiverSurface();
        SpawnTrash();
    }

    private void ResolveRiverSurface()
    {
        if (riverSurface == null && transform.parent != null)
        {
            // Dalam scene, River dan TrashSpawner merupakan child
            // dari EnvironmentSegment yang sama.
            riverSurface = transform.parent.Find("River");
        }

        if (riverSurface == null)
        {
            Debug.LogWarning(
                "TrashSpawner: Objek River tidak ditemukan. " +
                "Spawn memakai posisi Y TrashSpawner sebagai fallback.",
                this
            );

            cachedWaterY = transform.position.y;
            hasWaterSurface = false;
            return;
        }

        Renderer[] renderers =
            riverSurface.GetComponentsInChildren<Renderer>(true);

        bool foundRenderer = false;
        Bounds waterBounds = new Bounds();

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled)
                continue;

            if (!foundRenderer)
            {
                waterBounds = renderer.bounds;
                foundRenderer = true;
            }
            else
            {
                waterBounds.Encapsulate(renderer.bounds);
            }
        }

        if (foundRenderer)
        {
            // River pada scene menggunakan permukaan plane.
            // max.y adalah sisi atas permukaan air.
            cachedWaterY = waterBounds.max.y;
            hasWaterSurface = true;
        }
        else
        {
            Collider[] colliders =
                riverSurface.GetComponentsInChildren<Collider>(true);

            bool foundCollider = false;
            Bounds colliderBounds = new Bounds();

            foreach (Collider col in colliders)
            {
                if (col == null || !col.enabled)
                    continue;

                if (!foundCollider)
                {
                    colliderBounds = col.bounds;
                    foundCollider = true;
                }
                else
                {
                    colliderBounds.Encapsulate(col.bounds);
                }
            }

            if (foundCollider)
            {
                cachedWaterY = colliderBounds.max.y;
                hasWaterSurface = true;
            }
            else
            {
                cachedWaterY = riverSurface.position.y;
                hasWaterSurface = true;
            }
        }

        Debug.Log(
            "TrashSpawner: Permukaan River '" + riverSurface.name +
            "' terdeteksi pada Y=" + cachedWaterY.ToString("F3") +
            ". Offset sampah=" + spawnHeight.ToString("F3"),
            this
        );
    }

    public void SpawnTrash()
    {
        if (trashPrefabs == null || trashPrefabs.Length == 0)
        {
            Debug.LogWarning(
                "TrashSpawner: Belum ada prefab sampah!",
                this
            );
            return;
        }

        if (!hasWaterSurface)
            ResolveRiverSurface();

        spawnedPositions.Clear();
        Physics.SyncTransforms();

        int spawnedCount = 0;
        int attempts = 0;
        int maxAttempts = spawnCount * maxAttemptsPerTrash;

        float targetWaterY = cachedWaterY + spawnHeight;

        while (spawnedCount < spawnCount && attempts < maxAttempts)
        {
            attempts++;

            TrashItem prefab = trashPrefabs[
                Random.Range(0, trashPrefabs.Length)
            ];

            if (prefab == null)
                continue;

            Vector3 randomPosition = new Vector3(
                transform.position.x + Random.Range(
                    -spawnAreaSize.x / 2f,
                    spawnAreaSize.x / 2f
                ),
                targetWaterY,
                transform.position.z + Random.Range(
                    -spawnAreaSize.y / 2f,
                    spawnAreaSize.y / 2f
                )
            );

            bool tooClose = false;

            foreach (Vector3 existingPosition in spawnedPositions)
            {
                Vector2 currentXZ = new Vector2(
                    randomPosition.x,
                    randomPosition.z
                );

                Vector2 existingXZ = new Vector2(
                    existingPosition.x,
                    existingPosition.z
                );

                if ((currentXZ - existingXZ).sqrMagnitude <
                    minDistance * minDistance)
                {
                    tooClose = true;
                    break;
                }
            }

            if (tooClose || IsBlockedByObstacle(randomPosition))
                continue;

            Quaternion randomRotation = Quaternion.Euler(
                0f,
                Random.Range(0f, 360f),
                0f
            );

            TrashItem instance = Instantiate(
                prefab,
                randomPosition,
                randomRotation,
                transform
            );

            // Prefab bisa memiliki pivot yang tidak berada di tengah mesh.
            // Sejajarkan pusat visual mesh dengan permukaan air agar
            // model tidak muncul melayang karena offset pivot prefab.
            AlignVisualCenterToWater(instance.gameObject, targetWaterY);

            spawnedPositions.Add(instance.transform.position);
            spawnedCount++;
        }

        Physics.SyncTransforms();

        Debug.Log(
            "TrashSpawner: Berhasil spawn " + spawnedCount +
            " dari " + spawnCount + " sampah. Target permukaan air Y=" +
            targetWaterY.ToString("F3"),
            this
        );
    }

    private void AlignVisualCenterToWater(
        GameObject trashObject,
        float targetWaterY
    )
    {
        Renderer[] renderers =
            trashObject.GetComponentsInChildren<Renderer>(true);

        bool foundRenderer = false;
        Bounds visualBounds = new Bounds();

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled)
                continue;

            if (!foundRenderer)
            {
                visualBounds = renderer.bounds;
                foundRenderer = true;
            }
            else
            {
                visualBounds.Encapsulate(renderer.bounds);
            }
        }

        if (!foundRenderer)
            return;

        float correctionY = targetWaterY - visualBounds.center.y;
        trashObject.transform.position += Vector3.up * correctionY;
    }

    private static bool IsBlockedByObstacle(Vector3 position)
    {
        Collider[] hits = Physics.OverlapSphere(position, 1.4f);

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] != null && hits[i].CompareTag("Obstacle"))
                return true;
        }

        return false;
    }
}

// =========================================================================
// CONTEKAN CEPAT: TrashSpawner.cs (PENYEBAR SAMPAH DI SUNGAI - MILIK TEMAN)
// =========================================================================
// Nempel di: Objek TrashSpawner di dalam tiap EnvironmentSegment.
//
// Ringkasan isi:
// - ResolveRiverSurface()     : Deteksi otomatis tinggi permukaan air (River) agar sampah pas di air.
// - SpawnTrash()              : Munculkan sampah acak sebanyak spawnCount, cek jarak minimal (minDistance)
//                               dan cek IsBlockedByObstacle() supaya sampah tidak muncul di dalam batu/kayu.
// - AlignVisualCenterToWater(): Ratakan tengah model 3D sampah dengan air biar tidak melayang.
//
// Cara Live-Edit cepat:
// - Tambah / kurangi jumlah sampah: ubah Spawn Count di Inspector TrashSpawner.
// - Atur kerapatan sampah         : ubah Min Distance di Inspector TrashSpawner.
