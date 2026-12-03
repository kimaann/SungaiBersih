
using System.Collections.Generic;
using UnityEngine;

public class TreeSpawner : MonoBehaviour
{
    [Header("Prefab Pohon")]
    [SerializeField] private GameObject[] treePrefabs;

    [Header("Jumlah Pohon")]
    [SerializeField] private int spawnCount = 20;

    [Header("Area Spawn")]
    [SerializeField] private Vector2 spawnAreaSize =
        new Vector2(12f, 150f);

    [SerializeField] private float raycastStartHeight = 30f;
    [SerializeField] private float groundOffset = 0.02f;

    [SerializeField] private LayerMask groundLayer = ~0;

    [Header("Jarak Antar Pohon")]
    [SerializeField] private float minDistance = 4f;
    [SerializeField] private int maxAttemptsPerTree = 40;

    [Header("Variasi Pohon")]
    [SerializeField] private Vector2 randomScale =
        new Vector2(0.85f, 1.15f);

    [SerializeField] private float maxSlopeAngle = 35f;

    private readonly List<Vector3> spawnedPositions =
        new List<Vector3>();

    private void Start()
    {
        SpawnTrees();
    }

    public void SpawnTrees()
    {
        if (treePrefabs == null || treePrefabs.Length == 0)
        {
            Debug.LogWarning("TreeSpawner: Prefab pohon belum diisi!");
            return;
        }

        spawnedPositions.Clear();
        Physics.SyncTransforms();

        int spawnedCount = 0;
        int attempts = 0;

        int maxAttempts = spawnCount * maxAttemptsPerTree;

        while (spawnedCount < spawnCount &&
               attempts < maxAttempts)
        {
            attempts++;

            GameObject prefab = treePrefabs[
                Random.Range(0, treePrefabs.Length)
            ];

            if (prefab == null)
                continue;

            Vector3 rayOrigin = new Vector3(
                transform.position.x +
                Random.Range(-spawnAreaSize.x / 2f,
                              spawnAreaSize.x / 2f),

                transform.position.y + raycastStartHeight,

                transform.position.z +
                Random.Range(-spawnAreaSize.y / 2f,
                              spawnAreaSize.y / 2f)
            );

            if (!Physics.Raycast(
                rayOrigin,
                Vector3.down,
                out RaycastHit hit,
                raycastStartHeight * 2f,
                groundLayer,
                QueryTriggerInteraction.Ignore))
            {
                continue;
            }

            if (Vector3.Angle(hit.normal, Vector3.up) >
                maxSlopeAngle)
                continue;

            Vector3 position =
                hit.point + hit.normal * groundOffset;

            bool tooClose = false;

            foreach (Vector3 existing in spawnedPositions)
            {
                Vector2 currentXZ =
                    new Vector2(position.x, position.z);

                Vector2 existingXZ =
                    new Vector2(existing.x, existing.z);

                if ((currentXZ - existingXZ).sqrMagnitude <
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
                transform
            );

            float scale = Random.Range(
                randomScale.x,
                randomScale.y
            );

            tree.transform.localScale *= scale;

            spawnedPositions.Add(position);
            spawnedCount++;
        }

        Debug.Log(
            $"Berhasil spawn {spawnedCount} dari {spawnCount} pohon."
        );
    }
}
