using System.Collections.Generic;
using UnityEngine;

public class TreeSpawner : MonoBehaviour
{
    [Header("GROUND GROUP")]
    [SerializeField] private Transform groundGroup;
    [SerializeField] private bool isLeftSide = true;

    [Header("BANK EXCLUSION")]
    [Tooltip("Optional. Leave empty to find LeftBank/RightBank automatically in the same EnvironmentSegment.")]
    [SerializeField] private Collider bankColliderToExclude;
    [SerializeField] private float bankExclusionPadding = 1.25f;

    [Header("TREE PREFABS")]
    [SerializeField] private GameObject[] treePrefabs;

    [Header("TREE COUNT")]
    [SerializeField] private int spawnCount = 100;

    [Header("SPAWN BOUNDARIES")]
    [SerializeField] private float riverSidePadding = 5f;
    [SerializeField] private float outerEdgePadding = 2f;
    [SerializeField] private float endPadding = 2f;

    [Header("GROUND RAYCAST")]
    [SerializeField] private float raycastStartHeight = 50f;
    [SerializeField] private float raycastDistance = 300f;
    [SerializeField] private float groundOffset = 0.03f;
    [SerializeField] private float maxSlopeAngle = 45f;

    [Header("TREE SPACING")]
    [SerializeField] private float minDistance = 4f;
    [SerializeField] private int maxAttemptsPerTree = 80;

    [Header("TREE VARIATION")]
    [SerializeField] private Vector2 randomScale = new Vector2(0.85f, 1.15f);
    [SerializeField] private int randomSeed = 0;

    private readonly List<Vector3> spawnedPositions = new List<Vector3>();
    private Transform generatedRoot;
    private bool hasSpawned;

    private void Start()
    {
        SpawnTrees();
    }

    public void SpawnTrees()
    {
        if (hasSpawned)
            return;

        if (groundGroup == null)
        {
            Debug.LogError("TreeSpawner: Ground Group belum diisi.", this);
            return;
        }

        if (treePrefabs == null || treePrefabs.Length == 0)
        {
            Debug.LogWarning("TreeSpawner: Prefab pohon belum diisi!", this);
            return;
        }

        Collider[] groundColliders = GetGroundColliders(groundGroup);
        if (groundColliders.Length == 0)
        {
            Debug.LogError("TreeSpawner: Tidak menemukan Collider aktif di dalam " + groundGroup.name, this);
            return;
        }

        Bounds groundBounds = GetCombinedBounds(groundColliders);

        Collider excludedBank = bankColliderToExclude != null
            ? bankColliderToExclude
            : FindBankCollider();

        if (excludedBank != null)
        {
            Debug.Log("TreeSpawner " + name + ": area " +
                      (isLeftSide ? "kiri" : "kanan") +
                      " mengecualikan " + excludedBank.name +
                      " dengan padding " + bankExclusionPadding + ".", this);
        }
        else
        {
            Debug.LogWarning("TreeSpawner " + name +
                ": LeftBank/RightBank tidak ditemukan otomatis. " +
                "Pastikan Ground Group hanya berisi LPW Ground.", this);
        }

        float minX;
        float maxX;

        // Sungai berada di sisi X maksimum untuk kiri,
        // dan di sisi X minimum untuk kanan.
        if (isLeftSide)
        {
            minX = groundBounds.min.x + outerEdgePadding;
            maxX = groundBounds.max.x - riverSidePadding;
        }
        else
        {
            minX = groundBounds.min.x + riverSidePadding;
            maxX = groundBounds.max.x - outerEdgePadding;
        }

        float minZ = groundBounds.min.z + endPadding;
        float maxZ = groundBounds.max.z - endPadding;

        if (minX >= maxX || minZ >= maxZ)
        {
            Debug.LogError("TreeSpawner: Batas spawn terlalu sempit. Periksa padding dan ukuran " + groundGroup.name, this);
            return;
        }

        EnsureGeneratedRoot();
        ClearGeneratedTrees();
        spawnedPositions.Clear();
        Physics.SyncTransforms();

        if (randomSeed != 0)
            Random.InitState(randomSeed);

        int spawnedCount = 0;
        int attempts = 0;
        int rejectedBank = 0;
        int rejectedSlope = 0;
        int maxAttempts = Mathf.Max(1, spawnCount * maxAttemptsPerTree);

        while (spawnedCount < spawnCount && attempts < maxAttempts)
        {
            attempts++;

            float x = Random.Range(minX, maxX);
            float z = Random.Range(minZ, maxZ);

            if (!TryGetGroundPoint(groundColliders, groundBounds, x, z, out RaycastHit hit))
                continue;

            if (Vector3.Angle(hit.normal, Vector3.up) > maxSlopeAngle)
            {
                rejectedSlope++;
                continue;
            }

            // Tolak titik yang berada di atas collider landbank abu-abu.
            if (IsInsideBankArea(excludedBank, hit.point))
            {
                rejectedBank++;
                continue;
            }

            Vector3 position = hit.point + Vector3.up * groundOffset;

            bool tooClose = false;
            float minDistanceSqr = minDistance * minDistance;

            foreach (Vector3 existing in spawnedPositions)
            {
                Vector2 currentXZ = new Vector2(position.x, position.z);
                Vector2 existingXZ = new Vector2(existing.x, existing.z);

                if ((currentXZ - existingXZ).sqrMagnitude < minDistanceSqr)
                {
                    tooClose = true;
                    break;
                }
            }

            if (tooClose)
                continue;

            GameObject prefab = treePrefabs[Random.Range(0, treePrefabs.Length)];
            if (prefab == null)
                continue;

            Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            GameObject tree = Instantiate(prefab, position, rotation, generatedRoot);
            tree.name = prefab.name + "_Spawned";

            float scale = Random.Range(
                Mathf.Min(randomScale.x, randomScale.y),
                Mathf.Max(randomScale.x, randomScale.y)
            );
            tree.transform.localScale = prefab.transform.localScale * scale;

            // Sejajarkan bagian terbawah renderer/pohon ke titik tanah.
            // Ini mengoreksi prefab yang pivot-nya berada di tengah atau di bawah akar.
            AlignTreeBottom(tree, position.y);

            spawnedPositions.Add(position);
            spawnedCount++;
        }

        hasSpawned = true;

        Debug.Log(
            "TreeSpawner " + name + ": spawn " + spawnedCount +
            "/" + spawnCount + " pohon di " + groundGroup.name +
            ". Collider ground=" + groundColliders.Length +
            ", ditolak di bank=" + rejectedBank +
            ", ditolak karena slope=" + rejectedSlope + ".",
            this
        );
    }

    private Collider FindBankCollider()
    {
        string bankName = isLeftSide ? "LeftBank" : "RightBank";
        Transform current = groundGroup != null ? groundGroup.parent : null;

        // Cari bank sebagai sibling di EnvironmentSegment yang sama.
        while (current != null)
        {
            Transform bank = current.Find(bankName);
            if (bank != null)
            {
                Collider bankCollider = bank.GetComponent<Collider>();
                if (bankCollider == null)
                    bankCollider = bank.GetComponentInChildren<Collider>(true);
                if (bankCollider != null)
                    return bankCollider;
            }
            current = current.parent;
        }

        return null;
    }

    private bool IsInsideBankArea(Collider bank, Vector3 point)
    {
        if (bank == null)
            return false;

        Bounds bounds = bank.bounds;
        bounds.Expand(new Vector3(
            bankExclusionPadding * 2f,
            0f,
            bankExclusionPadding * 2f
        ));

        // Hanya periksa XZ. Ketinggian collider bank tidak relevan.
        Vector3 testPoint = new Vector3(
            point.x,
            bounds.center.y,
            point.z
        );

        return bounds.Contains(testPoint);
    }

    private void AlignTreeBottom(GameObject tree, float groundY)
    {
        Renderer[] renderers = tree.GetComponentsInChildren<Renderer>(true);
        bool found = false;
        Bounds combined = new Bounds();

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled)
                continue;

            if (!found)
            {
                combined = renderer.bounds;
                found = true;
            }
            else
            {
                combined.Encapsulate(renderer.bounds);
            }
        }

        if (!found)
            return;

        float correction = groundY - combined.min.y;
        tree.transform.position += Vector3.up * correction;
    }

    private Collider[] GetGroundColliders(Transform group)
    {
        Collider[] all = group.GetComponentsInChildren<Collider>(true);
        List<Collider> valid = new List<Collider>();

        foreach (Collider col in all)
        {
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy)
                continue;

            valid.Add(col);
        }

        return valid.ToArray();
    }

    private Bounds GetCombinedBounds(Collider[] colliders)
    {
        Bounds bounds = colliders[0].bounds;

        for (int i = 1; i < colliders.Length; i++)
            bounds.Encapsulate(colliders[i].bounds);

        return bounds;
    }

    private bool TryGetGroundPoint(
        Collider[] groundColliders,
        Bounds groundBounds,
        float x,
        float z,
        out RaycastHit bestHit)
    {
        bestHit = new RaycastHit();

        Vector3 origin = new Vector3(
            x,
            groundBounds.max.y + raycastStartHeight,
            z
        );

        Ray ray = new Ray(origin, Vector3.down);
        float nearestDistance = float.MaxValue;
        bool found = false;

        foreach (Collider col in groundColliders)
        {
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy)
                continue;

            if (!col.Raycast(ray, out RaycastHit hit, raycastDistance))
                continue;

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                bestHit = hit;
                found = true;
            }
        }

        return found;
    }

    private void EnsureGeneratedRoot()
    {
        if (generatedRoot != null)
            return;

        Transform existing = transform.Find("GeneratedTreesRuntime");
        if (existing != null)
        {
            generatedRoot = existing;
            return;
        }

        GameObject root = new GameObject("GeneratedTreesRuntime");
        generatedRoot = root.transform;
        generatedRoot.SetParent(transform, false);
        generatedRoot.localPosition = Vector3.zero;
        generatedRoot.localRotation = Quaternion.identity;
        generatedRoot.localScale = Vector3.one;
    }

    private void ClearGeneratedTrees()
    {
        if (generatedRoot == null)
            return;

        for (int i = generatedRoot.childCount - 1; i >= 0; i--)
            Destroy(generatedRoot.GetChild(i).gameObject);
    }
}


// =========================================================================
// CONTEKAN CEPAT: TreeSpawner.cs (PENYEBAR POHON HUTAN ENV 01 - MILIK TEMAN)
// =========================================================================
// Tugasnya: menanam pohon secara acak di daratan kiri/kanan sungai (Environment 01)
// menggunakan Raycast ke tanah biar pohon menempel pas di permukaan dan tidak masuk area tebing/sungai.
//
// Cara Live-Edit cepat (langsung di Inspector):
// - Perbanyak / kurangi pohon : ubah Spawn Count (default 100).
// - Atur jarak antar pohon    : ubah Min Distance (default 4).
// - Atur jarak dari sungai    : ubah River Side Padding (default 5).
// - Ubah pola acak            : ubah Random Seed.
