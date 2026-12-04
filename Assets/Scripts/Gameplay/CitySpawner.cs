using System;
using System.Collections.Generic;
using UnityEngine;

public class CitySpawner : MonoBehaviour
{
    [Header("GROUND REFERENCES")]
    [SerializeField] private Transform leftGround;
    [SerializeField] private Transform rightGround;

    [Header("PREFAB RESOURCES")]
    [SerializeField] private string resourcesFolder = "CityBuildings";

    [Header("BUILDING COUNT")]
    [SerializeField, Min(1)] private int buildingsPerSide = 10;

    [Header("SPAWN AREA")]
    [SerializeField] private float riverPadding = 9f;
    [SerializeField] private float outerEdgePadding = 4f;
    [SerializeField] private float endPadding = 8f;

    [Header("GROUND HEIGHT")]
    [SerializeField] private float rayStartHeight = 100f;
    [SerializeField] private float rayDistance = 500f;
    [SerializeField] private float bottomClearance = 0.05f;

    [Header("BUILDING VARIATION")]
    [SerializeField] private Vector2 randomScale = new Vector2(0.9f, 1.1f);
    [SerializeField] private float rotationVariation = 8f;
    [SerializeField] private float leftFacingYaw = 90f;
    [SerializeField] private float rightFacingYaw = 270f;
    [SerializeField] private int randomSeed = 2026;

    private Transform generatedRoot;
    private GameObject[] buildingPrefabs;
    private System.Random rng;
    private bool hasSpawned;

    private static readonly Vector2[] GroundSamples =
    {
        new Vector2(0f, 0f),
        new Vector2(-0.8f, -0.8f),
        new Vector2(0.8f, -0.8f),
        new Vector2(-0.8f, 0.8f),
        new Vector2(0.8f, 0.8f),
        new Vector2(0f, -0.8f),
        new Vector2(0f, 0.8f),
        new Vector2(-0.8f, 0f),
        new Vector2(0.8f, 0f)
    };

    private void Awake()
    {
        EnsureGeneratedRoot();
        ResolveGroundReferences();
    }

    private void Start()
    {
        SpawnCity();
    }

    [ContextMenu("Spawn City Now")]
    public void SpawnCity()
    {
        if (hasSpawned) return;

        EnsureGeneratedRoot();
        ResolveGroundReferences();

        if (leftGround == null || rightGround == null)
        {
            Debug.LogError("CitySpawner: Tidak menemukan CityGround_Left/Right. Pastikan kedua parent berada di bawah EnvironmentSegment_03.", this);
            return;
        }

        buildingPrefabs = Resources.LoadAll<GameObject>(resourcesFolder);
        if (buildingPrefabs == null || buildingPrefabs.Length == 0)
        {
            // Fallback: load all GameObjects inside Resources, then keep objects with renderers.
            GameObject[] allResources = Resources.LoadAll<GameObject>("");
            List<GameObject> found = new List<GameObject>();
            foreach (GameObject item in allResources)
            {
                if (item != null && item.GetComponentInChildren<Renderer>(true) != null)
                    found.Add(item);
            }
            buildingPrefabs = found.ToArray();
        }

        if (buildingPrefabs == null || buildingPrefabs.Length == 0)
        {
            Debug.LogError("CitySpawner: Tidak ada prefab yang terbaca. Pastikan prefab berada di Assets/Resources/CityBuildings.", this);
            return;
        }

        Bounds leftBounds;
        Bounds rightBounds;
        if (!TryGetGroundBounds(leftGround, out leftBounds) || !TryGetGroundBounds(rightGround, out rightBounds))
        {
            Debug.LogError("CitySpawner: Ground tidak memiliki Renderer atau Collider yang aktif.", this);
            return;
        }

        rng = new System.Random(randomSeed);
        ClearGeneratedCity();
        Physics.SyncTransforms();

        int leftCount = SpawnSide(leftGround, leftBounds, true);
        int rightCount = SpawnSide(rightGround, rightBounds, false);

        hasSpawned = true;
        Debug.Log("CITY SPAWNER: created " + (leftCount + rightCount) +
                  " buildings. Left=" + leftCount + ", Right=" + rightCount +
                  ", Prefabs=" + buildingPrefabs.Length, this);
    }

    private void ResolveGroundReferences()
    {
        Transform segment = transform.parent;
        if (segment == null) return;

        if (leftGround == null)
            leftGround = FindDeepChild(segment, "CityGround_Left") ?? FindDeepChild(segment, "LandLeft");

        if (rightGround == null)
            rightGround = FindDeepChild(segment, "CityGround_Right") ?? FindDeepChild(segment, "LandRight");

        // Last fallback: locate the named groups in the loaded scene.
        if (leftGround == null || rightGround == null)
        {
            Transform[] allTransforms = FindObjectsOfType<Transform>(true);
            foreach (Transform item in allTransforms)
            {
                if (leftGround == null &&
                    (item.name == "CityGround_Left" || item.name == "LandLeft"))
                    leftGround = item;

                if (rightGround == null &&
                    (item.name == "CityGround_Right" || item.name == "LandRight"))
                    rightGround = item;

                if (leftGround != null && rightGround != null)
                    break;
            }
        }
    }

    private Transform FindDeepChild(Transform parent, string wantedName)
    {
        if (parent == null) return null;
        if (parent.name == wantedName) return parent;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform result = FindDeepChild(parent.GetChild(i), wantedName);
            if (result != null) return result;
        }
        return null;
    }

    private bool TryGetGroundBounds(Transform ground, out Bounds bounds)
    {
        bounds = new Bounds();
        bool found = false;

        Collider[] colliders = ground.GetComponentsInChildren<Collider>(true);
        foreach (Collider col in colliders)
        {
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;
            if (!found) { bounds = col.bounds; found = true; }
            else bounds.Encapsulate(col.bounds);
        }

        Renderer[] renderers = ground.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }

        return found;
    }

    private int SpawnSide(Transform ground, Bounds bounds, bool isLeft)
    {
        float minX = isLeft ? bounds.min.x + outerEdgePadding : bounds.min.x + riverPadding;
        float maxX = isLeft ? bounds.max.x - riverPadding : bounds.max.x - outerEdgePadding;
        float minZ = bounds.min.z + endPadding;
        float maxZ = bounds.max.z - endPadding;

        // Always fall back to the full ground bounds instead of cancelling all spawns.
        if (minX >= maxX)
        {
            minX = bounds.min.x + 0.5f;
            maxX = bounds.max.x - 0.5f;
        }
        if (minZ >= maxZ)
        {
            minZ = bounds.min.z + 0.5f;
            maxZ = bounds.max.z - 0.5f;
        }
        if (minX >= maxX) { minX = bounds.min.x; maxX = bounds.max.x; }
        if (minZ >= maxZ) { minZ = bounds.min.z; maxZ = bounds.max.z; }

        float width = Mathf.Max(1f, maxX - minX);
        float depth = Mathf.Max(1f, maxZ - minZ);
        int columns = Mathf.Clamp(Mathf.RoundToInt(width / 20f), 1, 3);
        columns = Mathf.Min(columns, Mathf.Max(1, buildingsPerSide));
        int rows = Mathf.CeilToInt((float)Mathf.Max(1, buildingsPerSide) / columns);
        float cellWidth = width / columns;
        float cellDepth = depth / rows;

        int spawned = 0;
        for (int i = 0; i < Mathf.Max(1, buildingsPerSide); i++)
        {
            int column = i % columns;
            int row = i / columns;
            float cellMinX = minX + column * cellWidth;
            float cellMinZ = minZ + row * cellDepth;

            float marginX = Mathf.Min(0.5f, cellWidth * 0.1f);
            float marginZ = Mathf.Min(0.5f, cellDepth * 0.1f);
            float x = RandomRange(cellMinX + marginX, cellMinX + cellWidth - marginX);
            float z = RandomRange(cellMinZ + marginZ, Mathf.Min(cellMinZ + cellDepth - marginZ, maxZ));

            GameObject prefab = buildingPrefabs[rng.Next(0, buildingPrefabs.Length)];
            if (prefab == null) continue;

            float yawBase = isLeft ? leftFacingYaw : rightFacingYaw;
            float yaw = yawBase + RandomRange(-rotationVariation, rotationVariation);
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);

            float groundY = GetGroundHeight(ground, bounds, x, z, bounds.max.y);
            Vector3 spawnPosition = new Vector3(x, groundY, z);

            GameObject building = Instantiate(prefab, spawnPosition, rotation, generatedRoot);
            building.name = prefab.name + (isLeft ? "_City_Left_" : "_City_Right_") + i;

            float scale = RandomRange(Mathf.Min(randomScale.x, randomScale.y), Mathf.Max(randomScale.x, randomScale.y));
            building.transform.localScale = Vector3.Scale(prefab.transform.localScale, Vector3.one * scale);

            // Align the lowest visible point of the prefab to the highest ground point found beneath it.
            Bounds buildingBounds;
            if (TryGetRendererBounds(building, out buildingBounds))
            {
                float highestGroundY = GetHighestGroundUnderBuilding(ground, bounds, buildingBounds, groundY);
                float lift = highestGroundY + bottomClearance - buildingBounds.min.y;
                building.transform.position += Vector3.up * lift;
            }

            spawned++;
        }

        Debug.Log("CitySpawner: " + ground.name + " created " + spawned + " buildings. Bounds=" + bounds, this);
        return spawned;
    }

    private float GetGroundHeight(Transform ground, Bounds bounds, float x, float z, float fallbackY)
    {
        Vector3 origin = new Vector3(x, bounds.max.y + rayStartHeight, z);
        Ray ray = new Ray(origin, Vector3.down);
        float highestY = float.NegativeInfinity;
        bool found = false;

        Collider[] colliders = ground.GetComponentsInChildren<Collider>(true);
        foreach (Collider col in colliders)
        {
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;
            RaycastHit hit;
            if (col.Raycast(ray, out hit, rayDistance))
            {
                if (!found || hit.point.y > highestY)
                    highestY = hit.point.y;
                found = true;
            }
        }

        // If the terrain collider is not raycastable at this point, do not cancel the building.
        return found ? highestY : fallbackY;
    }

    private float GetHighestGroundUnderBuilding(Transform ground, Bounds groundBounds, Bounds buildingBounds, float fallbackY)
    {
        float highestY = fallbackY;
        float halfX = Mathf.Max(0.1f, buildingBounds.extents.x * 0.8f);
        float halfZ = Mathf.Max(0.1f, buildingBounds.extents.z * 0.8f);
        Vector3 center = buildingBounds.center;

        foreach (Vector2 sample in GroundSamples)
        {
            float sampleX = center.x + sample.x * halfX;
            float sampleZ = center.z + sample.y * halfZ;
            float sampleY = GetGroundHeight(ground, groundBounds, sampleX, sampleZ, fallbackY);
            highestY = Mathf.Max(highestY, sampleY);
        }
        return highestY;
    }

    private bool TryGetRendererBounds(GameObject obj, out Bounds bounds)
    {
        bounds = new Bounds();
        bool found = false;
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled) continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        return found;
    }

    private float RandomRange(float min, float max)
    {
        if (max <= min) return min;
        return min + (float)rng.NextDouble() * (max - min);
    }

    private void EnsureGeneratedRoot()
    {
        Transform existing = transform.Find("GeneratedCity");
        if (existing != null)
        {
            generatedRoot = existing;
            return;
        }

        GameObject root = new GameObject("GeneratedCity");
        generatedRoot = root.transform;
        generatedRoot.SetParent(transform, false);
        generatedRoot.localPosition = Vector3.zero;
        generatedRoot.localRotation = Quaternion.identity;
        generatedRoot.localScale = Vector3.one;
    }

    private void ClearGeneratedCity()
    {
        if (generatedRoot == null) return;
        for (int i = generatedRoot.childCount - 1; i >= 0; i--)
            Destroy(generatedRoot.GetChild(i).gameObject);
    }
}
