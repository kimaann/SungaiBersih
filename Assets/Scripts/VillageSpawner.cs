
using System;
using System.Collections.Generic;
using UnityEngine;
using maleric.EasyHouseLite;

public class VillageSpawner : MonoBehaviour
{
    [Header("GROUND REFERENCES")]
    [SerializeField] private Transform leftGround;
    [SerializeField] private Transform rightGround;

    [Header("HOUSE COUNT")]
    [SerializeField] private int housesPerSide = 8;

    [Header("SPAWN AREA")]
    [SerializeField] private float riverPadding = 8f;
    [SerializeField] private float outerEdgePadding = 4f;
    [SerializeField] private float endPadding = 5f;

    [Header("GROUND DETECTION")]
    [SerializeField] private float raycastStartHeight = 50f;
    [SerializeField] private float raycastDistance = 200f;
    [SerializeField] private float maxGroundSlope = 15f;

    [Header("FLAT AREA CHECK")]
    [SerializeField] private float maxGroundHeightDifference = 0.25f;
    [SerializeField] private float bottomClearance = 0.02f;

    [Header("HOUSE DISTANCE")]
    [SerializeField] private float extraSpacing = 2f;
    [SerializeField] private int maxAttemptsPerHouse = 100;

    [Header("HOUSE SIZE")]
    [SerializeField]
    private Vector2 houseWidthRange =
        new Vector2(8f, 10f);

    [SerializeField]
    private Vector2 houseDepthRange =
        new Vector2(6f, 8f);

    [Header("RANDOM VARIATION")]
    [SerializeField] private int randomSeed = 123;

    private Transform generatedRoot;
    private bool hasSpawned;

    private readonly List<HouseFootprint> occupied =
        new List<HouseFootprint>();

    private static readonly Vector2[] footprintSamples =
    {
        new Vector2(0f, 0f),

        new Vector2(-1f, -1f),
        new Vector2( 1f, -1f),
        new Vector2(-1f,  1f),
        new Vector2( 1f,  1f),

        new Vector2(0f, -1f),
        new Vector2(0f,  1f),
        new Vector2(-1f, 0f),
        new Vector2( 1f, 0f)
    };

    private class HouseFootprint
    {
        public Vector3 position;
        public float halfX;
        public float halfZ;
    }

    private void Awake()
    {
        Transform existing =
            transform.Find("GeneratedVillage");

        if (existing != null)
        {
            generatedRoot = existing;
        }
        else
        {
            GameObject root =
                new GameObject("GeneratedVillage");

            generatedRoot = root.transform;
            generatedRoot.SetParent(transform, false);
        }
    }

    private void Start()
    {
        SpawnVillage();
    }

    public void SpawnVillage()
    {
        if (hasSpawned)
            return;

        if (leftGround == null || rightGround == null)
        {
            Debug.LogError(
                "VillageSpawner: Ground belum dihubungkan!",
                this
            );
            return;
        }

        Physics.SyncTransforms();

        if (!TryGetGroundBounds(leftGround, out Bounds leftBounds) ||
            !TryGetGroundBounds(rightGround, out Bounds rightBounds))
        {
            Debug.LogError(
                "VillageSpawner: Ground tidak ditemukan!",
                this
            );
            return;
        }

        ClearGeneratedVillage();
        occupied.Clear();

        System.Random random =
            new System.Random(randomSeed);

        int leftCount = SpawnOnSide(
            random, leftGround, leftBounds, true
        );

        int rightCount = SpawnOnSide(
            random, rightGround, rightBounds, false
        );

        hasSpawned = true;

        Debug.Log(
            "VillageSpawner: " +
            (leftCount + rightCount) +
            " rumah berhasil dibuat. Kiri: " +
            leftCount + ", kanan: " + rightCount,
            this
        );
    }

    private bool TryGetGroundBounds(
        Transform ground,
        out Bounds bounds
    )
    {
        bounds = new Bounds();
        bool found = false;

        Renderer[] renderers =
            ground.GetComponentsInChildren<Renderer>(true);

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled)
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

        if (found)
            return true;

        Collider[] colliders =
            ground.GetComponentsInChildren<Collider>(true);

        foreach (Collider col in colliders)
        {
            if (col == null || !col.enabled)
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
        Transform ground,
        Bounds bounds,
        float x,
        float z,
        out Vector3 point
    )
    {
        point = Vector3.zero;

        Vector3 origin = new Vector3(
            x,
            bounds.max.y + raycastStartHeight,
            z
        );

        RaycastHit[] hits = Physics.RaycastAll(
            origin,
            Vector3.down,
            raycastDistance,
            ~0,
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
                hitTransform == ground ||
                hitTransform.IsChildOf(ground);

            if (!belongsToGround)
                continue;

            float slope = Vector3.Angle(
                hit.normal,
                Vector3.up
            );

            if (slope > maxGroundSlope)
                continue;

            if (hit.distance < nearestDistance)
            {
                nearestDistance = hit.distance;
                point = hit.point;
                found = true;
            }
        }

        return found;
    }

    private bool TryGetFlatPlacement(
        Transform ground,
        Bounds bounds,
        float x,
        float z,
        float halfX,
        float halfZ,
        out Vector3 placementPoint
    )
    {
        placementPoint = Vector3.zero;

        float minHeight = float.MaxValue;
        float maxHeight = float.MinValue;

        foreach (Vector2 sample in footprintSamples)
        {
            float sampleX =
                x + sample.x * halfX;

            float sampleZ =
                z + sample.y * halfZ;

            if (!TryGetGroundPoint(
                ground,
                bounds,
                sampleX,
                sampleZ,
                out Vector3 point))
            {
                return false;
            }

            minHeight = Mathf.Min(
                minHeight, point.y
            );

            maxHeight = Mathf.Max(
                maxHeight, point.y
            );
        }

        float heightDifference =
            maxHeight - minHeight;

        if (heightDifference >
            maxGroundHeightDifference)
        {
            return false;
        }

        // Gunakan titik tanah tertinggi untuk
        // mencegah bagian bawah rumah tertanam.
        placementPoint = new Vector3(
            x,
            maxHeight,
            z
        );

        return true;
    }

    private int SpawnOnSide(
        System.Random random,
        Transform ground,
        Bounds area,
        bool isLeft
    )
    {
        float maxHalfDepth =
            Mathf.Max(
                houseDepthRange.x,
                houseDepthRange.y
            ) * 0.5f;

        float maxHalfWidth =
            Mathf.Max(
                houseWidthRange.x,
                houseWidthRange.y
            ) * 0.5f;

        float minX;
        float maxX;

        if (isLeft)
        {
            minX = area.min.x +
                outerEdgePadding + maxHalfDepth;

            maxX = area.max.x -
                riverPadding - maxHalfDepth;
        }
        else
        {
            minX = area.min.x +
                riverPadding + maxHalfDepth;

            maxX = area.max.x -
                outerEdgePadding - maxHalfDepth;
        }

        float minZ =
            area.min.z + endPadding + maxHalfWidth;

        float maxZ =
            area.max.z - endPadding - maxHalfWidth;

        if (minX >= maxX || minZ >= maxZ)
            return 0;

        int columns = Mathf.Max(
            1,
            Mathf.Min(
                housesPerSide,
                Mathf.CeilToInt(
                    Mathf.Sqrt(housesPerSide * 2f)
                )
            )
        );

        int rows = Mathf.CeilToInt(
            (float)housesPerSide / columns
        );

        float cellWidth =
            (maxX - minX) / columns;

        float cellDepth =
            (maxZ - minZ) / rows;

        int spawned = 0;

        for (int i = 0; i < housesPerSide; i++)
        {
            int column = i % columns;
            int row = i / columns;

            float width = RandomRange(
                random, houseWidthRange
            );

            float depth = RandomRange(
                random, houseDepthRange
            );

            float halfX = depth * 0.5f;
            float halfZ = width * 0.5f;

            float cellMinX =
                minX + column * cellWidth;

            float cellMaxX =
                cellMinX + cellWidth;

            float cellMinZ =
                minZ + row * cellDepth;

            float cellMaxZ =
                Mathf.Min(
                    cellMinZ + cellDepth,
                    maxZ
                );

            bool success = false;

            for (int attempt = 0;
                 attempt < maxAttemptsPerHouse;
                 attempt++)
            {
                float x = RandomRange(
                    random, cellMinX, cellMaxX
                );

                float z = RandomRange(
                    random, cellMinZ, cellMaxZ
                );

                if (!TryGetFlatPlacement(
                    ground,
                    area,
                    x,
                    z,
                    halfX,
                    halfZ,
                    out Vector3 position))
                {
                    continue;
                }

                if (IsOverlapping(
                    position,
                    halfX,
                    halfZ))
                {
                    continue;
                }

                CreateHouse(
                    random,
                    "Desa_" +
                    (isLeft ? "Kiri_" : "Kanan_") + i,
                    position,
                    width,
                    depth,
                    isLeft
                );

                occupied.Add(new HouseFootprint
                {
                    position = position,
                    halfX = halfX,
                    halfZ = halfZ
                });

                success = true;
                spawned++;
                break;
            }

            if (!success)
            {
                Debug.LogWarning(
                    "VillageSpawner: Tidak menemukan area " +
                    "datar untuk rumah nomor " + i +
                    " pada sisi " +
                    (isLeft ? "kiri" : "kanan"),
                    this
                );
            }
        }

        return spawned;
    }

    private void CreateHouse(
        System.Random random,
        string houseName,
        Vector3 groundPoint,
        float width,
        float depth,
        bool isLeft
    )
    {
        bool stoneStyle =
            random.NextDouble() < 0.2;

        string style =
            stoneStyle ? "Stone" : "Cottage";

        string roof =
            random.NextDouble() < 0.5
            ? "Gable"
            : "Hip";

        string roofColor;

        if (stoneStyle)
        {
            roofColor = "Slate";
        }
        else
        {
            string[] colors =
            {
                "Red",
                "Brown",
                "Green"
            };

            roofColor = colors[
                random.Next(colors.Length)
            ];
        }

        LiteRecipe recipe = new LiteRecipe
        {
            name = houseName,
            width = width,
            depth = depth,

            floors = random.NextDouble() < 0.15
                ? 2 : 1,

            storeyHeight = 2.8f,
            roof = roof,
            pitch = 35f,
            overhang = 0.4f,
            style = style,
            roofColor = roofColor,
            windowSpacing = 2.6f,
            doorPosition = 0.5f
        };

        GameObject houseObject =
            new GameObject(houseName);

        houseObject.transform.SetParent(
            generatedRoot,
            false
        );

        houseObject.transform.position =
            groundPoint;

        houseObject.transform.rotation =
            Quaternion.Euler(
                0f,
                isLeft ? 270f : 90f,
                0f
            );

        LiteHouse house =
            houseObject.AddComponent<LiteHouse>();

        house.AddCollider = false;
        house.Recipe = recipe;

        AlignHouseBottom(
            houseObject,
            groundPoint.y
        );
    }

    private void AlignHouseBottom(
        GameObject house,
        float groundY
    )
    {
        Renderer[] renderers =
            house.GetComponentsInChildren<Renderer>(true);

        bool found = false;
        Bounds bounds = new Bounds();

        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled)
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

        if (!found)
        {
            Debug.LogWarning(
                "Renderer rumah tidak ditemukan: " +
                house.name
            );
            return;
        }

        float targetY =
            groundY + bottomClearance;

        float correction =
            targetY - bounds.min.y;

        house.transform.position +=
            Vector3.up * correction;
    }

    private bool IsOverlapping(
        Vector3 position,
        float halfX,
        float halfZ
    )
    {
        foreach (HouseFootprint existing in occupied)
        {
            bool overlapX =
                Mathf.Abs(
                    position.x - existing.position.x
                ) <
                halfX + existing.halfX + extraSpacing;

            bool overlapZ =
                Mathf.Abs(
                    position.z - existing.position.z
                ) <
                halfZ + existing.halfZ + extraSpacing;

            if (overlapX && overlapZ)
                return true;
        }

        return false;
    }

    private float RandomRange(
        System.Random random,
        Vector2 range
    )
    {
        return RandomRange(
            random,
            Mathf.Min(range.x, range.y),
            Mathf.Max(range.x, range.y)
        );
    }

    private float RandomRange(
        System.Random random,
        float min,
        float max
    )
    {
        return min +
            (float)random.NextDouble() *
            (max - min);
    }

    private void ClearGeneratedVillage()
    {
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



















// [LANGKAH 1] Ubah 3 tempat di file CilaPaperUITheme.cs ini:
// 1. Baris 233 (GetHpPerHeart):
//    Ubah angka pembagi "5f" menjadi "10f" (atau "Nf").
//    Contoh: ... : 100) / 10f;
//    -> Artinya: MaxHealth dibagi 10 supaya 1 hati = 1/10 dari nyawa penuh.
//
// 2. Baris 244 (UpdateHitFeedbackAndHearts -> variabel lostIdx):
//    Ubah angka batas "4" menjadi "9" (rumusnya selalu N - 1, karena hitungan mulai dari 0).
//    Contoh: Mathf.Clamp(..., 0, 9);
//    -> Artinya: animasi hati membesar saat hilang bisa jalan sampai hati ke-10 (indeks 9).
//
// 3. Baris 439 - 442 (StyleHPIndicator -> pembuat gambar hati):
//    - Ubah "new UnityEngine.UI.Image[5]" menjadi "new UnityEngine.UI.Image[10]" (atau [N]).
//    - Ubah "for (int i = 0; i < 5; i++)" menjadi "for (int i = 0; i < 10; i++)" (atau < N).
//    - KHUSUS kalau hatinya banyak (misal 8 - 10 hati), kecilkan jarak & ukuran ikon
//      biar tidak meluber keluar kotak kartu HP (lebar kotak = 326px di baris 435):
//      * Baris 439: ubah spacing di ujung kanan dari "12f" -> "4f".
//      * Baris 442: ubah ukuran ikon dari "new Vector2(36f, 36f)" -> "new Vector2(24f, 24f)".
//      (Hitungan: 10 hati x 24px + 9 jarak x 4px = 276px -> pas rapi di dalam kotak!)
//    - Kalau hatinya sedikit (misal 3 hati), ukuran 36f dan jarak 12f TIDAK perlu diubah.
//
// [LANGKAH 2] Sesuaikan angka HP di Unity Inspector (biar 1x tabrak = pas 1 hati hilang):
// Klik GameObject "Boat" di Hierarchy -> lihat komponen "Boat Health" di Inspector:
// - Opsi A (paling gampang): biarkan Max Health = 100, ubah Damage Per Hit = 10 (100 / 10 = 10 hati).
// - Opsi B: biarkan Damage Per Hit = 20, ubah Max Health = 200 (200 / 20 = 10 hati).
// - Rumus untuk N hati: pastikan Max Health = N x Damage Per Hit.
//
// [LANGKAH 3] Tekan Ctrl+S di VS Code, kembali ke Unity, lalu klik Play untuk cek hasilnya!


// =========================================================================
// CONTEKAN CEPAT: VillageSpawner.cs (PENYEBAR RUMAH DESA ENV 02 - MILIK TEMAN)
// =========================================================================
// Tugasnya: membangkitkan rumah-rumah desa (pakai EasyHouseLite) di daratan kiri & kanan
// Environment 02 pada area tanah yang datar (dicek pakai Raycast 9 titik).
//
// Cara Live-Edit cepat (langsung di Inspector):
// - Jumlah rumah per sisi : ubah Houses Per Side (default 8).
// - Jarak dari sungai     : ubah River Padding (default 8).
// - Jarak antar rumah     : ubah Extra Spacing (default 2).
// - Ukuran rumah          : ubah House Width Range & House Depth Range.
