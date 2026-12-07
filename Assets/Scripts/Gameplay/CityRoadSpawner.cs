
using UnityEngine;

public class CityRoadSpawner : MonoBehaviour
{
    [Header("LAND REFERENCES")]
    [SerializeField] private Transform leftLand;
    [SerializeField] private Transform rightLand;

    [Header("ROAD PREFABS")]
    [SerializeField] private string roadPrefabPath =
        "CityRoads/Road Lane_01";

    [SerializeField] private string sidewalkPrefabPath =
        "CityRoads/Road Sidewalk";

    [Header("ROAD LAYOUT")]
    [SerializeField] private float roadWidthScale = 0.5f;
    [SerializeField] private float roadCenterOffsetToRiver = 7f;
    [SerializeField] private bool spawnOuterSidewalk = true;

    [Header("HEIGHT")]
    [SerializeField] private float roadSurfaceOffset = 0f;
    [SerializeField] private float sidewalkSurfaceOffset = 0.1f;

    [Header("ASSET DIMENSIONS")]
    [SerializeField] private float roadTileLength = 20f;
    [SerializeField] private float sidewalkTileLength = 10f;
    [SerializeField] private float sidewalkWidth = 3f;

    private Transform generatedRoot;
    private bool hasGenerated;

    private GameObject roadPrefab;
    private GameObject sidewalkPrefab;

    private void Awake()
    {
        EnsureGeneratedRoot();
    }

    private void Start()
    {
        GenerateRoads();
    }

    public void GenerateRoads()
    {
        if (hasGenerated)
            return;

        if (leftLand == null || rightLand == null)
        {
            Debug.LogError(
                "CityRoadSpawner: Land kiri dan kanan belum diisi!"
            );
            return;
        }

        roadPrefab = Resources.Load<GameObject>(
            roadPrefabPath
        );

        sidewalkPrefab = Resources.Load<GameObject>(
            sidewalkPrefabPath
        );

        if (roadPrefab == null || sidewalkPrefab == null)
        {
            Debug.LogError(
                "CityRoadSpawner: Road atau Sidewalk prefab tidak ditemukan!"
            );
            return;
        }

        Physics.SyncTransforms();

        Bounds leftBounds;
        Bounds rightBounds;

        float leftY;
        float rightY;

        if (!TryGetLandSurface(leftLand, out leftBounds, out leftY) ||
            !TryGetLandSurface(rightLand, out rightBounds, out rightY))
        {
            Debug.LogError(
                "CityRoadSpawner: Renderer Land tidak ditemukan!"
            );
            return;
        }

        EnsureGeneratedRoot();

        ClearGenerated();

        int leftCount = SpawnRoadOnLand(
            leftLand, leftBounds, leftY, true
        );

        int rightCount = SpawnRoadOnLand(
            rightLand, rightBounds, rightY, false
        );

        hasGenerated = true;

        Debug.Log(
            "CityRoadSpawner: Jalan berhasil dibuat. " +
            "Tile jalan: " + (leftCount + rightCount)
        );
    }

    private bool TryGetLandSurface(
        Transform land,
        out Bounds bounds,
        out float surfaceY
    )
    {
        bounds = new Bounds();
        surfaceY = land.position.y;

        Renderer renderer =
            land.GetComponent<Renderer>();

        if (renderer == null)
            renderer = land.GetComponentInChildren<Renderer>(true);

        if (renderer != null)
        {
            bounds = renderer.bounds;
            surfaceY = bounds.max.y;

            return bounds.size.z > 0.1f;
        }

        Collider col =
            land.GetComponent<Collider>();

        if (col == null)
            col = land.GetComponentInChildren<Collider>(true);

        if (col != null)
        {
            bounds = col.bounds;
            surfaceY = bounds.max.y;

            return bounds.size.z > 0.1f;
        }

        return false;
    }

    private int SpawnRoadOnLand(
        Transform land,
        Bounds bounds,
        float surfaceY,
        bool isLeft
    )
    {
        int roadCount = Mathf.Max(
            1,
            Mathf.RoundToInt(
                bounds.size.z / roadTileLength
            )
        );

        float roadStep =
            bounds.size.z / roadCount;

        float riverDirection = isLeft ? 1f : -1f;

        float roadX =
            land.position.x +
            riverDirection * roadCenterOffsetToRiver;

        float roadY =
            surfaceY + roadSurfaceOffset;

        GameObject roadRow = new GameObject(
            isLeft ? "RoadRow_Left" : "RoadRow_Right"
        );

        roadRow.transform.SetParent(
            generatedRoot,
            true
        );

        for (int i = 0; i < roadCount; i++)
        {
            float z =
                bounds.min.z +
                roadStep * (i + 0.5f);

            GameObject tile = Instantiate(
                roadPrefab,
                new Vector3(roadX, roadY, z),
                Quaternion.identity,
                roadRow.transform
            );

            tile.name =
                "RoadLane_" + (i + 1).ToString("00");

            Vector3 originalScale =
                roadPrefab.transform.localScale;

            tile.transform.localScale =
                new Vector3(
                    originalScale.x * roadWidthScale,
                    originalScale.y,
                    originalScale.z *
                    (roadStep / roadTileLength)
                );
        }

        if (spawnOuterSidewalk)
        {
            SpawnOuterSidewalk(
                bounds,
                surfaceY,
                roadX,
                riverDirection,
                isLeft
            );
        }

        return roadCount;
    }

    private void SpawnOuterSidewalk(
        Bounds bounds,
        float surfaceY,
        float roadX,
        float riverDirection,
        bool isLeft
    )
    {
        float roadHalfWidth =
            10f * roadWidthScale;

        float sidewalkX =
            roadX -
            riverDirection *
            (roadHalfWidth + sidewalkWidth * 0.5f);

        int sidewalkCount = Mathf.Max(
            1,
            Mathf.RoundToInt(
                bounds.size.z / sidewalkTileLength
            )
        );

        float sidewalkStep =
            bounds.size.z / sidewalkCount;

        float sidewalkY =
            surfaceY + sidewalkSurfaceOffset;

        GameObject sidewalkRow = new GameObject(
            isLeft
                ? "Sidewalk_Outer_Left"
                : "Sidewalk_Outer_Right"
        );

        sidewalkRow.transform.SetParent(
            generatedRoot,
            true
        );

        for (int i = 0; i < sidewalkCount; i++)
        {
            float z =
                bounds.min.z +
                sidewalkStep * (i + 0.5f);

            GameObject tile = Instantiate(
                sidewalkPrefab,
                new Vector3(sidewalkX, sidewalkY, z),
                Quaternion.identity,
                sidewalkRow.transform
            );

            tile.name =
                "Sidewalk_" + (i + 1).ToString("00");

            Vector3 originalScale =
                sidewalkPrefab.transform.localScale;

            tile.transform.localScale =
                new Vector3(
                    originalScale.x,
                    originalScale.y,
                    originalScale.z *
                    (sidewalkStep / sidewalkTileLength)
                );
        }
    }

    private void EnsureGeneratedRoot()
    {
        Transform existing =
            transform.Find("GeneratedCityRoads");

        if (existing != null)
        {
            generatedRoot = existing;
            return;
        }

        GameObject root =
            new GameObject("GeneratedCityRoads");

        generatedRoot = root.transform;

        generatedRoot.SetParent(transform, false);

        generatedRoot.localPosition = Vector3.zero;
        generatedRoot.localRotation = Quaternion.identity;
        generatedRoot.localScale = Vector3.one;
    }

    private void ClearGenerated()
    {
        if (generatedRoot == null)
            return;

        for (int i = generatedRoot.childCount - 1;
             i >= 0;
             i--)
        {
            Destroy(
                generatedRoot.GetChild(i).gameObject
            );
        }
    }
}


// =========================================================================
// CONTEKAN CEPAT: CityRoadSpawner.cs (PENYUSUN JALAN & TROTOAR ENV 03 - MILIK TEMAN)
// =========================================================================
// Tugasnya: menyusun ubin jalan raya dan trotoar dari Assets/Resources/CityRoads/
// memanjang di sepanjang tepi daratan kiri & kanan Environment 03.
//
// Cara Live-Edit cepat (langsung di Inspector):
// - Lebar jalan & jarak ke sungai : ubah Road Width Scale & Road Center Offset To River.
// - Nyalakan/matikan trotoar luar : centang/hapus Spawn Outer Sidewalk.
// - Tinggi jalan/trotoar          : ubah Road Surface Offset & Sidewalk Surface Offset.
