
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class VillageTreeSpawner : MonoBehaviour
{
    [Header("REFERENSI")]
    [SerializeField] private Transform villageRoot;
    [SerializeField] private Transform leftLand;
    [SerializeField] private Transform rightLand;
    [SerializeField] private TreeSpawner treePrefabSource;

    [Header("POHON DI SEKITAR RUMAH")]
    [SerializeField] private int treesPerHouse = 2;
    [SerializeField] private Vector2 distanceFromHouse =
        new Vector2(3f, 7f);
    [SerializeField] private float keepAwayFromOtherHouses = 2f;

    [Header("BATAS DARATAN")]
    [SerializeField] private float riverSidePadding = 4f;
    [SerializeField] private float outerEdgePadding = 2f;
    [SerializeField] private float endPadding = 2f;

    [Header("VARIASI POHON")]
    [SerializeField] private float minDistanceBetweenTrees = 5f;
    [SerializeField] private Vector2 randomScale =
        new Vector2(0.8f, 1.1f);
    [SerializeField] private float groundOffset = 0.03f;
    [SerializeField] private int randomSeed = 2026;
    [SerializeField] private int maxAttemptsPerTree = 50;

    [Header("RAYCAST")]
    [SerializeField] private float rayStartHeight = 50f;
    [SerializeField] private float rayDistance = 200f;

    private Transform generatedRoot;
    private GameObject[] treePrefabs;

    private readonly List<Vector3> spawnedPositions =
        new List<Vector3>();

    private readonly List<Bounds> houseBounds =
        new List<Bounds>();

    private System.Random rng;
    private bool hasSpawned;

    private IEnumerator Start()
    {
        // Tunggu rumah selesai dibuat oleh VillageSpawner.
        yield return null;

        SpawnVillageTrees();
    }

    public void SpawnVillageTrees()
    {
        if (hasSpawned)
            return;

        ResolveReferences();

        if (villageRoot == null ||
            leftLand == null ||
            rightLand == null)
        {
            Debug.LogError(
                "VillageTreeSpawner: Referensi desa atau tanah tidak ditemukan!",
                this
            );
            return;
        }

        treePrefabs = ReadTreePrefabs();

        if (treePrefabs == null || treePrefabs.Length == 0)
        {
            Debug.LogError(
                "VillageTreeSpawner: Prefab pohon tidak ditemukan!",
                this
            );
            return;
        }

        Collider leftCollider =
            leftLand.GetComponent<Collider>();

        Collider rightCollider =
            rightLand.GetComponent<Collider>();

        if (leftCollider == null || rightCollider == null)
        {
            Debug.LogError(
                "VillageTreeSpawner: LandLeft dan LandRight harus memiliki Collider!",
                this
            );
            return;
        }

        Bounds leftBounds = leftCollider.bounds;
        Bounds rightBounds = rightCollider.bounds;

        CollectHouseBounds();

        if (houseBounds.Count == 0)
        {
            Debug.LogWarning(
                "VillageTreeSpawner: Rumah belum ditemukan!",
                this
            );
            return;
        }

        EnsureGeneratedRoot();
        spawnedPositions.Clear();

        rng = new System.Random(randomSeed);

        Physics.SyncTransforms();

        int leftCount = 0;
        int rightCount = 0;

        for (int h = 0; h < houseBounds.Count; h++)
        {
            Bounds house = houseBounds[h];

            bool isLeft =
                DistanceToBoundsXZ(house.center, leftBounds) <=
                DistanceToBoundsXZ(house.center, rightBounds);

            Collider landCollider =
                isLeft ? leftCollider : rightCollider;

            Bounds landBounds =
                isLeft ? leftBounds : rightBounds;

            for (int t = 0; t < treesPerHouse; t++)
            {
                bool placed = false;

                for (int attempt = 0;
                     attempt < maxAttemptsPerTree;
                     attempt++)
                {
                    Vector2 direction = RandomDirection();

                    float houseRadius =
                        Mathf.Abs(direction.x) * house.extents.x +
                        Mathf.Abs(direction.y) * house.extents.z;

                    float distance = RandomRange(
                        distanceFromHouse.x,
                        distanceFromHouse.y
                    );

                    float x = house.center.x +
                        direction.x * (houseRadius + distance);

                    float z = house.center.z +
                        direction.y * (houseRadius + distance);

                    if (!IsInsideSafeLand(
                        x, z, landBounds, isLeft))
                        continue;

                    if (IsTooCloseToHouse(x, z))
                        continue;

                    if (IsTooCloseToTree(x, z))
                        continue;

                    if (!TryGetGroundPoint(
                        landCollider,
                        landBounds,
                        x,
                        z,
                        out RaycastHit hit))
                        continue;

                    GameObject prefab = treePrefabs[
                        rng.Next(0, treePrefabs.Length)
                    ];

                    if (prefab == null)
                        continue;

                    GameObject tree = Instantiate(
                        prefab,
                        hit.point,
                        Quaternion.Euler(
                            0f,
                            RandomRange(0f, 360f),
                            0f
                        ),
                        generatedRoot
                    );

                    tree.name = prefab.name + "_VillageTree";

                    float scale = RandomRange(
                        randomScale.x,
                        randomScale.y
                    );

                    tree.transform.localScale =
                        prefab.transform.localScale * scale;

                    AlignTreeBottom(
                        tree,
                        hit.point.y + groundOffset
                    );

                    spawnedPositions.Add(
                        tree.transform.position
                    );

                    if (isLeft)
                        leftCount++;
                    else
                        rightCount++;

                    placed = true;
                    break;
                }

                if (!placed)
                {
                    Debug.LogWarning(
                        "VillageTreeSpawner: Posisi pohon tidak tersedia dekat rumah " + h,
                        this
                    );
                }
            }
        }

        hasSpawned = true;

        Debug.Log(
            "VillageTreeSpawner berhasil membuat " +
            spawnedPositions.Count +
            " pohon. Kiri=" + leftCount +
            ", kanan=" + rightCount,
            this
        );
    }

    private void ResolveReferences()
    {
        Transform segment = transform.parent;

        if (segment == null)
            return;

        if (leftLand == null)
            leftLand = segment.Find("LandLeft");

        if (rightLand == null)
            rightLand = segment.Find("LandRight");

        if (villageRoot == null)
        {
            Transform village =
                segment.Find("Desa_Environment");

            if (village != null)
                villageRoot = village.Find("GeneratedVillage");
        }

        if (treePrefabSource == null)
            treePrefabSource = FindObjectOfType<TreeSpawner>();
    }

    private GameObject[] ReadTreePrefabs()
    {
        if (treePrefabSource == null)
        {
            Debug.LogError(
                "VillageTreeSpawner: TreeSpawner sumber tidak ditemukan!",
                this
            );
            return null;
        }

        var field = typeof(TreeSpawner).GetField(
            "treePrefabs",
            BindingFlags.Instance | BindingFlags.NonPublic
        );

        if (field == null)
            return null;

        return field.GetValue(treePrefabSource)
            as GameObject[];
    }

    private void CollectHouseBounds()
    {
        houseBounds.Clear();

        for (int i = 0; i < villageRoot.childCount; i++)
        {
            Transform house = villageRoot.GetChild(i);

            Renderer[] renderers =
                house.GetComponentsInChildren<Renderer>(true);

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

            if (found)
                houseBounds.Add(combined);
        }
    }

    private bool IsInsideSafeLand(
        float x,
        float z,
        Bounds bounds,
        bool isLeft)
    {
        float minX;
        float maxX;

        if (isLeft)
        {
            minX = bounds.min.x + outerEdgePadding;
            maxX = bounds.max.x - riverSidePadding;
        }
        else
        {
            minX = bounds.min.x + riverSidePadding;
            maxX = bounds.max.x - outerEdgePadding;
        }

        return x >= minX &&
               x <= maxX &&
               z >= bounds.min.z + endPadding &&
               z <= bounds.max.z - endPadding;
    }

    private bool IsTooCloseToHouse(float x, float z)
    {
        foreach (Bounds house in houseBounds)
        {
            Bounds expanded = house;

            expanded.Expand(new Vector3(
                keepAwayFromOtherHouses * 2f,
                0f,
                keepAwayFromOtherHouses * 2f
            ));

            Vector3 point = new Vector3(
                x,
                expanded.center.y,
                z
            );

            if (expanded.Contains(point))
                return true;
        }

        return false;
    }

    private bool IsTooCloseToTree(float x, float z)
    {
        foreach (Vector3 existing in spawnedPositions)
        {
            float distance =
                Vector2.Distance(
                    new Vector2(x, z),
                    new Vector2(existing.x, existing.z)
                );

            if (distance < minDistanceBetweenTrees)
                return true;
        }

        return false;
    }

    private bool TryGetGroundPoint(
        Collider collider,
        Bounds bounds,
        float x,
        float z,
        out RaycastHit hit)
    {
        Vector3 origin = new Vector3(
            x,
            bounds.max.y + rayStartHeight,
            z
        );

        Ray ray = new Ray(origin, Vector3.down);

        return collider.Raycast(
            ray,
            out hit,
            rayDistance
        );
    }

    private void AlignTreeBottom(
        GameObject tree,
        float groundY)
    {
        Renderer[] renderers =
            tree.GetComponentsInChildren<Renderer>(true);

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

        float correction =
            groundY - combined.min.y;

        tree.transform.position +=
            Vector3.up * correction;
    }

    private Vector2 RandomDirection()
    {
        float angle = RandomRange(0f, Mathf.PI * 2f);

        return new Vector2(
            Mathf.Cos(angle),
            Mathf.Sin(angle)
        );
    }

    private float DistanceToBoundsXZ(
        Vector3 point,
        Bounds bounds)
    {
        float dx = Mathf.Max(
            bounds.min.x - point.x,
            0f,
            point.x - bounds.max.x
        );

        float dz = Mathf.Max(
            bounds.min.z - point.z,
            0f,
            point.z - bounds.max.z
        );

        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    private float RandomRange(float min, float max)
    {
        min = Mathf.Min(min, max);
        max = Mathf.Max(min, max);

        return min +
            (float)rng.NextDouble() * (max - min);
    }

    private void EnsureGeneratedRoot()
    {
        Transform existing =
            transform.Find("GeneratedVillageTrees");

        if (existing != null)
        {
            generatedRoot = existing;
            return;
        }

        GameObject root =
            new GameObject("GeneratedVillageTrees");

        generatedRoot = root.transform;
        generatedRoot.SetParent(transform, false);

        generatedRoot.localPosition = Vector3.zero;
        generatedRoot.localRotation = Quaternion.identity;
        generatedRoot.localScale = Vector3.one;
    }
}


// =========================================================================
// CONTEKAN CEPAT: VillageTreeSpawner.cs (POHON SEKITAR RUMAH DESA ENV 02 - MILIK TEMAN)
// =========================================================================
// Tugasnya: menunggu VillageSpawner selesai bikin rumah, lalu menanam pohon di sekitar
// tiap rumah di Environment 02 tanpa menabrak badan rumah lain.
//
// Cara Live-Edit cepat (langsung di Inspector):
// - Jumlah pohon per rumah : ubah Trees Per House (default 2).
// - Jarak dari rumah       : ubah Distance From House (3 - 7 meter) & Keep Away From Other Houses.
// - Jarak antar pohon      : ubah Min Distance Between Trees (default 5).
