using UnityEngine;

// Menyusun gugusan batu & kayu secara natural di tiap EnvironmentSegment dengan koridor aman berkelok.
[DefaultExecutionOrder(-50)]
public class NaturalRiverObstacles : MonoBehaviour
{
    [Header("Custom 3D Assets")]
    public GameObject[] rockPrefabs; // Daftar model 3D batu custom
    public GameObject[] logPrefabs;  // Daftar model 3D kayu custom

    [Header("Pengaturan Susunan Natural")]
    [SerializeField] private int wavesPerSegment = 9;           // Jumlah gelombang rintangan per 1 segmen sungai
    [SerializeField] private float riverHalfWidth = 9.2f;       // Jarak dari tengah sungai (X=0) ke tepi dinding
    [SerializeField] private float safeChannelHalfWidth = 3.2f; // Lebar minimal jalur aman agar kapal selalu bisa lewat
    [SerializeField] private int randomSeed = 42;               // Bibit acak tetap supaya susunan sungai konsisten tiap Play

    private bool isPopulated; // Penanda agar sungai hanya diisi rintangan 1x saja

    private void Start() => PopulateAllSegments();

    // Mengisi seluruh segmen sungai dengan batu & kayu natural.
    public void PopulateAllSegments()
    {
        if (isPopulated) return;

        EnvironmentLooper looper = GetComponent<EnvironmentLooper>() ?? FindFirstObjectByType<EnvironmentLooper>();
        if (looper == null || looper.segments == null || looper.segments.Length == 0) return;

        isPopulated = true;

        // Simpan lalu setel bibit acak (randomSeed) agar susunan batu selalu rapi & sama.
        Random.State oldState = Random.state;
        Random.InitState(randomSeed);

        // Fallback template: pinjam Rock_01/Log_01 dari segmen lain jika stage baru belum punya template lokal.
        Transform fallbackRock = null, fallbackLog = null;
        foreach (Transform seg in looper.segments)
        {
            if (seg == null) continue;
            fallbackRock ??= seg.Find("Rock_01");
            fallbackLog ??= seg.Find("Log_01");
        }

        for (int s = 0; s < looper.segments.Length; s++)
            if (looper.segments[s] != null)
                PopulateSegment(looper.segments[s], s, fallbackRock, fallbackLog);

        Random.state = oldState;
    }

    // Menyusun gelombang batu tepi, batu tengah, dan kayu di dalam 1 segmen sungai.
    private void PopulateSegment(Transform segment, int segmentIndex, Transform fallbackRock, Transform fallbackLog)
    {
        Transform localRock = segment.Find("Rock_01");
        Transform localLog = segment.Find("Log_01");
        if (localRock != null) localRock.gameObject.SetActive(false); // Sembunyikan template asli biar tidak menghalangi
        if (localLog != null) localLog.gameObject.SetActive(false);

        Transform templateRock = localRock ?? fallbackRock;
        Transform templateLog = localLog ?? fallbackLog;
        if (templateRock == null || templateLog == null)
        {
            Debug.LogWarning($"NaturalRiverObstacles: Template Rock_01/Log_01 tidak ditemukan untuk {segment.name}.", this);
            return;
        }

        // Buat folder kosong di Hierarchy agar semua rintangan hasil spawn tersusun rapi.
        Transform container = new GameObject("NaturalObstacles_Container").transform;
        container.SetParent(segment, false);

        // Segment 01 mulai di Z = -48 agar tidak menghalangi titik spawn kapal (Z = -85.6).
        float zStart = segmentIndex == 0 ? -48f : -92f;
        float stepZ = (92f - zStart) / Mathf.Max(1, wavesPerSegment);

        for (int i = 0; i < wavesPerSegment; i++)
        {
            float baseZ = zStart + i * stepZ + Random.Range(-3.5f, 3.5f);
            // Jalur aman berkelok (kurva S pakai Sin) supaya sungai terasa alami.
            float safeCenterX = Mathf.Sin((segmentIndex * wavesPerSegment + i) * 0.85f) * 4.2f;

            // 1. Gugusan batu tepian kiri & kanan
            if (Random.value > 0.15f)
                SpawnRockCluster(container, templateRock.gameObject, -riverHalfWidth + Random.Range(0.3f, 1.8f), baseZ + Random.Range(-5f, 5f), Random.Range(1, 5), Random.Range(0.75f, 1.45f), safeCenterX);
            if (Random.value > 0.15f)
                SpawnRockCluster(container, templateRock.gameObject, riverHalfWidth - Random.Range(0.3f, 1.8f), baseZ + Random.Range(-5f, 5f), Random.Range(1, 5), Random.Range(0.75f, 1.45f), safeCenterX);

            // 2. Gugusan batu tengah (selalu ditaruh di sisi BERLAWANAN dari jalur aman)
            float midRockX = safeCenterX > 0f
                ? Random.Range(-riverHalfWidth + 2.5f, safeCenterX - safeChannelHalfWidth)
                : Random.Range(safeCenterX + safeChannelHalfWidth, riverHalfWidth - 2.5f);
            SpawnRockCluster(container, templateRock.gameObject, midRockX, baseZ, Random.Range(1, 4), Random.Range(0.65f, 1.35f), safeCenterX);

            // 3. Kayu gelondongan muncul di setiap gelombang ganjil
            if (i % 2 == 1)
                SpawnLog(container, templateLog.gameObject, safeCenterX, baseZ + stepZ * 0.45f, (i + segmentIndex) % 3 != 0);
        }
    }

    // Membuat 1 gugusan batu (besar, sedang, kerikil) tanpa menutup jalur aman kapal.
    private void SpawnRockCluster(Transform parent, GameObject templateRock, float centerX, float centerZ, int count, float clusterScale, float safeCenterX)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 offset = i == 0 ? Vector3.zero : new Vector3(Random.Range(-2.4f, 2.4f), 0f, Random.Range(-2.8f, 2.8f));
            float posX = Mathf.Clamp(centerX + offset.x, -riverHalfWidth, riverHalfWidth);

            // Satpam jalur aman: batalkan batu jika terlalu dekat dengan pusat jalur kapal.
            if (Mathf.Abs(posX - safeCenterX) < safeChannelHalfWidth)
                continue;

            float baseTier = i == 0 ? Random.Range(1.8f, 2.8f) : (i == 1 ? Random.Range(0.95f, 1.55f) : Random.Range(0.42f, 0.82f));
            float scaleFactor = baseTier * clusterScale;

            // Batu besar (>= 0.75) jadi Obstacle; kerikil kecil hanya hiasan tanpa collider.
            bool isObstacleRock = scaleFactor >= 0.75f;

            GameObject rock = Instantiate(templateRock, parent);
            rock.name = $"NaturalRock_{i}";
            rock.tag = isObstacleRock ? "Obstacle" : "Untagged";

            float posY = Mathf.Lerp(0.08f, 0.35f, Mathf.InverseLerp(0.4f, 3.2f, scaleFactor));
            rock.transform.localPosition = new Vector3(posX, posY, centerZ + offset.z);
            rock.transform.localRotation = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(0f, 360f), Random.Range(-12f, 12f));
            rock.transform.localScale = new Vector3(scaleFactor * Random.Range(0.85f, 1.35f), scaleFactor * Random.Range(0.55f, 1.05f), scaleFactor * Random.Range(0.85f, 1.35f));

            ReplaceVisualWithCustomPrefab(rock.transform, rockPrefabs, preserveOriginalProportions: true);

            // Kerikil kecil hanya dekorasi agar pemain tidak menabrak batu yang nyaris tenggelam.
            if (rock.TryGetComponent(out SphereCollider sphereCol))
            {
                sphereCol.enabled = isObstacleRock;
                sphereCol.radius = 0.38f;
            }

            rock.SetActive(true);
        }
    }

    // Membuat 1 kayu gelondongan (melintang bergerak atau mengapung pelan di tepi).
    private void SpawnLog(Transform parent, GameObject templateLog, float safeCenterX, float posZ, bool isMoving)
    {
        GameObject log = Instantiate(templateLog, parent);
        log.name = isMoving ? "NaturalLog_Moving" : "NaturalLog_Snag";
        log.tag = "Obstacle";

        float lengthScale = Random.Range(2.2f, 3.3f);
        float thickness = Random.Range(0.38f, 0.52f);
        log.transform.localScale = new Vector3(thickness, lengthScale, thickness);

        // BoxCollider.size.y = 2, jadi setengah panjang kayu = lengthScale (agar ujung kayu tidak tembus dinding).
        float maxCenterX = Mathf.Max(1f, riverHalfWidth - lengthScale - 0.3f);
        float startX, spd, travel;
        Vector3 dir;

        if (isMoving) // Kayu melintang bergerak melintasi sungai
        {
            float maxStartX = Mathf.Max(-maxCenterX, Mathf.Min(-0.5f, maxCenterX - 2f));
            startX = Random.Range(-maxCenterX, maxStartX);
            travel = Mathf.Min(Random.Range(4.5f, 8.5f), Mathf.Max(1.5f, maxCenterX - startX));
            spd = Random.Range(1.4f, 2.6f); // Kecepatan gerak kayu acak
            dir = Vector3.right;
        }
        else // Kayu mengapung pelan di tepian sungai
        {
            startX = safeCenterX > 0f
                ? Random.Range(-maxCenterX, Mathf.Max(-maxCenterX, safeCenterX - safeChannelHalfWidth - 0.5f))
                : Random.Range(Mathf.Min(maxCenterX, safeCenterX + safeChannelHalfWidth + 0.5f), maxCenterX);
            startX = Mathf.Clamp(startX, -maxCenterX, maxCenterX);
            travel = 0.35f;
            spd = 0.4f;
            dir = startX > 0f ? Vector3.left : Vector3.right;
        }

        // Y = 0.45f sejajar collider kapal agar kayu pasti bertabrakan dengan kapal.
        log.transform.localPosition = new Vector3(startX, 0.45f, posZ);
        log.transform.localRotation = Quaternion.Euler(0f, Random.Range(-15f, 15f), 90f);

        ReplaceVisualWithCustomPrefab(log.transform, logPrefabs, preserveOriginalProportions: false);
        log.SetActive(true);

        // Kirim setting arah, kecepatan, dan jarak tempuh ke script MovingObstacle milik kayu ini.
        if (log.TryGetComponent(out MovingObstacle mover))
            mover.Configure(dir, spd, travel);
    }

    // Tukar bentuk bola/silinder bawaan dengan model 3D batu/kayu asli, tapi tetap pakai collider utama.
    private void ReplaceVisualWithCustomPrefab(Transform target, GameObject[] customPrefabs, bool preserveOriginalProportions)
    {
        if (customPrefabs == null || customPrefabs.Length == 0) return;

        GameObject chosen = customPrefabs[Random.Range(0, customPrefabs.Length)];
        if (chosen == null) return;

        if (target.TryGetComponent(out MeshRenderer baseRenderer))
            baseRenderer.enabled = false; // Sembunyikan bentuk primitif bawaan

        GameObject visual = Instantiate(chosen, target);
        visual.name = "CustomAssetVisual";
        visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        visual.transform.localScale = Vector3.one;

        // Matikan collider pada model 3D child agar tidak bentrok ganda dengan collider utama.
        foreach (Collider col in visual.GetComponentsInChildren<Collider>(true))
            col.enabled = false;

        FitVisualToTargetCollider(target, visual.transform, preserveOriginalProportions);
    }

    // Menyesuaikan ukuran model 3D agar pas membungkus collider utama.
    private void FitVisualToTargetCollider(Transform target, Transform visual, bool preserveOriginalProportions)
    {
        MeshFilter mf = visual.GetComponentInChildren<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return;

        Bounds meshBounds = mf.sharedMesh.bounds;
        if (meshBounds.size.sqrMagnitude < 0.00001f) return;

        Vector3 targetSize = Vector3.one;
        if (target.TryGetComponent(out BoxCollider box)) targetSize = box.size;
        else if (target.TryGetComponent(out SphereCollider sphere)) targetSize = Vector3.one * (sphere.radius * 2f);

        if (preserveOriginalProportions)
        {
            float maxAxis = Mathf.Max(meshBounds.size.x, Mathf.Max(meshBounds.size.y, meshBounds.size.z));
            visual.localScale = Vector3.one * (targetSize.x / Mathf.Max(0.001f, maxAxis));
        }
        else
        {
            visual.localScale = new Vector3(
                targetSize.x / Mathf.Max(0.001f, meshBounds.size.x),
                targetSize.y / Mathf.Max(0.001f, meshBounds.size.y),
                targetSize.z / Mathf.Max(0.001f, meshBounds.size.z));
        }

        visual.localPosition = -Vector3.Scale(meshBounds.center, visual.localScale);
    }
}


// =========================================================================
// CONTEKAN CEPAT: NaturalRiverObstacles.cs (GENERATOR BATU & KAYU)
// =========================================================================
// Nempel di: Ditambahkan otomatis via kode (AddComponent) oleh EnvironmentLooper.cs saat Play
//            (tidak dipasang di SampleScene.unity agar bebas konflik merge dengan teman).
// Urutan jalan: ExecutionOrder -50 (jalan paling awal sebelum gameplay dimulai).
//
// Ringkasan isi:
// - PopulateAllSegments()           : Cari semua segmen sungai, siapkan template Rock_01/Log_01 (+ fallback).
// - PopulateSegment()               : Bagi tiap segmen jadi 9 gelombang rintangan + jalur aman berkelok (safeCenterX).
// - SpawnRockCluster()              : Buat gugusan batu; batu yang masuk jalur aman di-skip (continue).
//                                     Batu besar (>= 0.75) jadi Obstacle; kerikil kecil hanya hiasan tanpa collider.
// - SpawnLog()                      : Buat kayu bergerak melintang (NaturalLog_Moving) atau kayu tepi (NaturalLog_Snag).
// - ReplaceVisualWithCustomPrefab() : Tukar bentuk bola/silinder bawaan dengan model 3D, tapi collider utama tetap dipakai.
//
// Cara Live-Edit cepat:
// - Perbanyak / kurangi jumlah rintangan : ubah wavesPerSegment (default 9).
// - Lebarkan / sempitkan jalur aman      : ubah safeChannelHalfWidth (default 3.2f).
// - Acak ulang susunan sungai            : ubah randomSeed (default 42).
// - Ubah kecepatan kayu bergerak         : ubah Random.Range(1.4f, 2.6f) di SpawnLog().
