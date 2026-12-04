
using System.Collections.Generic;
using UnityEngine;

public class TreeSpawner : MonoBehaviour
{
    [Header("GROUND GROUP")]
    [SerializeField] private Transform groundGroup;

    [Header("PREFAB POHON")]
    [SerializeField] private GameObject[] treePrefabs;

    [Header("JUMLAH POHON")]
    [SerializeField] private int spawnCount = 100;

    [Header("BATAS AREA")]
    [SerializeField] private float edgePadding = 2f;

    [Header("RAYCAST TANAH")]
    [SerializeField] private float raycastStartHeight = 30f;
    [SerializeField] private float groundOffset = 0.02f;
    [SerializeField] private LayerMask groundLayer = ~0;

    [Header("JARAK ANTAR POHON")]
    [SerializeField] private float minDistance = 4f;
    [SerializeField] private int maxAttemptsPerTree = 40;

    [Header("VARIASI POHON")]
    [SerializeField] private Vector2 randomScale =
        new Vector2(0.85f, 1.15f);

    [SerializeField] private float maxSlopeAngle = 35f;

    private readonly List<Vector3> spawnedPositions =
        new List<Vector3>();

    private Transform spawnedRoot;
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
            Debug.LogError(
                "TreeSpawner: Ground Group belum diisi!",
                this
            );
            return;
        }

        if (treePrefabs == null || treePrefabs.Length == 0)
        {
            Debug.LogWarning(
                "TreeSpawner: Prefab pohon belum diisi!",
                this
            );
            return;
        }

        Bounds groundBounds;

        if (!TryGetGroundBounds(
            groundGroup,
            out groundBounds))
        {
            Debug.LogError(
                "TreeSpawner: Ground tidak memiliki Renderer atau Collider!",
                this
            );
            return;
        }

        Collider[] groundColliders =
            groundGroup.GetComponentsInChildren<Collider>(true);

        bool hasActiveCollider = false;

        foreach (Collider col in groundColliders)
        {
            if (col != null &&
                col.enabled &&
                col.gameObject.activeInHierarchy)
            {
                hasActiveCollider = true;
                break;
            }
        }

        if (!hasActiveCollider)
        {
            Debug.LogError(
                "TreeSpawner: Ground belum memiliki Collider aktif. " +
                "Tambahkan MeshCollider pada LPW Ground jika diperlukan.",
                this
            );
            return;
        }

        float minX = groundBounds.min.x + edgePadding;
        float maxX = groundBounds.max.x - edgePadding;

        float minZ = groundBounds.min.z + edgePadding;
        float maxZ = groundBounds.max.z - edgePadding;

        if (minX >= maxX || minZ >= maxZ)
        {
            Debug.LogError(
                "TreeSpawner: Area ground terlalu kecil!",
                this
            );
            return;
        }

        Physics.SyncTransforms();

        EnsureSpawnedRoot();
        ClearSpawnedTrees();

        spawnedPositions.Clear();

        int spawnedCount = 0;
        int attempts = 0;

        int maxAttempts =
            spawnCount * maxAttemptsPerTree;

        while (spawnedCount < spawnCount &&
               attempts < maxAttempts)
        {
            attempts++;

            GameObject prefab = treePrefabs[
                Random.Range(0, treePrefabs.Length)
            ];

            if (prefab == null)
                continue;

            float randomX = Random.Range(minX, maxX);
            float randomZ = Random.Range(minZ, maxZ);

            RaycastHit hit;

            if (!TryGetGroundPoint(
                randomX,
                randomZ,
                groundBounds,
                out hit))
            {
                continue;
            }

            Vector3 position =
                hit.point + hit.normal * groundOffset;

            bool tooClose = false;

            foreach (Vector3 existing in spawnedPositions)
            {
                float distanceSquared =
                    (position - existing).sqrMagnitude;

                if (distanceSquared <
                    minDistance * minDistance)
                {
                    tooClose = true;
                    break;
                }
            }

            if (tooClose)
                continue;

            Quaternion rotation = Quaternion.Euler(
                0f,
                Random.Range(0f, 360f),
                0f
            );

            GameObject tree = Instantiate(
                prefab,
                position,
                rotation,
                spawnedRoot
            );

            float scale = Random.Range(
                randomScale.x,
                randomScale.y
            );

            tree.transform.localScale *= scale;

            tree.name = prefab.name + "_Spawned";

            spawnedPositions.Add(position);
            spawnedCount++;
        }

        hasSpawned = true;

        Debug.Log(
            "TreeSpawner: Berhasil membuat " +
            spawnedCount + " dari " +
            spawnCount + " pohon di " +
            groundGroup.name,
            this
        );
    }

    private bool TryGetGroundBounds(
        Transform group,
        out Bounds bounds
    )
    {
        bounds = new Bounds();

        bool found = false;

        Renderer[] renderers =
            group.GetComponentsInChildren<Renderer>(true);

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null)
                continue;

            if (!found)
            {
                bounds = renderer.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(renderer.bounds);
            }
        }

        Collider[] colliders =
            group.GetComponentsInChildren<Collider>(true);

        foreach (Collider col in colliders)
        {
            if (col == null)
                continue;

            if (!found)
            {
                bounds = col.bounds;
                found = true;
            }
            else
            {
                bounds.Encapsulate(col.bounds);
            }
        }

        return found;
    }

    private bool TryGetGroundPoint(
        float x,
        float z,
        Bounds groundBounds,
        out RaycastHit bestHit
    )
    {
        bestHit = new RaycastHit();

        Vector3 rayOrigin = new Vector3(
            x,
            groundBounds.max.y + raycastStartHeight,
            z
        );

        float rayDistance =
            raycastStartHeight * 2f +
            groundBounds.size.y + 1f;

        RaycastHit[] hits = Physics.RaycastAll(
            rayOrigin,
            Vector3.down,
            rayDistance,
            groundLayer,
            QueryTriggerInteraction.Ignore
        );

        float nearestDistance = float.MaxValue;
        bool found = false;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
                continue;

            Transform hitTransform =
                hit.collider.transform;

            bool belongsToGround =
                hitTransform == groundGroup ||
                hitTransform.IsChildOf(groundGroup);

            if (!belongsToGround)
                continue;

            float slopeAngle = Vector3.Angle(
                hit.normal,
                Vector3.up
            );

            if (slopeAngle > maxSlopeAngle)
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

    private void EnsureSpawnedRoot()
    {
        if (spawnedRoot != null)
            return;

        Transform existing =
            transform.Find("SpawnedTreesRuntime");

        if (existing != null)
        {
            spawnedRoot = existing;
            return;
        }

        GameObject root =
            new GameObject("SpawnedTreesRuntime");

        spawnedRoot = root.transform;

        spawnedRoot.SetParent(transform, false);

        spawnedRoot.localPosition = Vector3.zero;
        spawnedRoot.localRotation = Quaternion.identity;
        spawnedRoot.localScale = Vector3.one;
    }

    private void ClearSpawnedTrees()
    {
        for (int i = spawnedRoot.childCount - 1;
             i >= 0;
             i--)
        {
            Destroy(
                spawnedRoot.GetChild(i).gameObject
            );
        }
    }
}
