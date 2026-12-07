// UI Graphics: Penzilla Design (Basic GUI Bundle), SunGraphica, Game-Icons.net, Google Fonts (Lilita One & Fredoka)
// Dibangun via kode saat runtime agar tidak mengedit SampleScene.unity (bebas konflik merge dengan tim).
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

[DefaultExecutionOrder(200)]
public class CilaPaperUITheme : MonoBehaviour
{
    // Palet warna UI Eco-River Casual (ubah angka R,G,B,A di sini kalau mau ganti warna tema)
    private static readonly Color CardIvory = new Color32(255, 250, 238, 255);    // Krem kertas (isi kartu)
    private static readonly Color CardBorder = new Color32(180, 132, 86, 255);    // Cokelat bingkai kartu
    private static readonly Color TileSoft = new Color32(246, 238, 220, 255);     // Krem lembut (kotak statistik)
    private static readonly Color DividerCol = new Color32(218, 202, 174, 255);   // Garis pemisah tipis
    private static readonly Color TrackDark = new Color32(68, 52, 42, 255);       // Cokelat gelap (latar bar/track)
    private static readonly Color BtnPaper = new Color32(255, 252, 244, 255);     // Putih kertas (tombol biasa)
    private static readonly Color BtnPaperHover = new Color32(255, 236, 176, 255);// Kuning hangat (tombol saat dipilih)
    private static readonly Color InkDark = new Color32(46, 36, 30, 255);         // Teks gelap utama
    private static readonly Color InkMuted = new Color32(116, 98, 84, 255);       // Teks label kecil
    private static readonly Color EcoGreen = new Color32(45, 168, 84, 255);       // Hijau (benar / Organik)
    private static readonly Color RiverBlue = new Color32(30, 146, 204, 255);     // Biru sungai (kejernihan / Anorganik)
    private static readonly Color RiverBlueDark = new Color32(16, 110, 160, 255); // Biru tua (angka persentase)
    private static readonly Color CoralRed = new Color32(226, 66, 62, 255);       // Merah (salah / B3 / bahaya)
    private static readonly Color SunnyGold = new Color32(250, 178, 24, 255);     // Kuning emas (bintang / progress)
    private static readonly Color GoldDeep = new Color32(196, 122, 8, 255);       // Emas gelap (ikon piala/sampah)
    private static readonly Color ShadowCol = new Color32(34, 22, 16, 130);
    private static readonly Color ScrimDark = new Color32(14, 18, 24, 180);
    private static readonly Color ScrimMenuLeft = new Color32(22, 30, 38, 212);
    private static readonly Color BrightHover = Color.white;
    private static readonly Color SoftDim = new Color32(236, 244, 238, 255);

    private const string BestStarsKey = "SB_BestStars";
    private const string BestClarityKey = "SB_BestClarity";
    private const float JourneyTrackWidth = 590f;

    private static bool skipStartMenuOnce;

    // Font di-cache static agar atlas 1024x1024 hanya dibuat 1x (nol lag saat Retry/Menu).
    private static TMP_FontAsset displayFont;
    private static TMP_FontAsset uiFont;
    private static Font uiLegacyFont;

    private readonly List<Sprite> runtimeSprites = new List<Sprite>();
    private Sprite sBoxWhite, sBtnGreen, sBtnBlue, sBtnWhite, sCircleOrange;
    private Sprite sBannerOrange, sBannerRed, sBannerBlue, sBoatMarker;
    private Sprite sIconPause, sIconHeart, sIconHeartEmpty, sIconStar, sIconStarEmpty;
    private Sprite sIconAudioOn, sIconAudioOff, sIconHome, sIconRestart, sIconHelp;
    private Sprite sIconPlay, sIconTrophy, sIconArrow, sIconCheck, sIconCross, sIconWarning, sIconTrash, sIconExit;

    // Referensi gameplay
    private Canvas mainCanvas;
    private RiverFinishController finishController;
    private RiverClarityUI clarityUI;
    private BoatHealth boatHealth;
    private BoatTrashCollector trashCollector;
    private EnvironmentCheckpointManager checkpointManager;
    private int lastCheckpointEnv = 1;
    private bool wasRespawning;

    // Referensi HUD & Modal
    private GameObject hpBadgeObj, pauseButtonGroup, startMenuRoot, howToModal, pauseModal, finishPanelObj, gameOverPanelObj;
    private RectTransform hpBadgeRt, classificationPanelRt, journeyBoatMarkerRt, startTitleRt;
    private Transform howToOkButtonTf;
    private Vector2 hpBadgeBasePos, startTitleBasePos;
    private UnityEngine.UI.Image journeyFillImage, timerBarFillImage;

    // Grup navigasi (Keyboard + Mouse)
    private readonly List<MenuEntry> startEntries = new List<MenuEntry>();
    private readonly List<MenuEntry> pauseEntries = new List<MenuEntry>();
    private readonly List<MenuEntry> finishEntries = new List<MenuEntry>();
    private readonly List<MenuEntry> gameOverEntries = new List<MenuEntry>();
    private int startSel, pauseSel, resultSel;

    // Toggle suara, HP, dan feedback toast
    private TMP_Text startSoundLabel, pauseSoundLabel, overStatusLabel, toastText;
    private UnityEngine.UI.Image startSoundIcon, pauseSoundIcon, overStatusIcon, toastBg, toastIcon;
    private UnityEngine.UI.Image[] heartImages, hitEdgeImages, finishStarImages;
    private TMP_Text[] finStatVals, overStatVals;
    private GameObject toastObj;
    private Coroutine toastRoutine;

    private float hitFlashTimer, hpShakeTimer, prePauseTimeScale = 1f;
    private int lastKnownHp = -1, correctCount, wrongCount, timeoutCount;
    private bool isStartMenuOpen, isStartIntroPlaying, isPointerDownOnMenu, isPaused, resultPopulated;

    public static void SkipStartMenuOnNextLoad() => skipStartMenuOnce = true;

    private class MenuEntry
    {
        public UnityEngine.UI.Button Button;
        public UnityEngine.UI.Image Background;
        public GameObject ArrowObj;
        public Color NormalBg, HoverBg;
        public System.Action OnInvoke;
    }

    private void Awake()
    {
        EnsureInputModuleCompatible(); // Pastikan input UI cocok dengan Unity 6
        LoadFonts();                   // Muat font LilitaOne & Fredoka (di-cache static)
        LoadSprites();                 // Muat semua gambar tombol & ikon dari Resources/UI/Cila/
    }

    private void Start()
    {
        // Cari semua script gameplay di scene agar UI bisa sinkron dengan data game.
        finishController = GetComponent<RiverFinishController>() ?? FindFirstObjectByType<RiverFinishController>();
        clarityUI = GetComponent<RiverClarityUI>() ?? FindFirstObjectByType<RiverClarityUI>();
        boatHealth = FindFirstObjectByType<BoatHealth>();
        trashCollector = FindFirstObjectByType<BoatTrashCollector>();
        checkpointManager = FindFirstObjectByType<EnvironmentCheckpointManager>();
        mainCanvas = GetComponentInParent<Canvas>() ?? FindFirstObjectByType<Canvas>();

        // Bangun dan rapikan seluruh panel UI secara runtime.
        StyleTopRiverHUD();
        StyleHPIndicator();
        StyleClassificationPopup();
        StyleFinishModal();
        StyleGameOverModal();
        BuildHitEdgesAndToast();
        BuildPauseSystem();
        BuildHowToModal();
        BuildStartMenu();
        RefreshSoundButtons();

        if (boatHealth != null)
        {
            lastKnownHp = boatHealth.CurrentHealth;
            UpdateHeartsVisual(lastKnownHp); // Gambar 5 hati awal sesuai HP
        }

        // Berlangganan event sampah dari script teman agar UI bisa bunyi & munculin Toast.
        if (trashCollector != null)
        {
            trashCollector.OnTrashCollected += HandleTrashCollected;
            trashCollector.OnClassificationAnswered += HandleClassificationAnswered;
            trashCollector.OnClassificationTimeout += HandleClassificationTimeout;
        }
    }

    private void OnDestroy()
    {
        if (trashCollector != null)
        {
            trashCollector.OnTrashCollected -= HandleTrashCollected;
            trashCollector.OnClassificationAnswered -= HandleClassificationAnswered;
            trashCollector.OnClassificationTimeout -= HandleClassificationTimeout;
        }

        foreach (Sprite s in runtimeSprites)
            if (s != null) Destroy(s);
        runtimeSprites.Clear();
    }

    // Jalan tiap frame: animasi UI, sinkronisasi HP/hati, Toast checkpoint, dan tombol keyboard menu/Pause.
    private void Update()
    {
        UpdateIdleAnimations();
        UpdateHitFeedbackAndHearts();
        UpdateCheckpointToast();
        UpdateJourneyBoatMarker();
        UpdateClassificationTimerColor();

        // Navigasi keyboard saat Start Menu atau How To Play terbuka.
        if (isStartMenuOpen)
        {
            if (howToModal != null && howToModal.activeSelf)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return))
                {
                    GameSfx.PlayClick();
                    CloseHowToModal();
                }
                return;
            }
            HandleMenuNav(startEntries, ref startSel, KeyCode.DownArrow, KeyCode.S, KeyCode.UpArrow, KeyCode.W);
            return;
        }

        // Navigasi keyboard saat layar Victory / Game Over muncul.
        if (finishController != null && finishController.GameFinished)
        {
            if (!resultPopulated)
            {
                resultPopulated = true;
                PopulateResultScreen();
            }
            bool isWin = finishPanelObj != null && finishPanelObj.activeSelf;
            HandleMenuNav(isWin ? finishEntries : gameOverEntries, ref resultSel, KeyCode.RightArrow, KeyCode.D, KeyCode.LeftArrow, KeyCode.A);
            return;
        }
        else if (resultPopulated)
        {
            // Reset status hasil saat pemain respawn dari Game Over lewat checkpoint.
            resultPopulated = false;
            if (pauseButtonGroup != null) pauseButtonGroup.SetActive(true);
        }

        // Tombol ESC atau P untuk membuka/menutup Pause Menu.
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            GameSfx.PlayClick();
            TogglePause();
            return;
        }

        if (isPaused)
            HandleMenuNav(pauseEntries, ref pauseSel, KeyCode.DownArrow, KeyCode.S, KeyCode.UpArrow, KeyCode.W);
    }

    // =========================================================================
    // LIVE ANIMATION & FEEDBACK
    // =========================================================================

    private void UpdateIdleAnimations()
    {
        if (!isStartMenuOpen || startTitleRt == null) return;

        float t = Time.unscaledTime;
        startTitleRt.anchoredPosition = startTitleBasePos + new Vector2(0f, Mathf.Sin(t * 2.2f) * 5f);

        // Guard intro & pointerDown agar animasi tombol bernapas tidak menimpa efek klik/intro.
        if (!isStartIntroPlaying && !isPointerDownOnMenu && startSel >= 0 && startSel < startEntries.Count && startEntries[startSel].Button != null)
            startEntries[startSel].Button.transform.localScale = Vector3.one * (1.035f + Mathf.Sin(t * 4.5f) * 0.015f);
    }

    // Hitung nilai HP untuk 1 hati (ubah 5f jika ingin mengganti jumlah hati).
    private float GetHpPerHeart() => (boatHealth != null ? Mathf.Max(1, boatHealth.MaxHealth) : 100) / 5f; // 5f itu kayak 5 float untuk jumlah hatinya

    // Pantau perubahan HP kapal: nyalakan flash merah pinggir layar, getar panel HP, dan update gambar hati.
    private void UpdateHitFeedbackAndHearts()
    {
        if (boatHealth != null && boatHealth.CurrentHealth != lastKnownHp)
        {
            if (lastKnownHp >= 0 && boatHealth.CurrentHealth < lastKnownHp)
            {
                hitFlashTimer = 0.45f; // Durasi flash merah pinggir layar
                hpShakeTimer = 0.65f;  // Durasi getar kartu HP (seperti gempa)
                int lostIdx = Mathf.Clamp(Mathf.CeilToInt(boatHealth.CurrentHealth / GetHpPerHeart()), 0, 4); // 0, 4 itu jumlah indexnya berarti 5 kalo mau 10 berarti 9
                if (heartImages != null && heartImages[lostIdx] != null)
                    StartCoroutine(AnimatePopIn(heartImages[lostIdx].transform, 1.35f, 0.22f));
            }
            lastKnownHp = boatHealth.CurrentHealth;
            UpdateHeartsVisual(lastKnownHp);
        }

        if (hitEdgeImages != null && hitFlashTimer > 0f)
        {
            hitFlashTimer = Mathf.Max(0f, hitFlashTimer - Time.unscaledDeltaTime);
            Color c = new Color(0.88f, 0.20f, 0.18f, (hitFlashTimer / 0.45f) * 0.65f);
            for (int i = 0; i < hitEdgeImages.Length; i++) hitEdgeImages[i].color = c;
        }

        if (hpBadgeRt != null && hpShakeTimer > 0f)
        {
            hpShakeTimer = Mathf.Max(0f, hpShakeTimer - Time.unscaledDeltaTime);
            float ox = Mathf.Sin(Time.unscaledTime * 65f) * ((hpShakeTimer / 0.65f) * 18f);
            hpBadgeRt.anchoredPosition = hpShakeTimer > 0f ? hpBadgeBasePos + new Vector2(ox, 0f) : hpBadgeBasePos;
        }
    }

    // Ganti sprite tiap hati jadi penuh (merah) atau kosong sesuai sisa HP.
    private void UpdateHeartsVisual(int hp)
    {
        if (heartImages == null) return;
        int filled = Mathf.Clamp(Mathf.CeilToInt(hp / GetHpPerHeart()), 0, heartImages.Length);
        for (int i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] == null) continue;
            bool alive = i < filled;
            heartImages[i].sprite = alive ? sIconHeart : (sIconHeartEmpty ?? sIconHeart);
            heartImages[i].color = alive ? Color.white : new Color(1f, 1f, 1f, 0.72f);
        }
    }

    // Pantau pindah stage / respawn checkpoint lalu munculkan notifikasi Toast di atas layar.
    private void UpdateCheckpointToast()
    {
        if (checkpointManager == null || !checkpointManager.IsInitialized || isStartMenuOpen) return;

        if (checkpointManager.IsRespawning && !wasRespawning)
        {
            wasRespawning = true;
            ShowToast($"CHECKPOINT {checkpointManager.CurrentEnvironmentNumber}", CoralRed, sIconRestart);
        }
        else if (!checkpointManager.IsRespawning && wasRespawning)
        {
            wasRespawning = false;
        }

        if (checkpointManager.CurrentEnvironmentNumber > lastCheckpointEnv)
        {
            lastCheckpointEnv = checkpointManager.CurrentEnvironmentNumber;
            GameSfx.PlayStar();
            ShowToast($"CHECKPOINT {lastCheckpointEnv}", RiverBlue, sIconStar);
        }
    }

    // Geser ikon perahu kecil di bar perjalanan sesuai progres sampai finish.
    private void UpdateJourneyBoatMarker()
    {
        if (Time.timeScale <= 0f || journeyBoatMarkerRt == null || journeyFillImage == null) return;
        float x = -JourneyTrackWidth * 0.5f + Mathf.Clamp01(journeyFillImage.fillAmount) * JourneyTrackWidth;
        journeyBoatMarkerRt.anchoredPosition = new Vector2(x, Mathf.Sin(Time.unscaledTime * 4.5f) * 2f);
    }

    // Ubah warna bar waktu pilah sampah: hijau (>50%) -> kuning (>28%) -> merah (hampir habis).
    private void UpdateClassificationTimerColor()
    {
        if (timerBarFillImage == null || trashCollector == null || !trashCollector.IsClassifying) return;
        float r = timerBarFillImage.fillAmount;
        timerBarFillImage.color = r > 0.5f ? EcoGreen : (r > 0.28f ? SunnyGold : CoralRed);
    }

    // Event saat kapal mengambil sampah: bunyikan SFX ambil + animasi popup naik.
    private void HandleTrashCollected(string trashName, TrashCategory category)
    {
        GameSfx.PlayPick();
        if (classificationPanelRt != null) StartCoroutine(AnimateSlideUpPop(classificationPanelRt, 28f, -120f, 0.22f));
    }

    // Event saat pemain menjawab pilah sampah: catat statistik + SFX + Toast (+10% / -5%).
    private void HandleClassificationAnswered(bool isCorrect, TrashCategory selected, TrashCategory correct)
    {
        if (isCorrect) { correctCount++; GameSfx.PlayGood(); ShowToast("+10%", EcoGreen, sIconCheck); }
        else { wrongCount++; GameSfx.PlayBad(); ShowToast($"{correct}  -5%", CoralRed, sIconCross); }
    }

    // Event saat waktu pilah sampah habis: catat telat + SFX salah + Toast TIME UP.
    private void HandleClassificationTimeout(TrashCategory correct)
    {
        timeoutCount++;
        GameSfx.PlayBad();
        ShowToast("TIME UP  -5%", CoralRed, sIconWarning);
    }

    // =========================================================================
    // 1. HUD ATAS (KEJERNIHAN + PERJALANAN), HP KIRI, & POPUP KLASIFIKASI
    // =========================================================================

    // Rapikan HUD atas: judul KEJERNIHAN, bar air + 3 garis batas bintang, & track perjalanan perahu.
    private void StyleTopRiverHUD()
    {
        if (TryGetComponent(out UnityEngine.UI.Image hudImg))
            StyleFramedCard(gameObject, hudImg, 7f, 4f, new Vector2(0f, -6f));
        if (TryGetComponent(out RectTransform hudRt))
            SetRect(hudRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(680f, 126f));

        SetRect(CreateIcon(transform, "ClarityIcon", sIconStar, Color.white, new Vector2(28f, 28f)).GetComponent<RectTransform>(),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -15f), new Vector2(28f, 28f));

        if (transform.Find("KejernihanTitle") is Transform t && t.TryGetComponent(out TMP_Text titleTmp))
        {
            SetRect(t.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(62f, -13f), new Vector2(280f, 32f));
            ApplyUiFont(titleTmp, 23f, InkDark, 1.5f);
            titleTmp.text = "KEJERNIHAN";
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
        }

        if (transform.Find("KejernihanValue") is Transform v && v.TryGetComponent(out TMP_Text valTmp))
        {
            SetRect(v.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -10f), new Vector2(140f, 38f));
            ApplyDisplayFont(valTmp, 32f, RiverBlueDark, 1f);
            valTmp.alignment = TextAlignmentOptions.MidlineRight;
        }

        // Bar kejernihan + 3 garis penanda batas bintang (sinkron dengan RiverFinishController)
        if (transform.Find("KejernihanBarBG") is Transform clarityBg)
        {
            SetRect(clarityBg.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(624f, 24f));
            if (clarityBg.TryGetComponent(out UnityEngine.UI.Image cBg)) { ApplySliced(cBg, sBoxWhite, TrackDark, 12f); cBg.raycastTarget = false; }
            if (clarityBg.childCount > 0 && clarityBg.GetChild(0).TryGetComponent(out UnityEngine.UI.Image cFill))
            {
                InsetStretch(cFill.GetComponent<RectTransform>(), 3f);
                cFill.color = RiverBlue;
                cFill.raycastTarget = false;
            }

            float[] ticks = finishController != null
                ? new[] { finishController.OneStarMinClarity / 100f, finishController.TwoStarMinClarity / 100f, finishController.ThreeStarMinClarity / 100f }
                : new[] { 0.40f, 0.60f, 0.80f };
            foreach (float x in ticks)
            {
                GameObject tick = new GameObject($"StarTick_{Mathf.RoundToInt(x * 100)}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                tick.transform.SetParent(clarityBg, false);
                RectTransform tRt = tick.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(Mathf.Clamp01(x), 0f);
                tRt.anchorMax = new Vector2(Mathf.Clamp01(x), 1f);
                tRt.anchoredPosition = Vector2.zero;
                tRt.sizeDelta = new Vector2(3f, 5f);
                tick.GetComponent<UnityEngine.UI.Image>().color = SunnyGold;
                tick.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            }
        }

        // Track perjalanan + sub-Canvas agar animasi perahu tidak me-rebuild seluruh Canvas utama
        if (transform.Find("PerjalananBarBG") is Transform jBgTf)
        {
            SetRect(jBgTf.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-14f, -94f), new Vector2(JourneyTrackWidth, 10f));
            if (jBgTf.TryGetComponent(out UnityEngine.UI.Image jBg)) { jBg.sprite = null; jBg.color = TrackDark; jBg.raycastTarget = false; }
            if (jBgTf.childCount > 0 && jBgTf.GetChild(0).TryGetComponent(out UnityEngine.UI.Image jFill))
            {
                journeyFillImage = jFill;
                jFill.color = SunnyGold;
                jFill.raycastTarget = false;
            }
            if (jBgTf.GetComponent<Canvas>() == null) jBgTf.gameObject.AddComponent<Canvas>();

            journeyBoatMarkerRt = CreateIcon(jBgTf, "BoatProgressMarker", sBoatMarker ?? sIconArrow, InkDark, new Vector2(24f, 24f)).GetComponent<RectTransform>();
            journeyBoatMarkerRt.localRotation = Quaternion.Euler(0f, 0f, -90f);

            SetRect(CreateIcon(jBgTf, "FinishGoalIcon", sIconTrophy, GoldDeep, new Vector2(28f, 28f)).GetComponent<RectTransform>(),
                new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(28f, 28f));
        }
    }

    // Bangun kartu HP kiri atas (5 hati + teks HPText).
    private void StyleHPIndicator()
    {
        GameObject hpTextObj = GameObject.Find("HPText");
        if (hpTextObj == null) return;

        Canvas hpCanvas = hpTextObj.GetComponentInParent<Canvas>();
        if (hpCanvas != null && hpCanvas != mainCanvas && hpCanvas.TryGetComponent(out CanvasScaler scaler))
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        RectTransform hpRt = hpTextObj.GetComponent<RectTransform>();
        hpBadgeObj = new GameObject("HP_CilaPanel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        hpBadgeObj.transform.SetParent(hpRt.parent, false);
        hpBadgeObj.transform.SetSiblingIndex(hpRt.GetSiblingIndex());

        hpBadgeRt = hpBadgeObj.GetComponent<RectTransform>();
        hpBadgeBasePos = new Vector2(24f, -18f);
        SetRect(hpBadgeRt, new Vector2(0f, 1f), new Vector2(0f, 1f), hpBadgeBasePos, new Vector2(326f, 104f));
        StyleFramedCard(hpBadgeObj, hpBadgeObj.GetComponent<UnityEngine.UI.Image>(), 7f, 4f, new Vector2(0f, -6f));

        // Buat 5 ikon hati di dalam kartu HP (ubah angka 5 jika ingin mengubah jumlah hati).
        Transform heartRow = CreateRow(hpBadgeObj.transform, "HP_HeartsRow", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(276f, 38f), 12f); // ini untuk jarak hati biar tidak terlalu jauh
        heartImages = new UnityEngine.UI.Image[5]; // 5 itu mengikut jumlah nya misal in case game jumlahnya 5
        for (int i = 0; i < 5; i++) // ini juga untuk jumlahnya
            heartImages[i] = CreateIcon(heartRow, $"Heart_{i + 1}", sIconHeart, Color.white, new Vector2(36f, 36f)).GetComponent<UnityEngine.UI.Image>(); // vector itu bisa diganti jadi 24f biar pas

        // Jadikan HPText child kartu HP agar ikut bergetar serempak & otomatis ikut hide/show.
        hpTextObj.transform.SetParent(hpBadgeObj.transform, false);
        hpRt.anchorMin = Vector2.zero; hpRt.anchorMax = new Vector2(1f, 0f);
        hpRt.pivot = new Vector2(0.5f, 0f); hpRt.anchoredPosition = new Vector2(0f, 10f); hpRt.sizeDelta = new Vector2(0f, 36f);

        if (hpTextObj.TryGetComponent(out Text legacyText))
        {
            if (uiLegacyFont != null) legacyText.font = uiLegacyFont;
            legacyText.color = InkDark; legacyText.fontStyle = FontStyle.Bold;
            legacyText.fontSize = 24; legacyText.alignment = TextAnchor.MiddleCenter; legacyText.raycastTarget = false;
        }
    }

    // Rapikan Popup Klasifikasi bawah layar (nama sampah, timer bar, & 3 tombol: 1 ORGANIK, 2 ANORGANIK, 3 B3).
    private void StyleClassificationPopup()
    {
        Transform panel = mainCanvas != null ? mainCanvas.transform.Find("ClassificationPanel") : null;
        if (panel == null) return;

        classificationPanelRt = panel.GetComponent<RectTransform>();
        SetRect(classificationPanelRt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(900f, 224f));
        if (panel.TryGetComponent(out UnityEngine.UI.Image panelImg))
            StyleFramedCard(panel.gameObject, panelImg, 6.5f, 4f, new Vector2(0f, -8f));

        SetRect(CreateIcon(panel, "TrashSymbol", sIconTrash, GoldDeep, new Vector2(36f, 36f)).GetComponent<RectTransform>(),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -24f), new Vector2(36f, 36f));

        if (panel.Find("TrashNameText") is Transform tt && tt.TryGetComponent(out TMP_Text trashTmp))
        {
            RectTransform rt = tt.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0f, 1f); rt.anchoredPosition = new Vector2(82f, -19f); rt.sizeDelta = new Vector2(-116f, 44f);
            ApplyUiFont(trashTmp, 34f, InkDark, 0.5f);
            trashTmp.alignment = TextAlignmentOptions.MidlineLeft;
        }

        if (panel.Find("TimerBarBG") is Transform timerBg)
        {
            SetRect(timerBg.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(832f, 18f));
            if (timerBg.TryGetComponent(out UnityEngine.UI.Image tBg)) { ApplySliced(tBg, sBoxWhite, TrackDark, 12f); tBg.raycastTarget = false; }
            if (timerBg.childCount > 0 && timerBg.GetChild(0).TryGetComponent(out UnityEngine.UI.Image tFill))
            {
                timerBarFillImage = tFill;
                InsetStretch(tFill.GetComponent<RectTransform>(), 2f);
                tFill.color = EcoGreen; tFill.raycastTarget = false;
            }
        }

        string[] btnNames = { "BtnOrganik", "BtnAnorganik", "BtnB3" };
        string[] labels = { "ORGANIK", "ANORGANIK", "B3" };
        Sprite[] sprites = { sBtnGreen, sBtnBlue, sBtnWhite };
        Color[] tints = { Color.white, Color.white, CoralRed };
        Color[] badgeCols = { EcoGreen, RiverBlue, CoralRed };
        float[] xPos = { -282f, 0f, 282f };

        for (int i = 0; i < 3; i++)
        {
            Transform bTf = panel.Find(btnNames[i]);
            if (bTf == null || !bTf.TryGetComponent(out UnityEngine.UI.Button btn)) continue;

            // Ambil label asli sebelum menambah child KeyNum agar deterministik.
            TMP_Text tmp = btn.GetComponentInChildren<TMP_Text>(true);
            SetRect(bTf.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(xPos[i], 28f), new Vector2(266f, 86f));
            if (btn.TryGetComponent(out UnityEngine.UI.Image bImg)) ApplySliced(bImg, sprites[i], tints[i], 4.6f);
            btn.transition = Selectable.Transition.None;

            GameObject numBadge = new GameObject("KeyNum", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            numBadge.transform.SetParent(bTf, false);
            SetRect(numBadge.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 2f), new Vector2(46f, 46f));
            ApplySliced(numBadge.GetComponent<UnityEngine.UI.Image>(), sBoxWhite, BtnPaper, 10f);
            numBadge.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            CreateChildTmp(numBadge.transform, (i + 1).ToString(), 28f, badgeCols[i], TextAlignmentOptions.Center, true).characterSpacing = 0f;

            if (tmp != null)
            {
                tmp.gameObject.SetActive(true);
                ResetStretchRect(tmp.GetComponent<RectTransform>());
                ApplyUiFont(tmp, 24f, Color.white, 1.5f);
                tmp.text = labels[i]; tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.alignment = TextAlignmentOptions.MidlineLeft; tmp.margin = new Vector4(74f, 0f, 14f, 4f);
            }
            AttachHoverPressJuice(btn.gameObject);
        }
    }

    // =========================================================================
    // 2. LAYAR HASIL (VICTORY & GAME OVER)
    // =========================================================================

    // Bangun tampilan layar VICTORY (banner emas, 3 bintang, 6 kartu statistik, tombol RETRY & MENU).
    private void StyleFinishModal()
    {
        Transform panel = transform.Find("FinishPanel");
        if (panel == null) return;

        finishPanelObj = panel.gameObject;
        UnityEngine.UI.Button existingRestart = panel.GetComponentInChildren<UnityEngine.UI.Button>(true);
        HideSceneTextsUnder(panel);
        DetachModalToFullCanvas(panel.GetComponent<RectTransform>(), ScrimDark);

        RectTransform card = CreateModalCard(panel, "VICTORY!", sBannerOrange, Color.white, new Vector2(720f, 558f));
        Transform starRow = CreateRow(card, "CilaStarsRow", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(360f, 108f), 24f);
        finishStarImages = new UnityEngine.UI.Image[3];
        for (int i = 0; i < 3; i++)
            finishStarImages[i] = CreateIcon(starRow, $"Star_{i + 1}", sIconStarEmpty ?? sIconStar, Color.white, Vector2.one * (i == 1 ? 102f : 80f)).GetComponent<UnityEngine.UI.Image>();

        CreateDivider(card, 74f, 620f);
        finStatVals = BuildSymbolStatGrid(card, 12f);

        finishEntries.Clear();
        if (existingRestart != null)
        {
            existingRestart.transform.SetParent(card, false);
            SetRect(existingRestart.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-154f, -206f), new Vector2(284f, 68f));
            finishEntries.Add(DecorateNavButton(existingRestart, "RETRY", sBtnGreen, SoftDim, BrightHover, Color.white, sIconRestart, () => existingRestart.onClick.Invoke(), finishEntries, 0, true));
        }
        finishEntries.Add(CreateNavButton(card, "MENU", sBtnWhite, BtnPaper, BtnPaperHover, InkDark, new Vector2(154f, -206f), new Vector2(284f, 68f), ReturnToStartMenu, sIconHome, finishEntries, finishEntries.Count, true));
    }

    // Bangun tampilan layar GAME OVER (banner merah, alasan kalah HP HABIS/AIR KERUH, statistik, tombol RETRY & MENU).
    private void StyleGameOverModal()
    {
        Transform panel = transform.Find("GameOverPanel");
        if (panel == null) return;

        gameOverPanelObj = panel.gameObject;
        UnityEngine.UI.Button existingRestart = panel.GetComponentInChildren<UnityEngine.UI.Button>(true);
        HideSceneTextsUnder(panel);
        DetachModalToFullCanvas(panel.GetComponent<RectTransform>(), ScrimDark);

        RectTransform card = CreateModalCard(panel, "GAME OVER", sBannerRed, Color.white, new Vector2(720f, 526f));
        Transform statusRow = CreateRow(card, "OverStatus", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 144f), new Vector2(360f, 48f), 14f);
        overStatusIcon = CreateIcon(statusRow, "StatusIcon", sIconHeart, Color.white, new Vector2(38f, 38f)).GetComponent<UnityEngine.UI.Image>();

        GameObject stTxt = new GameObject("StatusText", typeof(RectTransform), typeof(TextMeshProUGUI));
        stTxt.transform.SetParent(statusRow, false);
        stTxt.GetComponent<RectTransform>().sizeDelta = new Vector2(230f, 44f);
        overStatusLabel = stTxt.GetComponent<TextMeshProUGUI>();
        ApplyDisplayFont(overStatusLabel, 36f, CoralRed, 1.5f);
        overStatusLabel.text = "HP HABIS"; overStatusLabel.alignment = TextAlignmentOptions.MidlineLeft;

        CreateDivider(card, 106f, 620f);
        overStatVals = BuildSymbolStatGrid(card, 34f);

        gameOverEntries.Clear();
        if (existingRestart != null)
        {
            existingRestart.transform.SetParent(card, false);
            SetRect(existingRestart.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-154f, -190f), new Vector2(284f, 68f));
            gameOverEntries.Add(DecorateNavButton(existingRestart, "RETRY", sBtnGreen, SoftDim, BrightHover, Color.white, sIconRestart, () => existingRestart.onClick.Invoke(), gameOverEntries, 0, true));
        }
        gameOverEntries.Add(CreateNavButton(card, "MENU", sBtnWhite, BtnPaper, BtnPaperHover, InkDark, new Vector2(154f, -190f), new Vector2(284f, 68f), ReturnToStartMenu, sIconHome, gameOverEntries, gameOverEntries.Count, true));
    }

    private TMP_Text[] BuildSymbolStatGrid(Transform card, float topY) => new[]
    {
        CreateStatTile(card, -210f, topY, sIconCheck, EcoGreen, "OK"),
        CreateStatTile(card, 0f, topY, sIconCross, CoralRed, "MISS"),
        CreateStatTile(card, 210f, topY, sIconWarning, GoldDeep, "LATE"),
        CreateStatTile(card, -210f, topY - 104f, sIconTrophy, RiverBlueDark, "AIR"),
        CreateStatTile(card, 0f, topY - 104f, sIconHeart, Color.white, "HP"),
        CreateStatTile(card, 210f, topY - 104f, sIconStar, Color.white, "BEST")
    };

    private TMP_Text CreateStatTile(Transform parent, float x, float y, Sprite icon, Color iconTint, string tag)
    {
        GameObject tile = new GameObject("Stat_" + tag, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        tile.transform.SetParent(parent, false);
        SetRect(tile.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(196f, 88f));
        ApplySliced(tile.GetComponent<UnityEngine.UI.Image>(), sBoxWhite, TileSoft, 10f);
        tile.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

        SetRect(CreateIcon(tile.transform, "Icon", icon, iconTint, new Vector2(36f, 36f)).GetComponent<RectTransform>(),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(36f, 36f));

        TMP_Text val = CreatePositionedTmp(tile.transform, "0", new Vector2(28f, 12f), new Vector2(126f, 36f), 32f, InkDark, TextAlignmentOptions.MidlineLeft, true);
        CreatePositionedTmp(tile.transform, tag, new Vector2(28f, -18f), new Vector2(126f, 22f), 15f, InkMuted, TextAlignmentOptions.MidlineLeft, false).characterSpacing = 2f;
        return val;
    }

    // Isi 6 kartu statistik, simpan rekor ke PlayerPrefs jika menang, dan putar animasi bintang.
    private void PopulateResultScreen()
    {
        if (pauseButtonGroup != null) pauseButtonGroup.SetActive(false);
        if (toastObj != null) toastObj.SetActive(false);
        if (classificationPanelRt != null) classificationPanelRt.gameObject.SetActive(false);

        int clarity = clarityUI != null ? Mathf.RoundToInt(clarityUI.CurrentClarity) : 0;
        int hp = boatHealth != null ? boatHealth.CurrentHealth : 0;
        int stars = finishController != null ? finishController.CalculateStars(clarity) : (clarity >= 80 ? 3 : clarity >= 60 ? 2 : clarity >= 40 ? 1 : 0);
        bool isWin = finishPanelObj != null && finishPanelObj.activeSelf;

        GameObject activeModal = isWin ? finishPanelObj : gameOverPanelObj;
        if (activeModal != null)
        {
            activeModal.transform.SetAsLastSibling();
            if (activeModal.transform.childCount > 0) StartCoroutine(AnimateModalOpen(activeModal, activeModal.transform.GetChild(0)));
        }

        if (isWin)
        {
            if (stars > PlayerPrefs.GetInt(BestStarsKey, 0)) PlayerPrefs.SetInt(BestStarsKey, stars);
            if (clarity > PlayerPrefs.GetInt(BestClarityKey, 0)) PlayerPrefs.SetInt(BestClarityKey, clarity);
            PlayerPrefs.Save();
        }

        string[] vals = { correctCount.ToString(), wrongCount.ToString(), timeoutCount.ToString(), clarity + "%", hp.ToString(), $"{PlayerPrefs.GetInt(BestStarsKey, 0)}/3" };
        TMP_Text[] targetVals = isWin ? finStatVals : overStatVals;
        if (targetVals != null)
            for (int i = 0; i < targetVals.Length && i < vals.Length; i++)
                if (targetVals[i] != null) targetVals[i].text = vals[i];

        resultSel = 0;
        if (isWin)
        {
            ApplyMenuSelectionVisuals(finishEntries, resultSel);
            StartCoroutine(AnimateFinishStars(stars));
        }
        else
        {
            bool hpEmpty = hp <= 0;
            if (overStatusLabel != null) overStatusLabel.text = hpEmpty ? "HP HABIS" : "AIR KERUH";
            if (overStatusIcon != null) { overStatusIcon.sprite = hpEmpty ? sIconHeart : sIconWarning; overStatusIcon.color = hpEmpty ? Color.white : CoralRed; }
            ApplyMenuSelectionVisuals(gameOverEntries, resultSel);
        }
    }

    private IEnumerator AnimateFinishStars(int earnedStars)
    {
        for (int i = 0; i < finishStarImages.Length; i++)
        {
            if (finishStarImages[i] == null) continue;
            if (i < earnedStars)
            {
                yield return new WaitForSecondsRealtime(0.24f);
                finishStarImages[i].sprite = sIconStar;
                GameSfx.PlayStar();
                StartCoroutine(AnimateStarSpinPop(finishStarImages[i].transform));
            }
            else
            {
                finishStarImages[i].sprite = sIconStarEmpty ?? sIconStar;
            }
        }
    }

    // =========================================================================
    // 3. HIT VIGNETTE, TOAST, PAUSE, HOW TO PLAY, & START MENU
    // =========================================================================

    private void BuildHitEdgesAndToast()
    {
        if (mainCanvas == null) return;

        hitEdgeImages = new UnityEngine.UI.Image[4];
        Vector2[] mins = { new Vector2(0, 1), Vector2.zero, Vector2.zero, new Vector2(1, 0) };
        Vector2[] maxs = { Vector2.one, new Vector2(1, 0), new Vector2(0, 1), Vector2.one };
        Vector2[] pivs = { new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 0.5f), new Vector2(1, 0.5f) };
        Vector2[] szs = { new Vector2(0, 16), new Vector2(0, 16), new Vector2(16, 0), new Vector2(16, 0) };

        for (int i = 0; i < 4; i++)
        {
            GameObject edge = new GameObject($"HitEdge_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            edge.transform.SetParent(mainCanvas.transform, false);
            RectTransform rt = edge.GetComponent<RectTransform>();
            rt.anchorMin = mins[i]; rt.anchorMax = maxs[i]; rt.pivot = pivs[i];
            rt.anchoredPosition = Vector2.zero; rt.sizeDelta = szs[i];
            hitEdgeImages[i] = edge.GetComponent<UnityEngine.UI.Image>();
            hitEdgeImages[i].color = Color.clear; hitEdgeImages[i].raycastTarget = false;
        }

        toastObj = new GameObject("Toast_Cila", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        toastObj.transform.SetParent(mainCanvas.transform, false);
        SetRect(toastObj.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -156f), new Vector2(290f, 56f));
        toastBg = toastObj.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(toastBg, sBtnWhite, EcoGreen, 5.2f); toastBg.raycastTarget = false;

        GameObject ic = CreateIcon(toastObj.transform, "ToastIcon", sIconCheck, Color.white, new Vector2(26f, 26f));
        SetRect(ic.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 2f), new Vector2(26f, 26f));
        toastIcon = ic.GetComponent<UnityEngine.UI.Image>();

        toastText = CreateChildTmp(toastObj.transform, "", 24f, Color.white, TextAlignmentOptions.Center, false);
        toastText.margin = new Vector4(36f, 0f, 14f, 3f);
        toastObj.SetActive(false);
    }

    // Tampilkan notifikasi kecil (Toast) di atas layar lalu sembunyikan otomatis setelah 1.35 detik.
    private void ShowToast(string message, Color bgColor, Sprite icon)
    {
        if (toastObj == null) return;
        toastText.text = message;
        toastBg.color = bgColor;
        if (toastIcon != null && icon != null) toastIcon.sprite = icon;
        toastObj.SetActive(true);
        toastObj.transform.SetAsLastSibling();
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(HideToastAfterDelay(1.35f));
    }

    private IEnumerator HideToastAfterDelay(float seconds)
    {
        StartCoroutine(AnimatePopIn(toastObj.transform, 0.72f, 0.18f));
        yield return new WaitForSecondsRealtime(seconds);
        if (toastObj != null) toastObj.SetActive(false);
        toastRoutine = null;
    }

    // Bangun tombol Pause kanan atas & jendela PAUSED (RESUME, RETRY, SFX, MENU, EXIT).
    private void BuildPauseSystem()
    {
        if (mainCanvas == null) return;

        pauseButtonGroup = new GameObject("PauseHudGroup", typeof(RectTransform));
        pauseButtonGroup.transform.SetParent(mainCanvas.transform, false);
        SetRect(pauseButtonGroup.GetComponent<RectTransform>(), Vector2.one, Vector2.one, new Vector2(-24f, -18f), new Vector2(80f, 108f));

        GameObject btnObj = new GameObject("Btn_Pause_Cila", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
        btnObj.transform.SetParent(pauseButtonGroup.transform, false);
        SetRect(btnObj.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(78f, 78f));
        UnityEngine.UI.Image bg = btnObj.GetComponent<UnityEngine.UI.Image>();
        bg.sprite = sCircleOrange; bg.color = Color.white; bg.preserveAspect = true;
        AddHardShadow(btnObj, new Vector2(0f, -4f));
        CreateIcon(btnObj.transform, "Icon", sIconPause, Color.white, new Vector2(30f, 30f));

        UnityEngine.UI.Button pBtn = btnObj.GetComponent<UnityEngine.UI.Button>();
        pBtn.transition = Selectable.Transition.None;
        pBtn.onClick.AddListener(TogglePause);
        AttachHoverPressJuice(btnObj);

        GameObject escBadge = new GameObject("EscHint", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        escBadge.transform.SetParent(pauseButtonGroup.transform, false);
        SetRect(escBadge.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(62f, 24f));
        ApplySliced(escBadge.GetComponent<UnityEngine.UI.Image>(), sBoxWhite, TrackDark, 14f);
        escBadge.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
        CreateChildTmp(escBadge.transform, "ESC", 14f, BtnPaper, TextAlignmentOptions.Center, false);

        pauseModal = CreateOverlay("PauseModal_Cila", ScrimDark);
        RectTransform card = CreateModalCard(pauseModal.transform, "PAUSED", sBannerOrange, Color.white, new Vector2(520f, 554f));

        pauseEntries.Clear();
        pauseEntries.Add(CreateNavButton(card, "RESUME", sBtnGreen, SoftDim, BrightHover, Color.white, new Vector2(0f, 142f), new Vector2(380f, 68f), TogglePause, sIconPlay, pauseEntries, 0));
        pauseEntries.Add(CreateNavButton(card, "RETRY", sBtnWhite, BtnPaper, BtnPaperHover, InkDark, new Vector2(0f, 60f), new Vector2(380f, 68f), RestartCurrentScene, sIconRestart, pauseEntries, 1));
        MenuEntry pSound = CreateNavButton(card, "SFX: ON", sBtnWhite, BtnPaper, BtnPaperHover, InkDark, new Vector2(0f, -22f), new Vector2(380f, 68f), OnToggleSoundClicked, sIconAudioOn, pauseEntries, 2);
        pauseSoundLabel = pSound.Button.GetComponentInChildren<TMP_Text>(true);
        pauseSoundIcon = pSound.Button.transform.Find("BtnIcon")?.GetComponent<UnityEngine.UI.Image>();
        pauseEntries.Add(pSound);
        pauseEntries.Add(CreateNavButton(card, "MENU", sBtnWhite, BtnPaper, BtnPaperHover, InkDark, new Vector2(0f, -104f), new Vector2(380f, 68f), ReturnToStartMenu, sIconHome, pauseEntries, 3));
        pauseEntries.Add(CreateNavButton(card, "EXIT", sBtnWhite, BtnPaper, BtnPaperHover, CoralRed, new Vector2(0f, -186f), new Vector2(380f, 68f), QuitGame, sIconExit, pauseEntries, 4));
        pauseModal.SetActive(false);
    }

    // Bangun jendela HOW TO PLAY (ikon tombol A/D, W/S, 1/2/3, ESC + pil aturan skor & HP).
    private void BuildHowToModal()
    {
        if (mainCanvas == null) return;

        howToModal = CreateOverlay("HowToModal_Cila", ScrimDark);
        RectTransform card = CreateModalCard(howToModal.transform, "HOW TO PLAY", sBannerBlue, Color.white, new Vector2(820f, 570f));

        AddHowToKeyRow(card, 160f, new[] { "key_a", "key_d" }, "Belok / Steer");
        AddHowToKeyRow(card, 98f, new[] { "key_w", "key_s" }, "Laju / Speed");
        AddHowToKeyRow(card, 36f, new[] { "key_1", "key_2", "key_3" }, "Organik  |  Anorganik  |  B3");
        AddHowToKeyRow(card, -26f, new[] { "key_escape" }, "Pause");
        CreateDivider(card, -72f, 720f);

        string starLbl = finishController != null
            ? $"{Mathf.RoundToInt(finishController.OneStarMinClarity)}/{Mathf.RoundToInt(finishController.TwoStarMinClarity)}/{Mathf.RoundToInt(finishController.ThreeStarMinClarity)}"
            : "40/60/80";
        CreateMiniRulePill(card, -276f, -132f, 164f, sIconCheck, EcoGreen, "+10%");
        CreateMiniRulePill(card, -100f, -132f, 164f, sIconCross, CoralRed, "-5%");
        CreateMiniRulePill(card, 76f, -132f, 164f, sIconHeart, Color.white, "-20 HP");
        CreateMiniRulePill(card, 268f, -132f, 196f, sIconStar, Color.white, starLbl);

        List<MenuEntry> dummy = new List<MenuEntry>();
        howToOkButtonTf = CreateNavButton(card, "OK", sBtnGreen, SoftDim, BrightHover, Color.white, new Vector2(0f, -218f), new Vector2(240f, 64f), CloseHowToModal, sIconCheck, dummy, 0).Button.transform;
        howToModal.SetActive(false);
    }

    private void AddHowToKeyRow(Transform parent, float y, string[] keyNames, string label)
    {
        GameObject row = new GameObject("KeyRow", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        SetRect(row.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(720f, 54f));

        for (int i = 0; i < keyNames.Length; i++)
            CreateIcon(row.transform, keyNames[i], LoadSimpleSprite(keyNames[i]), TrackDark, new Vector2(50f, 50f))
                .GetComponent<RectTransform>().anchoredPosition = new Vector2(-319f + i * 58f, 0f);

        CreatePositionedTmp(row.transform, label, new Vector2(96f, 0f), new Vector2(490f, 44f), 25f, InkDark, TextAlignmentOptions.MidlineLeft, false);
    }

    private void CreateMiniRulePill(Transform parent, float x, float y, float width, Sprite icon, Color iconTint, string valText)
    {
        GameObject pill = new GameObject("RulePill_" + valText, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        pill.transform.SetParent(parent, false);
        SetRect(pill.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(width, 66f));
        ApplySliced(pill.GetComponent<UnityEngine.UI.Image>(), sBoxWhite, TileSoft, 10f);
        pill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

        SetRect(CreateIcon(pill.transform, "Icon", icon, iconTint, new Vector2(30f, 30f)).GetComponent<RectTransform>(),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(30f, 30f));

        TMP_Text t = CreateChildTmp(pill.transform, valText, 21f, InkDark, TextAlignmentOptions.MidlineLeft, false);
        t.textWrappingMode = TextWrappingModes.NoWrap; t.margin = new Vector4(52f, 0f, 10f, 0f);
    }

    // Bangun Start Menu kiri layar (judul SUNGAI BERSIH, rekor bintang/air, tombol PLAY/HOW TO/SFX/EXIT).
    private void BuildStartMenu()
    {
        if (mainCanvas == null) return;
        if (skipStartMenuOnce)
        {
            skipStartMenuOnce = false; isStartMenuOpen = false;
            SetGameplayHudVisible(true); Time.timeScale = 1f;
            return;
        }

        // Sub-Canvas terpisah agar animasi idle Start Menu tidak me-rebuild seluruh Canvas utama.
        startMenuRoot = new GameObject("StartMenu_Cila", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        startMenuRoot.transform.SetParent(mainCanvas.transform, false);
        ResetStretchRect(startMenuRoot.GetComponent<RectTransform>());

        GameObject leftPanel = new GameObject("LeftBackdrop", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        leftPanel.transform.SetParent(startMenuRoot.transform, false);
        RectTransform lbRt = leftPanel.GetComponent<RectTransform>();
        lbRt.anchorMin = Vector2.zero; lbRt.anchorMax = new Vector2(0f, 1f);
        lbRt.pivot = new Vector2(0f, 0.5f); lbRt.anchoredPosition = Vector2.zero; lbRt.sizeDelta = new Vector2(560f, 0f);
        leftPanel.GetComponent<UnityEngine.UI.Image>().color = ScrimMenuLeft;
        leftPanel.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

        GameObject edge = new GameObject("RightAccentEdge", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        edge.transform.SetParent(leftPanel.transform, false);
        RectTransform ewRt = edge.GetComponent<RectTransform>();
        ewRt.anchorMin = new Vector2(1f, 0f); ewRt.anchorMax = Vector2.one;
        ewRt.pivot = new Vector2(1f, 0.5f); ewRt.sizeDelta = new Vector2(6f, 0f);
        edge.GetComponent<UnityEngine.UI.Image>().color = SunnyGold;
        edge.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

        GameObject center = new GameObject("MenuCenterGroup", typeof(RectTransform));
        center.transform.SetParent(leftPanel.transform, false);
        SetRect(center.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-4f, 0f), new Vector2(430f, 700f));

        TMP_Text title = CreatePositionedTmp(center.transform, "SUNGAI\nBERSIH", new Vector2(0f, 232f), new Vector2(430f, 210f), 94f, BtnPaper, TextAlignmentOptions.MidlineLeft, true);
        title.lineSpacing = -16f; title.characterSpacing = 2f;
        AddHardShadow(title.gameObject, new Vector2(5f, -7f));
        startTitleRt = title.GetComponent<RectTransform>();
        startTitleBasePos = startTitleRt.anchoredPosition;

        GameObject recPill = new GameObject("RecordPill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        recPill.transform.SetParent(center.transform, false);
        SetRect(recPill.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 92f), new Vector2(316f, 56f));
        ApplySliced(recPill.GetComponent<UnityEngine.UI.Image>(), sBoxWhite, TrackDark, 10f);
        recPill.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

        CreateIcon(recPill.transform, "RecStar", sIconStar, Color.white, new Vector2(32f, 32f)).GetComponent<RectTransform>().anchoredPosition = new Vector2(-118f, 0f);
        CreatePositionedTmp(recPill.transform, $"{PlayerPrefs.GetInt(BestStarsKey, 0)}/3", new Vector2(-58f, 0f), new Vector2(74f, 36f), 26f, BtnPaper, TextAlignmentOptions.MidlineLeft, true);
        CreateIcon(recPill.transform, "RecTrophy", sIconTrophy, SunnyGold, new Vector2(30f, 30f)).GetComponent<RectTransform>().anchoredPosition = new Vector2(22f, 0f);
        CreatePositionedTmp(recPill.transform, $"{PlayerPrefs.GetInt(BestClarityKey, 0)}%", new Vector2(88f, 0f), new Vector2(90f, 36f), 26f, BtnPaper, TextAlignmentOptions.MidlineLeft, true);

        startEntries.Clear();
        startEntries.Add(CreateNavButton(center.transform, "PLAY", sBtnGreen, SoftDim, BrightHover, Color.white, new Vector2(0f, -8f), new Vector2(420f, 74f), StartGameFromMenu, sIconPlay, startEntries, 0));
        startEntries.Add(CreateNavButton(center.transform, "HOW TO", sBtnWhite, BtnPaper, BtnPaperHover, InkDark, new Vector2(0f, -100f), new Vector2(420f, 74f), OpenHowToModal, sIconHelp, startEntries, 1));
        MenuEntry sSound = CreateNavButton(center.transform, "SFX: ON", sBtnWhite, BtnPaper, BtnPaperHover, InkDark, new Vector2(0f, -192f), new Vector2(420f, 74f), OnToggleSoundClicked, sIconAudioOn, startEntries, 2);
        startSoundLabel = sSound.Button.GetComponentInChildren<TMP_Text>(true);
        startSoundIcon = sSound.Button.transform.Find("BtnIcon")?.GetComponent<UnityEngine.UI.Image>();
        startEntries.Add(sSound);
        startEntries.Add(CreateNavButton(center.transform, "EXIT", sBtnWhite, BtnPaper, BtnPaperHover, CoralRed, new Vector2(0f, -284f), new Vector2(420f, 74f), QuitGame, sIconExit, startEntries, 3));

        isStartMenuOpen = true; startSel = 0;
        ApplyMenuSelectionVisuals(startEntries, startSel);
        SetGameplayHudVisible(false);
        Time.timeScale = 0f;
        startMenuRoot.transform.SetAsLastSibling();
        StartCoroutine(AnimateStartMenuIntro(lbRt));
    }

    private IEnumerator AnimateStartMenuIntro(RectTransform panelRt)
    {
        isStartIntroPlaying = true;
        if (panelRt != null)
        {
            for (float e = 0f; e < 0.28f; e += Time.unscaledDeltaTime)
            {
                float t = 1f - Mathf.Pow(1f - Mathf.Clamp01(e / 0.28f), 3f);
                panelRt.anchoredPosition = new Vector2(Mathf.Lerp(-560f, 0f, t), 0f);
                yield return null;
            }
            panelRt.anchoredPosition = Vector2.zero;
        }
        for (int i = 0; i < startEntries.Count; i++)
        {
            if (startEntries[i].Button != null) StartCoroutine(AnimatePopIn(startEntries[i].Button.transform, 0.85f, 0.16f));
            yield return new WaitForSecondsRealtime(0.05f);
        }
        yield return new WaitForSecondsRealtime(0.16f);
        isStartIntroPlaying = false;
    }

    private void SetGameplayHudVisible(bool visible)
    {
        if (TryGetComponent(out UnityEngine.UI.Image hudBg)) hudBg.enabled = visible;
        for (int i = 0; i < transform.childCount; i++)
        {
            GameObject c = transform.GetChild(i).gameObject;
            if (c != finishPanelObj && c != gameOverPanelObj) c.SetActive(visible);
        }
        if (hpBadgeObj != null) hpBadgeObj.SetActive(visible);
        if (pauseButtonGroup != null) pauseButtonGroup.SetActive(visible);
    }

    // =========================================================================
    // 4. NAVIGASI & AKSI MENU
    // =========================================================================

    // Navigasi tombol menu pakai keyboard (panah / WASD untuk geser, Enter / Space untuk klik).
    private void HandleMenuNav(List<MenuEntry> entries, ref int selected, KeyCode nextA, KeyCode nextB, KeyCode prevA, KeyCode prevB)
    {
        if (entries == null || entries.Count == 0) return;
        if (Input.GetKeyDown(nextA) || Input.GetKeyDown(nextB))
        {
            selected = (selected + 1) % entries.Count;
            GameSfx.PlayClick();
            ApplyMenuSelectionVisuals(entries, selected);
        }
        else if (Input.GetKeyDown(prevA) || Input.GetKeyDown(prevB))
        {
            selected = (selected - 1 + entries.Count) % entries.Count;
            GameSfx.PlayClick();
            ApplyMenuSelectionVisuals(entries, selected);
        }
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
        {
            GameSfx.PlayClick();
            entries[Mathf.Clamp(selected, 0, entries.Count - 1)].OnInvoke?.Invoke();
        }
    }

    private static void ApplyMenuSelectionVisuals(List<MenuEntry> entries, int selected)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            bool active = i == selected;
            if (entries[i].Background != null) entries[i].Background.color = active ? entries[i].HoverBg : entries[i].NormalBg;
            if (entries[i].ArrowObj != null) entries[i].ArrowObj.SetActive(active);
            if (entries[i].Button != null) entries[i].Button.transform.localScale = active ? Vector3.one * 1.035f : Vector3.one;
        }
    }

    // Tutup Start Menu, tampilkan HUD, dan jalankan waktu gameplay (Time.timeScale = 1).
    public void StartGameFromMenu()
    {
        if (!isStartMenuOpen) return;
        isStartMenuOpen = false;
        if (startMenuRoot != null) startMenuRoot.SetActive(false);
        if (howToModal != null) howToModal.SetActive(false);
        SetGameplayHudVisible(true);
        Time.timeScale = 1f;
    }

    private void OpenHowToModal()
    {
        if (howToModal == null) return;
        if (howToOkButtonTf != null) howToOkButtonTf.localScale = Vector3.one;
        howToModal.SetActive(true);
        howToModal.transform.SetAsLastSibling();
        StartCoroutine(AnimateModalOpen(howToModal, howToModal.transform.GetChild(0)));
    }

    private void CloseHowToModal()
    {
        if (howToOkButtonTf != null) howToOkButtonTf.localScale = Vector3.one;
        if (howToModal != null) howToModal.SetActive(false);
    }

    private void OnToggleSoundClicked() { GameSfx.ToggleSound(); RefreshSoundButtons(); }

    private void RefreshSoundButtons()
    {
        bool on = GameSfx.SoundEnabled;
        string txt = on ? "SFX: ON" : "SFX: OFF";
        Sprite ic = on ? sIconAudioOn : sIconAudioOff;
        if (startSoundLabel != null) startSoundLabel.text = txt;
        if (pauseSoundLabel != null) pauseSoundLabel.text = txt;
        if (startSoundIcon != null && ic != null) startSoundIcon.sprite = ic;
        if (pauseSoundIcon != null && ic != null) pauseSoundIcon.sprite = ic;
    }

    // Buka/tutup Pause Menu dan bekukan waktu gameplay (Time.timeScale = 0).
    public void TogglePause()
    {
        if (pauseModal == null || isStartMenuOpen) return;
        if (checkpointManager != null && checkpointManager.IsRespawning) return;

        isPaused = !isPaused;
        pauseModal.SetActive(isPaused);
        if (isPaused)
        {
            prePauseTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            RefreshSoundButtons();
            pauseSel = 0;
            ApplyMenuSelectionVisuals(pauseEntries, pauseSel);
            pauseModal.transform.SetAsLastSibling();
            StartCoroutine(AnimateModalOpen(pauseModal, pauseModal.transform.GetChild(0)));
        }
        else
        {
            Time.timeScale = prePauseTimeScale;
        }
    }

    // Aksi tombol RETRY di Pause: ulang dari checkpoint terakhir (atau reload scene jika controller tidak ada).
    private void RestartCurrentScene()
    {
        isPaused = false;
        if (pauseModal != null) pauseModal.SetActive(false);
        Time.timeScale = 1f;

        // Retry dari Pause kembali ke checkpoint terakhir, bukan mengulang dari Environment 01.
        RiverFinishController ctrl = finishController ?? FindFirstObjectByType<RiverFinishController>();
        if (ctrl != null) { ctrl.RetryFromCheckpoint(); return; }

        skipStartMenuOnce = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Aksi tombol MENU: muat ulang scene dari awal dengan Start Menu terbuka.
    private void ReturnToStartMenu()
    {
        skipStartMenuOnce = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Aksi tombol EXIT: hentikan Play Mode (di Editor) atau tutup aplikasi (di Build).
    private void QuitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // =========================================================================
    // 5. HELPER UI, ANIMASI, & LOADER ASET
    // =========================================================================

    private GameObject CreateOverlay(string name, Color scrim)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        obj.transform.SetParent(mainCanvas.transform, false);
        ResetStretchRect(obj.GetComponent<RectTransform>());
        obj.GetComponent<UnityEngine.UI.Image>().color = scrim;
        return obj;
    }

    private void DetachModalToFullCanvas(RectTransform modalRt, Color scrim)
    {
        if (mainCanvas == null || modalRt == null) return;
        modalRt.SetParent(mainCanvas.transform, false);
        ResetStretchRect(modalRt);
        if (modalRt.TryGetComponent(out UnityEngine.UI.Image img)) img.color = scrim;
    }

    private static void HideSceneTextsUnder(Transform root)
    {
        // includeInactive = true agar teks milik Button di panel non-aktif tidak ikut tersembunyi.
        foreach (TMP_Text tmp in root.GetComponentsInChildren<TMP_Text>(true))
            if (tmp.GetComponentInParent<UnityEngine.UI.Button>(true) == null) tmp.gameObject.SetActive(false);
    }

    private RectTransform CreateModalCard(Transform parent, string ribbonText, Sprite bannerSprite, Color ribbonTextColor, Vector2 size)
    {
        GameObject card = new GameObject("ModalCard", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        card.transform.SetParent(parent, false);
        RectTransform cardRt = card.GetComponent<RectTransform>();
        SetRect(cardRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        StyleFramedCard(card, card.GetComponent<UnityEngine.UI.Image>(), 6f, 4.5f, new Vector2(0f, -10f));

        GameObject ribbon = new GameObject("HeaderBanner", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        ribbon.transform.SetParent(card.transform, false);
        SetRect(ribbon.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(Mathf.Min(size.x - 40f, 480f), 116f));
        UnityEngine.UI.Image ribImg = ribbon.GetComponent<UnityEngine.UI.Image>();
        if (bannerSprite != null) { ribImg.sprite = bannerSprite; ribImg.preserveAspect = true; ribImg.color = Color.white; }
        else ribImg.color = SunnyGold;
        ribImg.raycastTarget = false;

        TMP_Text rTmp = CreateChildTmp(ribbon.transform, ribbonText, 38f, ribbonTextColor, TextAlignmentOptions.Center, true);
        rTmp.characterSpacing = 2.5f; rTmp.margin = new Vector4(0f, 0f, 0f, 18f);
        AddHardShadow(rTmp.gameObject, new Vector2(0f, -3f));
        return cardRt;
    }

    private MenuEntry CreateNavButton(Transform parent, string label, Sprite btnSprite, Color normalBg, Color hoverBg, Color textColor, Vector2 pos, Vector2 size, System.Action onClick, Sprite icon, List<MenuEntry> group, int idx, bool isResultGroup = false)
    {
        GameObject obj = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
        obj.transform.SetParent(parent, false);
        SetRect(obj.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        UnityEngine.UI.Button btn = obj.GetComponent<UnityEngine.UI.Button>();
        btn.onClick.AddListener(() => onClick?.Invoke());
        return DecorateNavButton(btn, label, btnSprite, normalBg, hoverBg, textColor, icon, onClick, group, idx, isResultGroup);
    }

    private MenuEntry DecorateNavButton(UnityEngine.UI.Button btn, string label, Sprite btnSprite, Color normalBg, Color hoverBg, Color textColor, Sprite icon, System.Action onClick, List<MenuEntry> group, int idx, bool isResultGroup)
    {
        UnityEngine.UI.Image img = btn.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(img, btnSprite, normalBg, 4.8f);
        btn.transition = Selectable.Transition.None;
        AddHardShadow(btn.gameObject, new Vector2(0f, -4f));

        GameObject arrow = CreateIcon(btn.transform, "SelectArrow", sIconArrow, btnSprite == sBtnGreen ? SunnyGold : GoldDeep, new Vector2(20f, 20f));
        SetRect(arrow.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-22f, 2f), new Vector2(20f, 20f));
        arrow.SetActive(false);

        if (icon != null && btn.transform.Find("BtnIcon") == null)
            SetRect(CreateIcon(btn.transform, "BtnIcon", icon, textColor, new Vector2(28f, 28f)).GetComponent<RectTransform>(),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 2f), new Vector2(28f, 28f));

        TMP_Text tmp = btn.GetComponentInChildren<TMP_Text>(true);
        if (tmp == null) tmp = CreateChildTmp(btn.transform, label, 26f, textColor, TextAlignmentOptions.Center, false);
        else { tmp.gameObject.SetActive(true); ResetStretchRect(tmp.GetComponent<RectTransform>()); }

        ApplyUiFont(tmp, 26f, textColor, 2f);
        tmp.text = label; tmp.textWrappingMode = TextWrappingModes.NoWrap; tmp.alignment = TextAlignmentOptions.Center;
        tmp.margin = icon != null ? new Vector4(36f, 0f, 28f, 4f) : new Vector4(14f, 0f, 14f, 4f);

        EventTrigger tr = btn.gameObject.GetComponent<EventTrigger>() ?? btn.gameObject.AddComponent<EventTrigger>();
        AddTrigger(tr, EventTriggerType.PointerEnter, () =>
        {
            bool changed = false;
            if (group == startEntries && startSel != idx) { startSel = idx; ApplyMenuSelectionVisuals(startEntries, startSel); changed = true; }
            else if (group == pauseEntries && pauseSel != idx) { pauseSel = idx; ApplyMenuSelectionVisuals(pauseEntries, pauseSel); changed = true; }
            else if (isResultGroup && resultSel != idx) { resultSel = idx; ApplyMenuSelectionVisuals(group, resultSel); changed = true; }
            else if (group.Count == 0) { btn.transform.localScale = Vector3.one * 1.04f; changed = true; }
            if (changed) GameSfx.PlayClick();
        });
        AddTrigger(tr, EventTriggerType.PointerExit, () => { isPointerDownOnMenu = false; if (group.Count == 0) btn.transform.localScale = Vector3.one; });
        AddTrigger(tr, EventTriggerType.PointerDown, () => { isPointerDownOnMenu = true; btn.transform.localScale = Vector3.one * 0.95f; GameSfx.PlayClick(); });
        AddTrigger(tr, EventTriggerType.PointerUp, () => { isPointerDownOnMenu = false; btn.transform.localScale = group.Count == 0 ? Vector3.one : Vector3.one * 1.035f; });

        return new MenuEntry { Button = btn, Background = img, ArrowObj = arrow, NormalBg = normalBg, HoverBg = hoverBg, OnInvoke = onClick };
    }

    private static void AttachHoverPressJuice(GameObject target)
    {
        EventTrigger tr = target.GetComponent<EventTrigger>() ?? target.AddComponent<EventTrigger>();
        AddTrigger(tr, EventTriggerType.PointerEnter, () => { target.transform.localScale = Vector3.one * 1.045f; GameSfx.PlayClick(); });
        AddTrigger(tr, EventTriggerType.PointerExit, () => target.transform.localScale = Vector3.one);
        AddTrigger(tr, EventTriggerType.PointerDown, () => { target.transform.localScale = Vector3.one * 0.94f; GameSfx.PlayClick(); });
        AddTrigger(tr, EventTriggerType.PointerUp, () => target.transform.localScale = Vector3.one * 1.045f);
    }

    private static void AddTrigger(EventTrigger trigger, EventTriggerType type, System.Action cb)
    {
        EventTrigger.Entry e = new EventTrigger.Entry { eventID = type };
        e.callback.AddListener(_ => cb());
        trigger.triggers.Add(e);
    }

    private IEnumerator AnimateModalOpen(GameObject overlay, Transform card)
    {
        UnityEngine.UI.Image scrim = overlay != null ? overlay.GetComponent<UnityEngine.UI.Image>() : null;
        float targetA = ScrimDark.a / 255f;
        for (float e = 0f; e < 0.20f; e += Time.unscaledDeltaTime)
        {
            float t = Mathf.Clamp01(e / 0.20f);
            if (scrim != null) { Color c = scrim.color; c.a = Mathf.Lerp(0f, targetA, t); scrim.color = c; }
            if (card != null) card.localScale = Vector3.one * Mathf.LerpUnclamped(0.76f, 1f, EaseOutBack(t, 1.4f));
            yield return null;
        }
        if (scrim != null) scrim.color = ScrimDark;
        if (card != null) card.localScale = Vector3.one;
    }

    private IEnumerator AnimatePopIn(Transform target, float fromScale = 0.80f, float dur = 0.16f)
    {
        if (target == null) yield break;
        for (float e = 0f; e < dur; e += Time.unscaledDeltaTime)
        {
            target.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, 1f, EaseOutBack(Mathf.Clamp01(e / dur), 1.2f));
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    private IEnumerator AnimateStarSpinPop(Transform target)
    {
        if (target == null) yield break;
        for (float e = 0f; e < 0.28f; e += Time.unscaledDeltaTime)
        {
            float t = Mathf.Clamp01(e / 0.28f);
            target.localScale = Vector3.one * Mathf.LerpUnclamped(0.2f, 1f, EaseOutBack(t, 1.6f));
            target.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-24f, 0f, t));
            yield return null;
        }
        target.localScale = Vector3.one; target.localRotation = Quaternion.identity;
    }

    private IEnumerator AnimateSlideUpPop(RectTransform target, float targetY, float startY, float dur)
    {
        if (target == null) yield break;
        for (float e = 0f; e < dur; e += Time.unscaledDeltaTime)
        {
            target.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(startY, targetY, EaseOutBack(Mathf.Clamp01(e / dur), 1.1f)));
            yield return null;
        }
        target.anchoredPosition = new Vector2(0f, targetY);
    }

    private static float EaseOutBack(float t, float overshoot) =>
        1f + (overshoot + 1f) * Mathf.Pow(t - 1f, 3f) + overshoot * Mathf.Pow(t - 1f, 2f);

    private static Transform CreateRow(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, float spacing)
    {
        GameObject row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(parent, false);
        SetRect(row.GetComponent<RectTransform>(), anchor, pivot, pos, size);
        HorizontalLayoutGroup hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter; hlg.spacing = spacing;
        hlg.childControlWidth = false; hlg.childControlHeight = false;
        return row.transform;
    }

    private static GameObject CreateIcon(Transform parent, string name, Sprite sprite, Color color, Vector2 size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        obj.transform.SetParent(parent, false);
        SetRect(obj.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
        UnityEngine.UI.Image img = obj.GetComponent<UnityEngine.UI.Image>();
        img.sprite = sprite; img.color = color; img.preserveAspect = true; img.raycastTarget = false;
        return obj;
    }

    private static void CreateDivider(Transform parent, float y, float width)
    {
        GameObject line = new GameObject("Divider", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        line.transform.SetParent(parent, false);
        SetRect(line.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(width, 2f));
        line.GetComponent<UnityEngine.UI.Image>().color = DividerCol;
        line.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
    }

    private TMP_Text CreateChildTmp(Transform parent, string text, float size, Color color, TextAlignmentOptions align, bool useDisplay)
    {
        GameObject obj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        ResetStretchRect(obj.GetComponent<RectTransform>());
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (useDisplay) ApplyDisplayFont(tmp, size, color, 1.5f); else ApplyUiFont(tmp, size, color, 1f);
        tmp.text = text; tmp.alignment = align;
        return tmp;
    }

    private TMP_Text CreatePositionedTmp(Transform parent, string text, Vector2 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align, bool useDisplay)
    {
        GameObject obj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        SetRect(obj.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (useDisplay) ApplyDisplayFont(tmp, fontSize, color, 1.2f); else ApplyUiFont(tmp, fontSize, color, 0.8f);
        tmp.text = text; tmp.alignment = align;
        return tmp;
    }

    private void ApplyDisplayFont(TMP_Text tmp, float size, Color color, float tracking) =>
        ApplyFont(tmp, displayFont, FontStyles.Normal, size, color, tracking);

    private void ApplyUiFont(TMP_Text tmp, float size, Color color, float tracking) =>
        ApplyFont(tmp, uiFont, FontStyles.Bold, size, color, tracking);

    private static void ApplyFont(TMP_Text tmp, TMP_FontAsset font, FontStyles style, float size, Color color, float tracking)
    {
        if (font != null) tmp.font = font;
        tmp.fontSize = size; tmp.fontStyle = style; tmp.color = color;
        tmp.characterSpacing = tracking; tmp.enableAutoSizing = false; tmp.raycastTarget = false;
    }

    private static void SetRect(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = pivot;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
    }

    private static void ResetStretchRect(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; rt.localScale = Vector3.one;
    }

    private static void InsetStretch(RectTransform rt, float inset)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
    }

    private static void ApplySliced(UnityEngine.UI.Image img, Sprite sprite, Color tint, float ppu = 1f)
    {
        if (sprite != null) { img.sprite = sprite; img.type = UnityEngine.UI.Image.Type.Sliced; img.pixelsPerUnitMultiplier = ppu; }
        img.color = tint;
    }

    private void StyleFramedCard(GameObject target, UnityEngine.UI.Image outerImg, float ppu, float borderPx, Vector2 shadowDist)
    {
        // Bingkai luar 9-slice + isi kertas inset menggantikan UI.Outline (6x lebih ringan & sudut rapi).
        ApplySliced(outerImg, sBoxWhite, CardBorder, ppu);
        outerImg.raycastTarget = false;
        AddHardShadow(target, shadowDist);

        Transform existing = target.transform.Find("CardBody");
        GameObject body = existing != null ? existing.gameObject : new GameObject("CardBody", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        body.transform.SetParent(target.transform, false);
        body.transform.SetAsFirstSibling();
        InsetStretch(body.GetComponent<RectTransform>(), borderPx);
        ApplySliced(body.GetComponent<UnityEngine.UI.Image>(), sBoxWhite, CardIvory, ppu + 0.8f);
        body.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
    }

    private static void AddHardShadow(GameObject target, Vector2 dist)
    {
        Shadow s = target.GetComponent<Shadow>() ?? target.AddComponent<Shadow>();
        s.effectColor = ShadowCol; s.effectDistance = dist;
    }

    private void EnsureInputModuleCompatible()
    {
#if ENABLE_INPUT_SYSTEM
        EventSystem es = FindFirstObjectByType<EventSystem>();
        if (es != null && es.TryGetComponent(out StandaloneInputModule oldMod))
        {
            Destroy(oldMod);
            es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
#endif
    }

    // Muat font Fredoka & LilitaOne dari Resources/Fonts/ (di-cache static biar tidak lag saat Retry).
    private void LoadFonts()
    {
        if (uiLegacyFont == null) uiLegacyFont = Resources.Load<Font>("Fonts/Fredoka-Bold");
        if (uiFont == null && uiLegacyFont != null) uiFont = TMP_FontAsset.CreateFontAsset(uiLegacyFont, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
        if (displayFont == null && Resources.Load<Font>("Fonts/LilitaOne-Regular") is Font disp)
            displayFont = TMP_FontAsset.CreateFontAsset(disp, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
        displayFont ??= Resources.Load<TMP_FontAsset>("Fonts & Materials/Anton SDF");
        uiFont ??= Resources.Load<TMP_FontAsset>("Fonts & Materials/Oswald Bold SDF");
    }

    // Muat seluruh gambar tombol, bingkai 9-slice, dan ikon dari Assets/Resources/UI/Cila/.
    private void LoadSprites()
    {
        sBoxWhite = LoadSlicedSprite("gui_box_white", new Vector4(200, 200, 200, 200));
        sBtnGreen = LoadSlicedSprite("gui_btn_green", new Vector4(170, 90, 170, 90));
        sBtnBlue = LoadSlicedSprite("gui_btn_blue", new Vector4(170, 90, 170, 90));
        sBtnWhite = LoadSlicedSprite("gui_btn_white", new Vector4(170, 90, 170, 90));

        sBannerOrange = LoadSimpleSprite("gui_banner_orange");
        sBannerRed = LoadSimpleSprite("gui_banner_red");
        sBannerBlue = LoadSimpleSprite("gui_banner_blue");
        sCircleOrange = LoadSimpleSprite("gui_circle_orange");

        sBoatMarker = LoadSimpleSprite("ui_boat_marker");
        sIconPause = LoadSimpleSprite("icon_pause");
        sIconHeart = LoadSimpleSprite("icon_heart");
        sIconHeartEmpty = LoadSimpleSprite("icon_heart_empty");
        sIconStar = LoadSimpleSprite("icon_star");
        sIconStarEmpty = LoadSimpleSprite("icon_star_empty");
        sIconAudioOn = LoadSimpleSprite("icon_audio_on");
        sIconAudioOff = LoadSimpleSprite("icon_audio_off");
        sIconHome = LoadSimpleSprite("icon_home");
        sIconRestart = LoadSimpleSprite("icon_restart");
        sIconHelp = LoadSimpleSprite("icon_help");
        sIconPlay = LoadSimpleSprite("icon_play");
        sIconTrophy = LoadSimpleSprite("icon_trophy");
        sIconArrow = LoadSimpleSprite("icon_arrow");
        sIconCheck = LoadSimpleSprite("icon_check");
        sIconCross = LoadSimpleSprite("icon_cross");
        sIconWarning = LoadSimpleSprite("icon_warning");
        sIconTrash = LoadSimpleSprite("icon_trash");
        sIconExit = LoadSimpleSprite("icon_exit");
    }

    private Sprite LoadSimpleSprite(string name) => LoadSlicedSprite(name, Vector4.zero);

    private Sprite LoadSlicedSprite(string name, Vector4 border)
    {
        Texture2D tex = Resources.Load<Texture2D>("UI/Cila/" + name);
        if (tex == null) return null;
        Sprite s = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        runtimeSprites.Add(s);
        return s;
    }
}


// =========================================================================
// CONTEKAN CEPAT: CilaPaperUITheme.cs (SELURUH UI/UX RUNTIME)
// =========================================================================
// Nempel di: Ditambahkan otomatis via kode (AddComponent) oleh RiverFinishController.cs saat Play
//            (supaya tidak perlu mengedit SampleScene.unity milik teman -> bebas konflik Git).
// Urutan jalan: ExecutionOrder +200 (jalan paling akhir setelah semua script gameplay siap).
// Aset UI     : Assets/Resources/UI/Cila/ (gambar) & Assets/Resources/Fonts/ (LilitaOne & Fredoka, di-cache static).
//
// Peta cepat bagian penting:
// - Update()                 : Input keyboard (ESC/P = Pause, Panah/WASD + Enter/Space = navigasi menu).
// - TogglePause()            : Bekukan waktu gameplay (Time.timeScale = 0f); animasi UI tetap jalan pakai unscaledDeltaTime.
// - StyleTopRiverHUD()       : Bar Kejernihan + 3 garis bintang (40/60/80) + track perjalanan (sub-Canvas terpisah).
// - StyleHPIndicator()       : Panel 5 hati di kiri atas + teks HPText.
// - StyleClassificationPopup : Tampilan 3 tombol (1 ORGANIK, 2 ANORGANIK, 3 B3) & timer bar.
// - PopulateResultScreen()   : Layar Victory / Game Over (6 kartu statistik, animasi bintang, simpan rekor PlayerPrefs).
//
// =========================================================================
// CARA UBAH JUMLAH HATI (MISAL JADI 10 HATI, ATAU N HATI)
// =========================================================================
// [LANGKAH 1] Ubah 3 tempat di file CilaPaperUITheme.cs ini:
// 1. GetHpPerHeart(): ubah pembagi "5f" -> "10f" (atau "Nf").
// 2. UpdateHitFeedbackAndHearts() (variabel lostIdx): ubah batas "4" -> "9" (rumus: N - 1).
// 3. StyleHPIndicator():
//    - Ubah "new UnityEngine.UI.Image[5]" -> "[10]" dan "i < 5" -> "i < 10".
//    - Khusus 8-10 hati, kecilkan spacing "12f" -> "4f" dan ukuran hati "36f" -> "24f"
//      agar 10 hati muat rapi di dalam kotak kartu HP (lebar 326px).
//
// [LANGKAH 2] Sesuaikan Inspector GameObject "Boat" -> komponen "Boat Health":
// - Pastikan Max Health = N x Damage Per Hit (untuk 10 hati: Max Health 100 & Damage 10, ATAU Max Health 200 & Damage 20).
//
// Cara Live-Edit cepat lainnya:
// - Ubah tombol Pause          : cari "KeyCode.Escape" di Update().
// - Ubah judul Start Menu      : cari "SUNGAI\nBERSIH" di BuildStartMenu().
// - Ubah teks Toast benar/salah: cari "HandleClassificationAnswered" / "HandleClassificationTimeout".
// - Ubah durasi Toast tampil   : cari "HideToastAfterDelay(1.35f)" di ShowToast().
