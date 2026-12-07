using System;
using UnityEngine;

public class CitySpawner : MonoBehaviour
{
    [Header("FLAT LAND REFERENCES")]
    [SerializeField] private Transform leftGround;
    [SerializeField] private Transform rightGround;

    [Header("PREFAB RESOURCES")]
    [SerializeField] private string resourcesFolder = "CityBuildings";

    [Header("BUILDING COUNT")]
    [SerializeField, Min(1)] private int buildingsPerSide = 10;

    [Header("BUILDING AREA")]
    [SerializeField] private float buildingEdgePadding = 2f;
    [SerializeField] private float endPadding = 8f;

    [Header("ROAD CLEARANCE - KEEP BUILDINGS OFF THE ROAD")]
    [SerializeField] private float roadCenterOffsetToRiver = 7f;
    [SerializeField] private float roadPrefabWidth = 20f;
    [SerializeField] private float roadWidthScale = 0.5f;
    [SerializeField] private float sidewalkWidth = 3f;
    [SerializeField] private float buildingRoadClearance = 1.5f;

    [Header("BUILDING HEIGHT")]
    [SerializeField] private float bottomClearance = 0.03f;

    [Header("BUILDING VARIATION")]
    [SerializeField] private Vector2 randomScale = new Vector2(0.9f, 1.1f);
    [SerializeField] private float rotationVariation = 5f;
    [SerializeField] private float leftFacingYaw = 90f;
    [SerializeField] private float rightFacingYaw = 270f;
    [SerializeField] private int randomSeed = 2026;

    private Transform generatedRoot;
    private GameObject[] buildingPrefabs;
    private System.Random rng;
    private bool hasSpawned;

    private void Awake()
    {
        EnsureGeneratedRoot();
        ResolveFlatLandReferences();
    }

    private void Start()
    {
        SpawnCity();
    }

    [ContextMenu("Spawn City Now")]
    public void SpawnCity()
    {
        if (hasSpawned)
            return;

        EnsureGeneratedRoot();
        ResolveFlatLandReferences();

        if (leftGround == null || rightGround == null)
        {
            Debug.LogError("CitySpawner: LandLeft dan LandRight belum terhubung.", this);
            return;
        }

        if (!TryGetFlatLandSurface(leftGround, out Bounds leftBounds, out float leftSurfaceY) ||
            !TryGetFlatLandSurface(rightGround, out Bounds rightBounds, out float rightSurfaceY))
        {
            Debug.LogError("CitySpawner: MeshRenderer langsung pada LandLeft/LandRight tidak ditemukan.", this);
            return;
        }

        buildingPrefabs = Resources.LoadAll<GameObject>(resourcesFolder);
        if (buildingPrefabs == null || buildingPrefabs.Length == 0)
        {
            Debug.LogError("CitySpawner: Prefab tidak ditemukan di Assets/Resources/" + resourcesFolder, this);
            return;
        }

        rng = new System.Random(randomSeed);
        ClearGeneratedCity();

        int leftCount = SpawnSide(leftBounds, leftSurfaceY, true);
        int rightCount = SpawnSide(rightBounds, rightSurfaceY, false);

        hasSpawned = true;

        Debug.Log("CitySpawner: created " + (leftCount + rightCount) +
                  " buildings. Left=" + leftCount + ", Right=" + rightCount +
                  ", Prefabs=" + buildingPrefabs.Length +
                  ". Buildings are constrained to the outer side of the road.", this);
    }

    private void ResolveFlatLandReferences()
    {
        Transform segment = transform.parent;
        if (segment == null)
            return;

        if (leftGround == null || leftGround.name != "LandLeft")
        {
            Transform found = FindDeepChild(segment, "LandLeft");
            if (found != null)
                leftGround = found;
        }

        if (rightGround == null || rightGround.name != "LandRight")
        {
            Transform found = FindDeepChild(segment, "LandRight");
            if (found != null)
                rightGround = found;
        }
    }

    private Transform FindDeepChild(Transform parent, string wantedName)
    {
        if (parent == null)
            return null;
        if (parent.name == wantedName)
            return parent;

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform result = FindDeepChild(parent.GetChild(i), wantedName);
            if (result != null)
                return result;
        }
        return null;
    }

    private bool TryGetFlatLandSurface(Transform land, out Bounds bounds, out float surfaceY)
    {
        bounds = new Bounds();
        surfaceY = 0f;
        if (land == null)
            return false;

        // Read only components on LandLeft/LandRight itself. Ignore child Rocks.
        MeshRenderer meshRenderer = land.GetComponent<MeshRenderer>();
        if (meshRenderer != null && meshRenderer.enabled)
        {
            bounds = meshRenderer.bounds;
            surfaceY = bounds.max.y;
            return bounds.size.x > 0.1f && bounds.size.z > 0.1f;
        }

        MeshCollider meshCollider = land.GetComponent<MeshCollider>();
        if (meshCollider != null && meshCollider.enabled)
        {
            bounds = meshCollider.bounds;
            surfaceY = bounds.max.y;
            return bounds.size.x > 0.1f && bounds.size.z > 0.1f;
        }

        Renderer renderer = land.GetComponent<Renderer>();
        if (renderer != null && renderer.enabled)
        {
            bounds = renderer.bounds;
            surfaceY = bounds.max.y;
            return bounds.size.x > 0.1f && bounds.size.z > 0.1f;
        }

        return false;
    }

    private int SpawnSide(Bounds landBounds, float surfaceY, bool isLeft)
    {
        // CityRoadSpawner uses the land center plus/minus roadCenterOffsetToRiver.
        // Road Lane_01 is 20 units wide before its 0.5 scale is applied.
        float riverDirection = isLeft ? 1f : -1f;
        float outwardDirection = isLeft ? -1f : 1f;
        float roadCenterX = landBounds.center.x + riverDirection * roadCenterOffsetToRiver;
        float roadHalfWidth = (roadPrefabWidth * roadWidthScale) * 0.5f;

        // Sidewalk is placed on the outer side of the road.
        // Keep an additional gap between sidewalk and building footprints.
        float outerSidewalkEdge = roadCenterX + outwardDirection * (roadHalfWidth + sidewalkWidth);
        float roadSafeEdge = outerSidewalkEdge + outwardDirection * buildingRoadClearance;

        float minX;
        float maxX;
        if (isLeft)
        {
            minX = landBounds.min.x + buildingEdgePadding;
            maxX = roadSafeEdge;
        }
        else
        {
            minX = roadSafeEdge;
            maxX = landBounds.max.x - buildingEdgePadding;
        }

        float minZ = landBounds.min.z + endPadding;
        float maxZ = landBounds.max.z - endPadding;

        if (maxX <= minX || maxZ <= minZ)
        {
            Debug.LogWarning("CitySpawner: area gedung di luar jalur jalan terlalu sempit pada " + (isLeft ? "LandLeft" : "LandRight"), this);
            return 0;
        }

        float allowedWidth = maxX - minX;
        float areaDepth = maxZ - minZ;
        int count = Mathf.Max(1, buildingsPerSide);

        // One building row behind the sidewalk, distributed along the river.
        int rows = count;
        float cellDepth = areaDepth / rows;
        int spawned = 0;

        for (int i = 0; i < count; i++)
        {
            float cellMinZ = minZ + i * cellDepth;
            float cellMaxZ = cellMinZ + cellDepth;
            float candidateZ = RandomRange(
                cellMinZ + Mathf.Min(0.5f, cellDepth * 0.1f),
                cellMaxZ - Mathf.Min(0.5f, cellDepth * 0.1f));

            GameObject prefab = buildingPrefabs[rng.Next(0, buildingPrefabs.Length)];
            if (prefab == null)
                continue;

            float yawBase = isLeft ? leftFacingYaw : rightFacingYaw;
            float yaw = yawBase + RandomRange(-rotationVariation, rotationVariation);
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);

            GameObject building = Instantiate(
                prefab,
                new Vector3(landBounds.center.x, surfaceY, candidateZ),
                rotation,
                generatedRoot);

            building.name = prefab.name + (isLeft ? "_City_Left_" : "_City_Right_") + i;

            float scale = RandomRange(
                Mathf.Min(randomScale.x, randomScale.y),
                Mathf.Max(randomScale.x, randomScale.y));
            building.transform.localScale = Vector3.Scale(prefab.transform.localScale, Vector3.one * scale);

            if (!TryGetBuildingRendererBounds(building, out Bounds buildingBounds))
            {
                Destroy(building);
                continue;
            }

            // If this asset is wider/deeper than the allowed plot, scale it down to fit.
            float depthLimit = cellDepth * 0.82f;
            float fitX = allowedWidth / Mathf.Max(0.01f, buildingBounds.size.x);
            float fitZ = depthLimit / Mathf.Max(0.01f, buildingBounds.size.z);
            float fitScale = Mathf.Min(1f, fitX * 0.92f, fitZ);
            if (fitScale < 1f)
            {
                building.transform.localScale *= Mathf.Max(0.35f, fitScale);
                TryGetBuildingRendererBounds(building, out buildingBounds);
            }

            // Choose a center position that keeps the complete renderer bounds
            // outside the road + sidewalk corridor and inside the land plane.
            float minCenterX = minX + buildingBounds.extents.x;
            float maxCenterX = maxX - buildingBounds.extents.x;
            float targetCenterX = minCenterX <= maxCenterX
                ? RandomRange(minCenterX, maxCenterX)
                : (minX + maxX) * 0.5f;

            float minCenterZ = cellMinZ + buildingBounds.extents.z;
            float maxCenterZ = cellMaxZ - buildingBounds.extents.z;
            float targetCenterZ = minCenterZ <= maxCenterZ
                ? RandomRange(minCenterZ, maxCenterZ)
                : (cellMinZ + cellMaxZ) * 0.5f;

            Vector3 shift = new Vector3(
                targetCenterX - buildingBounds.center.x,
                0f,
                targetCenterZ - buildingBounds.center.z);
            building.transform.position += shift;

            // Place the visible bottom of the building on the flat land.
            if (TryGetBuildingRendererBounds(building, out buildingBounds))
            {
                float lift = surfaceY + bottomClearance - buildingBounds.min.y;
                building.transform.position += Vector3.up * lift;
            }

            spawned++;
        }

        Debug.Log("CitySpawner: " + (isLeft ? "LandLeft" : "LandRight") +
                  " generated " + spawned + " buildings behind sidewalk. Road safe edge=" + roadSafeEdge.ToString("F2"), this);
        return spawned;
    }

    private bool TryGetBuildingRendererBounds(GameObject building, out Bounds bounds)
    {
        bounds = new Bounds();
        bool found = false;
        Renderer[] renderers = building.GetComponentsInChildren<Renderer>(true);

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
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
        return found;
    }

    private float RandomRange(float min, float max)
    {
        if (max <= min)
            return min;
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
        if (generatedRoot == null)
            return;
        for (int i = generatedRoot.childCount - 1; i >= 0; i--)
            Destroy(generatedRoot.GetChild(i).gameObject);
    }
}


// =========================================================================
// CONTEKAN CEPAT: CitySpawner.cs (PENYEBAR GEDUNG KOTA ENV 03 - MILIK TEMAN)
// =========================================================================
// Tugasnya: memunculkan gedung-gedung perkotaan dari folder Assets/Resources/CityBuildings/
// di daratan kiri & kanan Environment 03 dengan menjaga jarak aman dari jalan & trotoar.
//
// Cara Live-Edit cepat (langsung di Inspector):
// - Jumlah gedung per sisi : ubah Buildings Per Side (default 10).
// - Jarak gedung dari jalan: ubah Building Road Clearance (default 1.5).
// - Variasi ukuran gedung  : ubah Random Scale (0.9 - 1.1) & Random Seed.
