// UI Graphics: Penzilla Design (Basic GUI Bundle), SunGraphica, Game-Icons.net, Google Fonts (Lilita One & Fredoka)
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
    // Palet Eco-River Casual — cerah, bersih, hangat, kontras tinggi
    private static readonly Color CardIvory = new Color32(255, 250, 238, 255);     // #FFFAEE
    private static readonly Color CardBorder = new Color32(180, 132, 86, 255);     // #B48456
    private static readonly Color TileSoft = new Color32(246, 238, 220, 255);      // #F6EEDC
    private static readonly Color DividerCol = new Color32(218, 202, 174, 255);    // #DACAAE
    private static readonly Color TrackDark = new Color32(68, 52, 42, 255);        // #44342A
    private static readonly Color BtnPaper = new Color32(255, 252, 244, 255);      // #FFFCF4
    private static readonly Color BtnPaperHover = new Color32(255, 236, 176, 255); // #FFECB0
    private static readonly Color InkDark = new Color32(46, 36, 30, 255);          // #2E241E
    private static readonly Color InkMuted = new Color32(116, 98, 84, 255);        // #746254
    private static readonly Color EcoGreen = new Color32(45, 168, 84, 255);        // #2DA854
    private static readonly Color RiverBlue = new Color32(30, 146, 204, 255);      // #1E92CC
    private static readonly Color RiverBlueDark = new Color32(16, 110, 160, 255);  // #106EA0
    private static readonly Color CoralRed = new Color32(226, 66, 62, 255);        // #E2423E
    private static readonly Color SunnyGold = new Color32(250, 178, 24, 255);      // #FAB218
    private static readonly Color GoldDeep = new Color32(196, 122, 8, 255);        // #C47A08
    private static readonly Color ShadowCol = new Color32(34, 22, 16, 130);
    private static readonly Color ScrimDark = new Color32(14, 18, 24, 180);
    private static readonly Color ScrimMenuLeft = new Color32(22, 30, 38, 212);
    private static readonly Color BrightHover = new Color32(255, 255, 255, 255);
    private static readonly Color SoftDim = new Color32(236, 244, 238, 255);

    private const string BestStarsKey = "SB_BestStars";
    private const string BestClarityKey = "SB_BestClarity";

    private static bool skipStartMenuOnce;

    private readonly List<Sprite> runtimeSprites = new List<Sprite>();

    // Static HD Game Fonts (dibuat sekali seumur aplikasi, nol rebuild saat Retry/Menu!)
    private static TMP_FontAsset displayFont;
    private static TMP_FontAsset uiFont;
    private static Font uiLegacyFont;

    // HD Sprites (Penzilla Basic GUI + SunGraphica 4x + Game-Icons 512px)
    private Sprite sBoxWhite, sBtnGreen, sBtnBlue, sBtnWhite, sCircleOrange;
    private Sprite sBannerOrange, sBannerRed, sBannerBlue;
    private Sprite sBoatMarker;
    private Sprite sIconPause, sIconHeart, sIconHeartEmpty, sIconStar, sIconStarEmpty;
    private Sprite sIconAudioOn, sIconAudioOff, sIconHome, sIconRestart, sIconHelp;
    private Sprite sIconPlay, sIconTrophy, sIconArrow, sIconCheck, sIconCross, sIconWarning, sIconTrash, sIconExit;

    private Canvas mainCanvas;
    private RiverFinishController finishController;
    private RiverClarityUI clarityUI;
    private BoatHealth boatHealth;
    private BoatTrashCollector trashCollector;
    private EnvironmentCheckpointManager checkpointManager;
    private int lastCheckpointEnv = 1;
    private bool wasRespawning;

    // Gameplay HUD references
    private GameObject hpBadgeObj;
    private RectTransform hpBadgeRt;
    private Vector2 hpBadgeBasePos;
    private GameObject pauseButtonGroup;
    private RectTransform classificationPanelRt;
    private UnityEngine.UI.Image journeyFillImage;
    private RectTransform journeyBoatMarkerRt;
    private UnityEngine.UI.Image timerBarFillImage;
    private const float JourneyTrackWidth = 590f;

    // Modals & animated targets
    private GameObject startMenuRoot;
    private RectTransform startTitleRt;
    private Vector2 startTitleBasePos;
    private GameObject howToModal;
    private Transform howToOkButtonTf;
    private GameObject pauseModal;
    private GameObject finishPanelObj;
    private GameObject gameOverPanelObj;

    // Navigation groups (Keyboard + Mouse)
    private readonly List<MenuEntry> startEntries = new List<MenuEntry>();
    private readonly List<MenuEntry> pauseEntries = new List<MenuEntry>();
    private readonly List<MenuEntry> finishEntries = new List<MenuEntry>();
    private readonly List<MenuEntry> gameOverEntries = new List<MenuEntry>();
    private int startSel, pauseSel, resultSel;

    // Sound toggle refs
    private TMP_Text startSoundLabel, pauseSoundLabel;
    private UnityEngine.UI.Image startSoundIcon, pauseSoundIcon;

    // HP Hearts + Hit vignette + Shake
    private UnityEngine.UI.Image[] heartImages;
    private UnityEngine.UI.Image[] hitEdgeImages;
    private float hitFlashTimer;
    private float hpShakeTimer;
    private int lastKnownHp = -1;

    // Session stats
    private int correctCount;
    private int wrongCount;
    private int timeoutCount;

    // Result dynamic fields
    private UnityEngine.UI.Image[] finishStarImages;
    private TMP_Text overStatusLabel;
    private UnityEngine.UI.Image overStatusIcon;
    private TMP_Text finValOk, finValMiss, finValLate, finValAir, finValHp, finValBest;
    private TMP_Text overValOk, overValMiss, overValLate, overValAir, overValHp, overValBest;

    // Toast feedback
    private GameObject toastObj;
    private UnityEngine.UI.Image toastBg;
    private UnityEngine.UI.Image toastIcon;
    private TMP_Text toastText;
    private Coroutine toastRoutine;

    private bool isStartMenuOpen;
    private bool isStartIntroPlaying;
    private bool isPointerDownOnMenu;
    private bool isPaused;
    private bool resultPopulated;
    private float prePauseTimeScale = 1f;

    public static void SkipStartMenuOnNextLoad() => skipStartMenuOnce = true;

    private class MenuEntry
    {
        public UnityEngine.UI.Button Button;
        public UnityEngine.UI.Image Background;
        public GameObject ArrowObj;
        public Color NormalBg;
        public Color HoverBg;
        public System.Action OnInvoke;
    }

    private void Awake()
    {
        EnsureInputModuleCompatible();
        LoadFonts();
        LoadSprites();
    }

    private void Start()
    {
        finishController = GetComponent<RiverFinishController>() ?? FindFirstObjectByType<RiverFinishController>();
        clarityUI = GetComponent<RiverClarityUI>() ?? FindFirstObjectByType<RiverClarityUI>();
        boatHealth = FindFirstObjectByType<BoatHealth>();
        trashCollector = FindFirstObjectByType<BoatTrashCollector>();
        checkpointManager = FindFirstObjectByType<EnvironmentCheckpointManager>();
        mainCanvas = GetComponentInParent<Canvas>() ?? FindFirstObjectByType<Canvas>();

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
            UpdateHeartsVisual(lastKnownHp);
        }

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
        {
            if (s != null)
                Destroy(s);
        }
        runtimeSprites.Clear();
    }

    private void Update()
    {
        UpdateIdleAnimations();
        UpdateHitFeedbackAndHearts();
        UpdateCheckpointToast();
        UpdateJourneyBoatMarker();
        UpdateClassificationTimerColor();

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

            HandleVerticalMenuNav(startEntries, ref startSel);
            return;
        }

        if (finishController != null && finishController.GameFinished)
        {
            if (!resultPopulated)
            {
                resultPopulated = true;
                PopulateResultScreen();
            }

            bool isWin = finishPanelObj != null && finishPanelObj.activeSelf;
            HandleHorizontalMenuNav(isWin ? finishEntries : gameOverEntries, ref resultSel);
            return;
        }
        else if (resultPopulated)
        {
            // Reset state UI saat permainan dilanjutkan kembali lewat Retry Checkpoint
            resultPopulated = false;
            if (pauseButtonGroup != null)
                pauseButtonGroup.SetActive(true);
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            GameSfx.PlayClick();
            TogglePause();
            return;
        }

        if (isPaused)
            HandleVerticalMenuNav(pauseEntries, ref pauseSel);
    }

    // =========================================================================
    // LIVE & IDLE ANIMATIONS (UNSCALED TIME, HALUS 60FPS)
    // =========================================================================

    private void UpdateIdleAnimations()
    {
        float t = Time.unscaledTime;

        // Judul Start Menu mengapung lembut seperti perahu di atas air
        if (isStartMenuOpen && startTitleRt != null)
        {
            float bob = Mathf.Sin(t * 2.2f) * 5f;
            startTitleRt.anchoredPosition = startTitleBasePos + new Vector2(0f, bob);

            // Tombol terpilih bernapas halus (tidak bentrok dengan intro pop-in atau klik tekan)
            if (!isStartIntroPlaying && !isPointerDownOnMenu && startEntries.Count > 0 && startSel >= 0 && startSel < startEntries.Count && startEntries[startSel].Button != null)
            {
                float pulse = 1.035f + Mathf.Sin(t * 4.5f) * 0.015f;
                startEntries[startSel].Button.transform.localScale = Vector3.one * pulse;
            }
        }
    }

    private float GetHpPerHeart()
    {
        int maxHp = boatHealth != null ? Mathf.Max(1, boatHealth.MaxHealth) : 100;
        return maxHp / 5f;
    }

    private void UpdateHitFeedbackAndHearts()
    {
        if (boatHealth != null && boatHealth.CurrentHealth != lastKnownHp)
        {
            if (lastKnownHp >= 0 && boatHealth.CurrentHealth < lastKnownHp)
            {
                hitFlashTimer = 0.30f;
                hpShakeTimer = 0.28f;
                int lostIdx = Mathf.Clamp(Mathf.CeilToInt(boatHealth.CurrentHealth / GetHpPerHeart()), 0, 4);
                if (heartImages != null && lostIdx < heartImages.Length && heartImages[lostIdx] != null)
                    StartCoroutine(AnimatePopIn(heartImages[lostIdx].transform, 1.35f, 0.22f));
            }

            lastKnownHp = boatHealth.CurrentHealth;
            UpdateHeartsVisual(lastKnownHp);
        }

        if (hitEdgeImages != null && hitFlashTimer > 0f)
        {
            hitFlashTimer = Mathf.Max(0f, hitFlashTimer - Time.unscaledDeltaTime);
            float alpha = (hitFlashTimer / 0.30f) * 0.60f;
            Color c = new Color(0.88f, 0.20f, 0.18f, alpha);
            for (int i = 0; i < hitEdgeImages.Length; i++)
                hitEdgeImages[i].color = c;
        }

        if (hpBadgeRt != null && hpShakeTimer > 0f)
        {
            hpShakeTimer = Mathf.Max(0f, hpShakeTimer - Time.unscaledDeltaTime);
            float mag = (hpShakeTimer / 0.28f) * 7f;
            float ox = Mathf.Sin(Time.unscaledTime * 55f) * mag;
            hpBadgeRt.anchoredPosition = hpBadgeBasePos + new Vector2(ox, 0f);
            if (hpShakeTimer <= 0f)
                hpBadgeRt.anchoredPosition = hpBadgeBasePos;
        }
    }

    private void UpdateHeartsVisual(int hp)
    {
        if (heartImages == null)
            return;

        int filled = Mathf.Clamp(Mathf.CeilToInt(hp / GetHpPerHeart()), 0, heartImages.Length);
        for (int i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] == null)
                continue;

            bool alive = i < filled;
            heartImages[i].sprite = alive ? sIconHeart : (sIconHeartEmpty != null ? sIconHeartEmpty : sIconHeart);
            heartImages[i].color = alive ? Color.white : new Color(1f, 1f, 1f, 0.72f);
        }
    }

    private void UpdateCheckpointToast()
    {
        if (checkpointManager == null || !checkpointManager.IsInitialized || isStartMenuOpen)
            return;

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

    private void UpdateJourneyBoatMarker()
    {
        if (Time.timeScale <= 0f || journeyBoatMarkerRt == null || journeyFillImage == null)
            return;

        float p = Mathf.Clamp01(journeyFillImage.fillAmount);
        float bob = Mathf.Sin(Time.unscaledTime * 4.5f) * 2f;
        journeyBoatMarkerRt.anchoredPosition = new Vector2(-JourneyTrackWidth * 0.5f + p * JourneyTrackWidth, bob);
    }

    private void UpdateClassificationTimerColor()
    {
        if (timerBarFillImage == null || trashCollector == null || !trashCollector.IsClassifying)
            return;

        float ratio = timerBarFillImage.fillAmount;
        timerBarFillImage.color = ratio > 0.5f ? EcoGreen : (ratio > 0.28f ? SunnyGold : CoralRed);
    }

    private void HandleTrashCollected(string trashName, TrashCategory category)
    {
        GameSfx.PlayPick();
        if (classificationPanelRt != null)
            StartCoroutine(AnimateSlideUpPop(classificationPanelRt, 28f, -120f, 0.22f));
    }

    private void HandleClassificationAnswered(bool isCorrect, TrashCategory selected, TrashCategory correct)
    {
        if (isCorrect)
        {
            correctCount++;
            GameSfx.PlayGood();
            ShowToast("+10%", EcoGreen, sIconCheck);
        }
        else
        {
            wrongCount++;
            GameSfx.PlayBad();
            ShowToast($"{correct}  -5%", CoralRed, sIconCross);
        }
    }

    private void HandleClassificationTimeout(TrashCategory correct)
    {
        timeoutCount++;
        GameSfx.PlayBad();
        ShowToast("TIME UP  -5%", CoralRed, sIconWarning);
    }

    // =========================================================================
    // 1. TOP-CENTER HUD (CRISP HD CARD + ILLUSTRATED STAR & MEDAL)
    // =========================================================================

    private void StyleTopRiverHUD()
    {
        Transform hud = transform;
        if (hud.TryGetComponent(out UnityEngine.UI.Image hudImg))
            StyleFramedCard(hud.gameObject, hudImg, 7f, 4f, new Vector2(0f, -6f));

        if (hud.TryGetComponent(out RectTransform hudRt))
        {
            hudRt.anchorMin = new Vector2(0.5f, 1f);
            hudRt.anchorMax = new Vector2(0.5f, 1f);
            hudRt.pivot = new Vector2(0.5f, 1f);
            hudRt.anchoredPosition = new Vector2(0f, -18f);
            hudRt.sizeDelta = new Vector2(680f, 126f);
        }

        GameObject ico = CreateIcon(hud, "ClarityIcon", sIconStar, Color.white, new Vector2(28f, 28f));
        RectTransform icoRt = ico.GetComponent<RectTransform>();
        icoRt.anchorMin = new Vector2(0f, 1f);
        icoRt.anchorMax = new Vector2(0f, 1f);
        icoRt.pivot = new Vector2(0f, 1f);
        icoRt.anchoredPosition = new Vector2(26f, -15f);

        Transform title = hud.Find("KejernihanTitle");
        if (title != null && title.TryGetComponent(out TMP_Text titleTmp))
        {
            RectTransform rt = title.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(62f, -13f);
            rt.sizeDelta = new Vector2(280f, 32f);

            ApplyUiFont(titleTmp, 23f, InkDark, 1.5f);
            titleTmp.text = "KEJERNIHAN";
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
        }

        Transform val = hud.Find("KejernihanValue");
        if (val != null && val.TryGetComponent(out TMP_Text valTmp))
        {
            RectTransform rt = val.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-28f, -10f);
            rt.sizeDelta = new Vector2(140f, 38f);

            ApplyDisplayFont(valTmp, 32f, RiverBlueDark, 1f);
            valTmp.alignment = TextAlignmentOptions.MidlineRight;
        }

        Transform clarityBg = hud.Find("KejernihanBarBG");
        if (clarityBg != null)
        {
            RectTransform cRt = clarityBg.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 1f);
            cRt.anchorMax = new Vector2(0.5f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.anchoredPosition = new Vector2(0f, -52f);
            cRt.sizeDelta = new Vector2(624f, 24f);

            if (clarityBg.TryGetComponent(out UnityEngine.UI.Image cBg))
            {
                ApplySliced(cBg, sBoxWhite, TrackDark, 12f);
                cBg.raycastTarget = false;
            }

            if (clarityBg.childCount > 0 && clarityBg.GetChild(0).TryGetComponent(out UnityEngine.UI.Image cFill))
            {
                RectTransform fRt = cFill.GetComponent<RectTransform>();
                fRt.anchorMin = Vector2.zero;
                fRt.anchorMax = Vector2.one;
                fRt.offsetMin = new Vector2(3f, 3f);
                fRt.offsetMax = new Vector2(-3f, -3f);
                cFill.color = RiverBlue;
                cFill.raycastTarget = false;
            }

            float t1 = finishController != null ? finishController.OneStarMinClarity / 100f : 0.40f;
            float t2 = finishController != null ? finishController.TwoStarMinClarity / 100f : 0.60f;
            float t3 = finishController != null ? finishController.ThreeStarMinClarity / 100f : 0.80f;
            float[] thresholds = { Mathf.Clamp01(t1), Mathf.Clamp01(t2), Mathf.Clamp01(t3) };
            foreach (float t in thresholds)
            {
                GameObject tick = new GameObject($"StarTick_{Mathf.RoundToInt(t * 100)}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                tick.transform.SetParent(clarityBg, false);
                RectTransform tRt = tick.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(t, 0f);
                tRt.anchorMax = new Vector2(t, 1f);
                tRt.pivot = new Vector2(0.5f, 0.5f);
                tRt.anchoredPosition = Vector2.zero;
                tRt.sizeDelta = new Vector2(3f, 5f);
                UnityEngine.UI.Image tImg = tick.GetComponent<UnityEngine.UI.Image>();
                tImg.color = SunnyGold;
                tImg.raycastTarget = false;
            }
        }

        Transform journeyBg = hud.Find("PerjalananBarBG");
        if (journeyBg != null)
        {
            RectTransform jRt = journeyBg.GetComponent<RectTransform>();
            jRt.anchorMin = new Vector2(0.5f, 1f);
            jRt.anchorMax = new Vector2(0.5f, 1f);
            jRt.pivot = new Vector2(0.5f, 1f);
            jRt.anchoredPosition = new Vector2(-14f, -94f);
            jRt.sizeDelta = new Vector2(JourneyTrackWidth, 10f);

            if (journeyBg.TryGetComponent(out UnityEngine.UI.Image jBg))
            {
                jBg.sprite = null;
                jBg.color = TrackDark;
                jBg.raycastTarget = false;
            }

            if (journeyBg.childCount > 0 && journeyBg.GetChild(0).TryGetComponent(out UnityEngine.UI.Image jFill))
            {
                journeyFillImage = jFill;
                jFill.color = SunnyGold;
                jFill.raycastTarget = false;
            }

            // Isolasi sub-Canvas agar animasi ikon kapal tidak me-rebuild seluruh Canvas utama tiap frame
            if (journeyBg.GetComponent<Canvas>() == null)
                journeyBg.gameObject.AddComponent<Canvas>();

            GameObject boatIcon = CreateIcon(journeyBg, "BoatProgressMarker", sBoatMarker != null ? sBoatMarker : sIconArrow, InkDark, new Vector2(24f, 24f));
            journeyBoatMarkerRt = boatIcon.GetComponent<RectTransform>();
            journeyBoatMarkerRt.localRotation = Quaternion.Euler(0f, 0f, -90f);

            GameObject flagObj = CreateIcon(journeyBg, "FinishGoalIcon", sIconTrophy, GoldDeep, new Vector2(28f, 28f));
            RectTransform flRt = flagObj.GetComponent<RectTransform>();
            flRt.anchorMin = new Vector2(1f, 0.5f);
            flRt.anchorMax = new Vector2(1f, 0.5f);
            flRt.pivot = new Vector2(0f, 0.5f);
            flRt.anchoredPosition = new Vector2(8f, 0f);
        }
    }

    // =========================================================================
    // 2. TOP-LEFT HP PANEL (ILLUSTRATED GLOSSY HEARTS + HIT SHAKE)
    // =========================================================================

    private void StyleHPIndicator()
    {
        GameObject hpTextObj = GameObject.Find("HPText");
        if (hpTextObj == null)
            return;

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
        hpBadgeRt.anchorMin = new Vector2(0f, 1f);
        hpBadgeRt.anchorMax = new Vector2(0f, 1f);
        hpBadgeRt.pivot = new Vector2(0f, 1f);
        hpBadgeBasePos = new Vector2(24f, -18f);
        hpBadgeRt.anchoredPosition = hpBadgeBasePos;
        hpBadgeRt.sizeDelta = new Vector2(326f, 104f);

        UnityEngine.UI.Image outerImg = hpBadgeObj.GetComponent<UnityEngine.UI.Image>();
        StyleFramedCard(hpBadgeObj, outerImg, 7f, 4f, new Vector2(0f, -6f));

        GameObject heartRow = new GameObject("HP_HeartsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        heartRow.transform.SetParent(hpBadgeObj.transform, false);
        RectTransform hrRt = heartRow.GetComponent<RectTransform>();
        hrRt.anchorMin = new Vector2(0.5f, 1f);
        hrRt.anchorMax = new Vector2(0.5f, 1f);
        hrRt.pivot = new Vector2(0.5f, 1f);
        hrRt.anchoredPosition = new Vector2(0f, -18f);
        hrRt.sizeDelta = new Vector2(276f, 38f);

        HorizontalLayoutGroup hlg = heartRow.GetComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = 12f;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        heartImages = new UnityEngine.UI.Image[5];
        for (int i = 0; i < 5; i++)
        {
            GameObject hObj = CreateIcon(heartRow.transform, $"Heart_{i + 1}", sIconHeart, Color.white, new Vector2(36f, 36f));
            heartImages[i] = hObj.GetComponent<UnityEngine.UI.Image>();
        }

        // Jadikan HPText child dari HP_CilaPanel agar ikut bergetar serempak & otomatis ikut hide/show
        hpTextObj.transform.SetParent(hpBadgeObj.transform, false);
        hpRt.anchorMin = new Vector2(0f, 0f);
        hpRt.anchorMax = new Vector2(1f, 0f);
        hpRt.pivot = new Vector2(0.5f, 0f);
        hpRt.anchoredPosition = new Vector2(0f, 10f);
        hpRt.sizeDelta = new Vector2(0f, 36f);

        if (hpTextObj.TryGetComponent(out Text legacyText))
        {
            if (uiLegacyFont != null)
                legacyText.font = uiLegacyFont;
            legacyText.color = InkDark;
            legacyText.fontStyle = FontStyle.Bold;
            legacyText.fontSize = 24;
            legacyText.alignment = TextAnchor.MiddleCenter;
            legacyText.raycastTarget = false;
        }
    }

    // =========================================================================
    // 3. POPUP KLASIFIKASI (GLOSSY BUTTONS + SLIDE-UP SPRING ANIMATION)
    // =========================================================================

    private void StyleClassificationPopup()
    {
        if (mainCanvas == null)
            return;

        Transform panel = mainCanvas.transform.Find("ClassificationPanel");
        if (panel == null)
            return;

        classificationPanelRt = panel.GetComponent<RectTransform>();
        classificationPanelRt.anchorMin = new Vector2(0.5f, 0f);
        classificationPanelRt.anchorMax = new Vector2(0.5f, 0f);
        classificationPanelRt.pivot = new Vector2(0.5f, 0f);
        classificationPanelRt.anchoredPosition = new Vector2(0f, 28f);
        classificationPanelRt.sizeDelta = new Vector2(900f, 224f);

        if (panel.TryGetComponent(out UnityEngine.UI.Image panelImg))
            StyleFramedCard(panel.gameObject, panelImg, 6.5f, 4f, new Vector2(0f, -8f));

        GameObject trashIco = CreateIcon(panel, "TrashSymbol", sIconTrash, GoldDeep, new Vector2(36f, 36f));
        RectTransform tiRt = trashIco.GetComponent<RectTransform>();
        tiRt.anchorMin = new Vector2(0f, 1f);
        tiRt.anchorMax = new Vector2(0f, 1f);
        tiRt.pivot = new Vector2(0f, 1f);
        tiRt.anchoredPosition = new Vector2(34f, -24f);

        Transform trashTxtTf = panel.Find("TrashNameText");
        if (trashTxtTf != null && trashTxtTf.TryGetComponent(out TMP_Text trashTmp))
        {
            RectTransform rt = trashTxtTf.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(82f, -19f);
            rt.sizeDelta = new Vector2(-116f, 44f);

            ApplyUiFont(trashTmp, 34f, InkDark, 0.5f);
            trashTmp.alignment = TextAlignmentOptions.MidlineLeft;
        }

        Transform timerBg = panel.Find("TimerBarBG");
        if (timerBg != null)
        {
            RectTransform tRt = timerBg.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 1f);
            tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -74f);
            tRt.sizeDelta = new Vector2(832f, 18f);

            if (timerBg.TryGetComponent(out UnityEngine.UI.Image tBgImg))
            {
                ApplySliced(tBgImg, sBoxWhite, TrackDark, 12f);
                tBgImg.raycastTarget = false;
            }

            if (timerBg.childCount > 0 && timerBg.GetChild(0).TryGetComponent(out UnityEngine.UI.Image tFill))
            {
                timerBarFillImage = tFill;
                RectTransform fRt = tFill.GetComponent<RectTransform>();
                fRt.anchorMin = Vector2.zero;
                fRt.anchorMax = Vector2.one;
                fRt.offsetMin = new Vector2(2f, 2f);
                fRt.offsetMax = new Vector2(-2f, -2f);
                tFill.color = EcoGreen;
                tFill.raycastTarget = false;
            }
        }

        string[] btnNames = { "BtnOrganik", "BtnAnorganik", "BtnB3" };
        string[] numLabels = { "1", "2", "3" };
        string[] catLabels = { "ORGANIK", "ANORGANIK", "B3" };
        Sprite[] catSprites = { sBtnGreen, sBtnBlue, sBtnWhite };
        Color[] catTints = { Color.white, Color.white, CoralRed };
        Color[] badgeColors = { EcoGreen, RiverBlue, CoralRed };
        float[] xPos = { -282f, 0f, 282f };

        for (int i = 0; i < 3; i++)
        {
            Transform bTf = panel.Find(btnNames[i]);
            if (bTf == null || !bTf.TryGetComponent(out UnityEngine.UI.Button btn))
                continue;

            TMP_Text tmp = btn.GetComponentInChildren<TMP_Text>(true);

            RectTransform bRt = bTf.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0f);
            bRt.anchorMax = new Vector2(0.5f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = new Vector2(xPos[i], 28f);
            bRt.sizeDelta = new Vector2(266f, 86f);

            if (btn.TryGetComponent(out UnityEngine.UI.Image bImg))
                ApplySliced(bImg, catSprites[i], catTints[i], 4.6f);
            btn.transition = Selectable.Transition.None;

            GameObject numBadge = new GameObject("KeyNum", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            numBadge.transform.SetParent(bTf, false);
            RectTransform nRt = numBadge.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0f, 0.5f);
            nRt.anchorMax = new Vector2(0f, 0.5f);
            nRt.pivot = new Vector2(0f, 0.5f);
            nRt.anchoredPosition = new Vector2(18f, 2f);
            nRt.sizeDelta = new Vector2(46f, 46f);
            UnityEngine.UI.Image nImg = numBadge.GetComponent<UnityEngine.UI.Image>();
            ApplySliced(nImg, sBoxWhite, BtnPaper, 10f);
            nImg.raycastTarget = false;

            TMP_Text numTmp = CreateChildTmp(numBadge.transform, numLabels[i], 28f, badgeColors[i], TextAlignmentOptions.Center, true);
            numTmp.characterSpacing = 0f;

            if (tmp != null)
            {
                tmp.gameObject.SetActive(true);
                ResetStretchRect(tmp.GetComponent<RectTransform>());
                ApplyUiFont(tmp, 24f, Color.white, 1.5f);
                tmp.text = catLabels[i];
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                tmp.margin = new Vector4(74f, 0f, 14f, 4f);
            }

            AttachHoverPressJuice(btn.gameObject);
        }
    }

    // =========================================================================
    // 4 & 5. LAYAR HASIL (VICTORY & GAME OVER) — HD BANNER + BINTANG SPIN-BOUNCE
    // =========================================================================

    private void StyleFinishModal()
    {
        Transform panel = transform.Find("FinishPanel");
        if (panel == null)
            return;

        finishPanelObj = panel.gameObject;
        UnityEngine.UI.Button existingRestart = panel.GetComponentInChildren<UnityEngine.UI.Button>(true);
        HideSceneTextsUnder(panel);

        DetachModalToFullCanvas(panel.GetComponent<RectTransform>(), ScrimDark);
        RectTransform card = CreateModalCard(panel, "VICTORY!", sBannerOrange, Color.white, new Vector2(720f, 558f));

        GameObject starRow = new GameObject("CilaStarsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        starRow.transform.SetParent(card, false);
        RectTransform srRt = starRow.GetComponent<RectTransform>();
        srRt.anchorMin = new Vector2(0.5f, 1f);
        srRt.anchorMax = new Vector2(0.5f, 1f);
        srRt.pivot = new Vector2(0.5f, 1f);
        srRt.anchoredPosition = new Vector2(0f, -72f);
        srRt.sizeDelta = new Vector2(360f, 108f);

        HorizontalLayoutGroup hlg = starRow.GetComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = 24f;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        finishStarImages = new UnityEngine.UI.Image[3];
        for (int i = 0; i < 3; i++)
        {
            float sz = i == 1 ? 102f : 80f;
            GameObject sObj = CreateIcon(starRow.transform, $"Star_{i + 1}", sIconStarEmpty != null ? sIconStarEmpty : sIconStar, Color.white, new Vector2(sz, sz));
            finishStarImages[i] = sObj.GetComponent<UnityEngine.UI.Image>();
        }

        CreateDivider(card, 74f, 620f);
        BuildSymbolStatGrid(card, 12f, out finValOk, out finValMiss, out finValLate, out finValAir, out finValHp, out finValBest);

        finishEntries.Clear();
        if (existingRestart != null)
        {
            existingRestart.transform.SetParent(card, false);
            finishEntries.Add(ConfigureBottomResultButton(existingRestart, "RETRY", sBtnGreen, SoftDim, BrightHover, Color.white, -154f, -206f, sIconRestart, () => existingRestart.onClick.Invoke(), finishEntries, 0, true));
        }
        finishEntries.Add(CreateNavButton(card, "MENU", sBtnWhite, BtnPaper, BtnPaperHover, InkDark, new Vector2(154f, -206f), new Vector2(284f, 68f), ReturnToStartMenu, sIconHome, finishEntries, finishEntries.Count, true));
    }

    private void StyleGameOverModal()
    {
        Transform panel = transform.Find("GameOverPanel");
        if (panel == null)
            return;

        gameOverPanelObj = panel.gameObject;
        UnityEngine.UI.Button existingRestart = panel.GetComponentInChildren<UnityEngine.UI.Button>(true);
        HideSceneTextsUnder(panel);

        DetachModalToFullCanvas(panel.GetComponent<RectTransform>(), ScrimDark);
        RectTransform card = CreateModalCard(panel, "GAME OVER", sBannerRed, Color.white, new Vector2(720f, 526f));

        GameObject statusRow = new GameObject("OverStatus", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        statusRow.transform.SetParent(card, false);
        RectTransform srRt = statusRow.GetComponent<RectTransform>();
        srRt.anchorMin = new Vector2(0.5f, 0.5f);
        srRt.anchorMax = new Vector2(0.5f, 0.5f);
        srRt.anchoredPosition = new Vector2(0f, 144f);
        srRt.sizeDelta = new Vector2(360f, 48f);

        HorizontalLayoutGroup shlg = statusRow.GetComponent<HorizontalLayoutGroup>();
        shlg.childAlignment = TextAnchor.MiddleCenter;
        shlg.spacing = 14f;
        shlg.childControlWidth = false;
        shlg.childControlHeight = false;

        GameObject stIco = CreateIcon(statusRow.transform, "StatusIcon", sIconHeart, Color.white, new Vector2(38f, 38f));
        overStatusIcon = stIco.GetComponent<UnityEngine.UI.Image>();

        GameObject stTxtObj = new GameObject("StatusText", typeof(RectTransform), typeof(TextMeshProUGUI));
        stTxtObj.transform.SetParent(statusRow.transform, false);
        stTxtObj.GetComponent<RectTransform>().sizeDelta = new Vector2(230f, 44f);
        overStatusLabel = stTxtObj.GetComponent<TextMeshProUGUI>();
        ApplyDisplayFont(overStatusLabel, 36f, CoralRed, 1.5f);
        overStatusLabel.text = "HP HABIS";
        overStatusLabel.alignment = TextAlignmentOptions.MidlineLeft;

        CreateDivider(card, 106f, 620f);
        BuildSymbolStatGrid(card, 34f, out overValOk, out overValMiss, out overValLate, out overValAir, out overValHp, out overValBest);

        gameOverEntries.Clear();
        if (existingRestart != null)
        {
            existingRestart.transform.SetParent(card, false);
            gameOverEntries.Add(ConfigureBottomResultButton(existingRestart, "RETRY", sBtnGreen, SoftDim, BrightHover, Color.white, -154f, -190f, sIconRestart, () => existingRestart.onClick.Invoke(), gameOverEntries, 0, true));
        }
        gameOverEntries.Add(CreateNavButton(card, "MENU", sBtnWhite, BtnPaper, BtnPaperHover, InkDark, new Vector2(154f, -190f), new Vector2(284f, 68f), ReturnToStartMenu, sIconHome, gameOverEntries, gameOverEntries.Count, true));
    }

    private void BuildSymbolStatGrid(Transform card, float topY, out TMP_Text vOk, out TMP_Text vMiss, out TMP_Text vLate, out TMP_Text vAir, out TMP_Text vHp, out TMP_Text vBest)
    {
        vOk = CreateStatTile(card, -210f, topY, sIconCheck, EcoGreen, "OK");
        vMiss = CreateStatTile(card, 0f, topY, sIconCross, CoralRed, "MISS");
        vLate = CreateStatTile(card, 210f, topY, sIconWarning, GoldDeep, "LATE");

        vAir = CreateStatTile(card, -210f, topY - 104f, sIconTrophy, RiverBlueDark, "AIR");
        vHp = CreateStatTile(card, 0f, topY - 104f, sIconHeart, Color.white, "HP");
        vBest = CreateStatTile(card, 210f, topY - 104f, sIconStar, Color.white, "BEST");
    }

    private TMP_Text CreateStatTile(Transform parent, float x, float y, Sprite icon, Color iconTint, string tag)
    {
        GameObject tile = new GameObject("Stat_" + tag, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        tile.transform.SetParent(parent, false);
        RectTransform rt = tile.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(196f, 88f);

        UnityEngine.UI.Image img = tile.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(img, sBoxWhite, TileSoft, 10f);
        img.raycastTarget = false;

        GameObject ico = CreateIcon(tile.transform, "Icon", icon, iconTint, new Vector2(36f, 36f));
        RectTransform iRt = ico.GetComponent<RectTransform>();
        iRt.anchorMin = new Vector2(0f, 0.5f);
        iRt.anchorMax = new Vector2(0f, 0.5f);
        iRt.pivot = new Vector2(0f, 0.5f);
        iRt.anchoredPosition = new Vector2(16f, 0f);

        TMP_Text val = CreatePositionedTmp(tile.transform, "0", new Vector2(28f, 12f), new Vector2(126f, 36f), 32f, InkDark, TextAlignmentOptions.MidlineLeft, true);
        TMP_Text sub = CreatePositionedTmp(tile.transform, tag, new Vector2(28f, -18f), new Vector2(126f, 22f), 15f, InkMuted, TextAlignmentOptions.MidlineLeft, false);
        sub.characterSpacing = 2f;
        return val;
    }

    private void PopulateResultScreen()
    {
        if (pauseButtonGroup != null) pauseButtonGroup.SetActive(false);
        if (toastObj != null) toastObj.SetActive(false);
        if (classificationPanelRt != null) classificationPanelRt.gameObject.SetActive(false);

        int clarity = clarityUI != null ? Mathf.RoundToInt(clarityUI.CurrentClarity) : 0;
        int hp = boatHealth != null ? boatHealth.CurrentHealth : 0;
        int stars = finishController != null
            ? finishController.CalculateStars(clarity)
            : (clarity >= 80 ? 3 : (clarity >= 60 ? 2 : (clarity >= 40 ? 1 : 0)));
        bool isWin = finishPanelObj != null && finishPanelObj.activeSelf;

        GameObject activeModal = isWin ? finishPanelObj : gameOverPanelObj;
        if (activeModal != null)
        {
            activeModal.transform.SetAsLastSibling();
            if (activeModal.transform.childCount > 0)
                StartCoroutine(AnimateModalOpen(activeModal, activeModal.transform.GetChild(0)));
        }

        if (isWin)
        {
            if (stars > PlayerPrefs.GetInt(BestStarsKey, 0)) PlayerPrefs.SetInt(BestStarsKey, stars);
            if (clarity > PlayerPrefs.GetInt(BestClarityKey, 0)) PlayerPrefs.SetInt(BestClarityKey, clarity);
            PlayerPrefs.Save();
        }

        string bestStr = $"{PlayerPrefs.GetInt(BestStarsKey, 0)}/3";

        if (isWin)
        {
            SetStatValues(finValOk, finValMiss, finValLate, finValAir, finValHp, finValBest, clarity, hp, bestStr);
            resultSel = 0;
            ApplyMenuSelectionVisuals(finishEntries, resultSel);
            StartCoroutine(AnimateFinishStars(stars));
        }
        else
        {
            bool hpEmpty = hp <= 0;
            if (overStatusLabel != null)
                overStatusLabel.text = hpEmpty ? "HP HABIS" : "AIR KERUH";
            if (overStatusIcon != null)
            {
                overStatusIcon.sprite = hpEmpty ? sIconHeart : sIconWarning;
                overStatusIcon.color = hpEmpty ? Color.white : CoralRed;
            }

            SetStatValues(overValOk, overValMiss, overValLate, overValAir, overValHp, overValBest, clarity, hp, bestStr);
            resultSel = 0;
            ApplyMenuSelectionVisuals(gameOverEntries, resultSel);
        }
    }

    private void SetStatValues(TMP_Text vOk, TMP_Text vMiss, TMP_Text vLate, TMP_Text vAir, TMP_Text vHp, TMP_Text vBest, int clarity, int hp, string bestStr)
    {
        if (vOk != null) vOk.text = correctCount.ToString();
        if (vMiss != null) vMiss.text = wrongCount.ToString();
        if (vLate != null) vLate.text = timeoutCount.ToString();
        if (vAir != null) vAir.text = clarity + "%";
        if (vHp != null) vHp.text = hp.ToString();
        if (vBest != null) vBest.text = bestStr;
    }

    private IEnumerator AnimateFinishStars(int earnedStars)
    {
        for (int i = 0; i < finishStarImages.Length; i++)
        {
            if (finishStarImages[i] == null)
                continue;

            if (i < earnedStars)
            {
                yield return new WaitForSecondsRealtime(0.24f);
                finishStarImages[i].sprite = sIconStar;
                finishStarImages[i].color = Color.white;
                GameSfx.PlayStar();
                StartCoroutine(AnimateStarSpinPop(finishStarImages[i].transform));
            }
            else
            {
                finishStarImages[i].sprite = sIconStarEmpty != null ? sIconStarEmpty : sIconStar;
                finishStarImages[i].color = Color.white;
            }
        }
    }

    // =========================================================================
    // 6. HIT VIGNETTE & COMPACT SYMBOL TOAST
    // =========================================================================

    private void BuildHitEdgesAndToast()
    {
        if (mainCanvas == null)
            return;

        hitEdgeImages = new UnityEngine.UI.Image[4];
        Vector2[] mins = { new Vector2(0, 1), new Vector2(0, 0), new Vector2(0, 0), new Vector2(1, 0) };
        Vector2[] maxs = { new Vector2(1, 1), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        Vector2[] pivs = { new Vector2(0.5f, 1), new Vector2(0.5f, 0), new Vector2(0, 0.5f), new Vector2(1, 0.5f) };
        Vector2[] szs = { new Vector2(0, 16), new Vector2(0, 16), new Vector2(16, 0), new Vector2(16, 0) };

        for (int i = 0; i < 4; i++)
        {
            GameObject edge = new GameObject($"HitEdge_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            edge.transform.SetParent(mainCanvas.transform, false);
            RectTransform rt = edge.GetComponent<RectTransform>();
            rt.anchorMin = mins[i];
            rt.anchorMax = maxs[i];
            rt.pivot = pivs[i];
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = szs[i];
            UnityEngine.UI.Image img = edge.GetComponent<UnityEngine.UI.Image>();
            img.color = Color.clear;
            img.raycastTarget = false;
            hitEdgeImages[i] = img;
        }

        toastObj = new GameObject("Toast_Cila", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        toastObj.transform.SetParent(mainCanvas.transform, false);
        RectTransform tRt = toastObj.GetComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0.5f, 1f);
        tRt.anchorMax = new Vector2(0.5f, 1f);
        tRt.pivot = new Vector2(0.5f, 1f);
        tRt.anchoredPosition = new Vector2(0f, -156f);
        tRt.sizeDelta = new Vector2(290f, 56f);

        toastBg = toastObj.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(toastBg, sBtnWhite, EcoGreen, 5.2f);
        toastBg.raycastTarget = false;

        GameObject ic = CreateIcon(toastObj.transform, "ToastIcon", sIconCheck, Color.white, new Vector2(26f, 26f));
        RectTransform icRt = ic.GetComponent<RectTransform>();
        icRt.anchorMin = new Vector2(0f, 0.5f);
        icRt.anchorMax = new Vector2(0f, 0.5f);
        icRt.pivot = new Vector2(0f, 0.5f);
        icRt.anchoredPosition = new Vector2(22f, 2f);
        toastIcon = ic.GetComponent<UnityEngine.UI.Image>();

        toastText = CreateChildTmp(toastObj.transform, "", 24f, Color.white, TextAlignmentOptions.Center, false);
        toastText.margin = new Vector4(36f, 0f, 14f, 3f);
        toastObj.SetActive(false);
    }

    private void ShowToast(string message, Color bgColor, Sprite icon)
    {
        if (toastObj == null)
            return;

        toastText.text = message;
        toastBg.color = bgColor;
        if (toastIcon != null && icon != null)
            toastIcon.sprite = icon;
        toastObj.SetActive(true);
        toastObj.transform.SetAsLastSibling();

        if (toastRoutine != null)
            StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(HideToastAfterDelay(1.35f));
    }

    private IEnumerator HideToastAfterDelay(float seconds)
    {
        StartCoroutine(AnimatePopIn(toastObj.transform, 0.72f, 0.18f));
        yield return new WaitForSecondsRealtime(seconds);
        if (toastObj != null)
            toastObj.SetActive(false);
        toastRoutine = null;
    }

    // =========================================================================
    // 7. TOP-RIGHT PAUSE BUTTON (GLOSSY ORANGE CIRCLE) + MODAL PAUSED
    // =========================================================================

    private void BuildPauseSystem()
    {
        if (mainCanvas == null)
            return;

        pauseButtonGroup = new GameObject("PauseHudGroup", typeof(RectTransform));
        pauseButtonGroup.transform.SetParent(mainCanvas.transform, false);
        RectTransform gRt = pauseButtonGroup.GetComponent<RectTransform>();
        gRt.anchorMin = new Vector2(1f, 1f);
        gRt.anchorMax = new Vector2(1f, 1f);
        gRt.pivot = new Vector2(1f, 1f);
        gRt.anchoredPosition = new Vector2(-24f, -18f);
        gRt.sizeDelta = new Vector2(80f, 108f);

        GameObject btnObj = new GameObject("Btn_Pause_Cila", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
        btnObj.transform.SetParent(pauseButtonGroup.transform, false);
        RectTransform btnRt = btnObj.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.5f, 1f);
        btnRt.anchorMax = new Vector2(0.5f, 1f);
        btnRt.pivot = new Vector2(0.5f, 1f);
        btnRt.anchoredPosition = Vector2.zero;
        btnRt.sizeDelta = new Vector2(78f, 78f);

        UnityEngine.UI.Image bg = btnObj.GetComponent<UnityEngine.UI.Image>();
        bg.sprite = sCircleOrange;
        bg.color = Color.white;
        bg.preserveAspect = true;
        AddHardShadow(btnObj, new Vector2(0f, -4f));

        CreateIcon(btnObj.transform, "Icon", sIconPause, Color.white, new Vector2(30f, 30f));

        UnityEngine.UI.Button pBtn = btnObj.GetComponent<UnityEngine.UI.Button>();
        pBtn.transition = Selectable.Transition.None;
        pBtn.onClick.AddListener(TogglePause);
        AttachHoverPressJuice(btnObj);

        GameObject escBadge = new GameObject("EscHint", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        escBadge.transform.SetParent(pauseButtonGroup.transform, false);
        RectTransform ebRt = escBadge.GetComponent<RectTransform>();
        ebRt.anchorMin = new Vector2(0.5f, 0f);
        ebRt.anchorMax = new Vector2(0.5f, 0f);
        ebRt.pivot = new Vector2(0.5f, 0f);
        ebRt.anchoredPosition = Vector2.zero;
        ebRt.sizeDelta = new Vector2(62f, 24f);
        UnityEngine.UI.Image ebImg = escBadge.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(ebImg, sBoxWhite, TrackDark, 14f);
        ebImg.raycastTarget = false;
        CreateChildTmp(escBadge.transform, "ESC", 14f, BtnPaper, TextAlignmentOptions.Center, false);

        // Pause Modal
        pauseModal = new GameObject("PauseModal_Cila", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        pauseModal.transform.SetParent(mainCanvas.transform, false);
        ResetStretchRect(pauseModal.GetComponent<RectTransform>());
        pauseModal.GetComponent<UnityEngine.UI.Image>().color = ScrimDark;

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

    // =========================================================================
    // 8. MODAL HOW TO PLAY (KEYCAP KONTRAS + PILL 40/60/80 1 BARIS RAPI)
    // =========================================================================

    private void BuildHowToModal()
    {
        if (mainCanvas == null)
            return;

        howToModal = new GameObject("HowToModal_Cila", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        howToModal.transform.SetParent(mainCanvas.transform, false);
        ResetStretchRect(howToModal.GetComponent<RectTransform>());
        howToModal.GetComponent<UnityEngine.UI.Image>().color = ScrimDark;

        RectTransform card = CreateModalCard(howToModal.transform, "HOW TO PLAY", sBannerBlue, Color.white, new Vector2(820f, 570f));

        AddHowToKeyRow(card, 160f, new[] { "key_a", "key_d" }, "Belok / Steer");
        AddHowToKeyRow(card, 98f, new[] { "key_w", "key_s" }, "Laju / Speed");
        AddHowToKeyRow(card, 36f, new[] { "key_1", "key_2", "key_3" }, "Organik  |  Anorganik  |  B3");
        AddHowToKeyRow(card, -26f, new[] { "key_escape" }, "Pause");

        CreateDivider(card, -72f, 720f);

        string starThreshLabel = finishController != null
            ? $"{Mathf.RoundToInt(finishController.OneStarMinClarity)}/{Mathf.RoundToInt(finishController.TwoStarMinClarity)}/{Mathf.RoundToInt(finishController.ThreeStarMinClarity)}"
            : "40/60/80";

        CreateMiniRulePill(card, -276f, -132f, 164f, sIconCheck, EcoGreen, "+10%");
        CreateMiniRulePill(card, -100f, -132f, 164f, sIconCross, CoralRed, "-5%");
        CreateMiniRulePill(card, 76f, -132f, 164f, sIconHeart, Color.white, "-20 HP");
        CreateMiniRulePill(card, 268f, -132f, 196f, sIconStar, Color.white, starThreshLabel);

        List<MenuEntry> dummy = new List<MenuEntry>();
        MenuEntry okEntry = CreateNavButton(card, "OK", sBtnGreen, SoftDim, BrightHover, Color.white, new Vector2(0f, -218f), new Vector2(240f, 64f), CloseHowToModal, sIconCheck, dummy, 0);
        howToOkButtonTf = okEntry.Button != null ? okEntry.Button.transform : null;
        howToModal.SetActive(false);
    }

    private void AddHowToKeyRow(Transform parent, float y, string[] keyNames, string label)
    {
        GameObject row = new GameObject("KeyRow", typeof(RectTransform));
        row.transform.SetParent(parent, false);
        RectTransform rRt = row.GetComponent<RectTransform>();
        rRt.anchorMin = new Vector2(0.5f, 0.5f);
        rRt.anchorMax = new Vector2(0.5f, 0.5f);
        rRt.anchoredPosition = new Vector2(0f, y);
        rRt.sizeDelta = new Vector2(720f, 54f);

        float startX = -344f;
        for (int i = 0; i < keyNames.Length; i++)
        {
            Sprite ks = LoadSimpleSprite(keyNames[i]);
            GameObject kObj = CreateIcon(row.transform, keyNames[i], ks, TrackDark, new Vector2(50f, 50f));
            kObj.GetComponent<RectTransform>().anchoredPosition = new Vector2(startX + i * 58f + 25f, 0f);
        }

        CreatePositionedTmp(row.transform, label, new Vector2(96f, 0f), new Vector2(490f, 44f), 25f, InkDark, TextAlignmentOptions.MidlineLeft, false);
    }

    private void CreateMiniRulePill(Transform parent, float x, float y, float width, Sprite icon, Color iconTint, string valText)
    {
        GameObject pill = new GameObject("RulePill_" + valText, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        pill.transform.SetParent(parent, false);
        RectTransform rt = pill.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(width, 66f);

        UnityEngine.UI.Image img = pill.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(img, sBoxWhite, TileSoft, 10f);
        img.raycastTarget = false;

        GameObject ico = CreateIcon(pill.transform, "Icon", icon, iconTint, new Vector2(30f, 30f));
        RectTransform iRt = ico.GetComponent<RectTransform>();
        iRt.anchorMin = new Vector2(0f, 0.5f);
        iRt.anchorMax = new Vector2(0f, 0.5f);
        iRt.pivot = new Vector2(0f, 0.5f);
        iRt.anchoredPosition = new Vector2(14f, 0f);

        TMP_Text t = CreateChildTmp(pill.transform, valText, 21f, InkDark, TextAlignmentOptions.MidlineLeft, false);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.margin = new Vector4(52f, 0f, 10f, 0f);
    }

    // =========================================================================
    // 9. START MENU DENGAN ANIMASI MASUK SLIDE + STAGGER + FLOAT
    // =========================================================================

    private void BuildStartMenu()
    {
        if (mainCanvas == null)
            return;

        if (skipStartMenuOnce)
        {
            skipStartMenuOnce = false;
            isStartMenuOpen = false;
            SetGameplayHudVisible(true);
            Time.timeScale = 1f;
            return;
        }

        startMenuRoot = new GameObject("StartMenu_Cila", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        startMenuRoot.transform.SetParent(mainCanvas.transform, false);
        ResetStretchRect(startMenuRoot.GetComponent<RectTransform>());

        GameObject leftBackdrop = new GameObject("LeftBackdrop", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        leftBackdrop.transform.SetParent(startMenuRoot.transform, false);
        RectTransform lbRt = leftBackdrop.GetComponent<RectTransform>();
        lbRt.anchorMin = new Vector2(0f, 0f);
        lbRt.anchorMax = new Vector2(0f, 1f);
        lbRt.pivot = new Vector2(0f, 0.5f);
        lbRt.anchoredPosition = Vector2.zero;
        lbRt.sizeDelta = new Vector2(560f, 0f);
        UnityEngine.UI.Image lbImg = leftBackdrop.GetComponent<UnityEngine.UI.Image>();
        lbImg.color = ScrimMenuLeft;
        lbImg.raycastTarget = false;

        GameObject edgeAccent = new GameObject("RightAccentEdge", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        edgeAccent.transform.SetParent(leftBackdrop.transform, false);
        RectTransform ewRt = edgeAccent.GetComponent<RectTransform>();
        ewRt.anchorMin = new Vector2(1f, 0f);
        ewRt.anchorMax = new Vector2(1f, 1f);
        ewRt.pivot = new Vector2(1f, 0.5f);
        ewRt.sizeDelta = new Vector2(6f, 0f);
        UnityEngine.UI.Image ewImg = edgeAccent.GetComponent<UnityEngine.UI.Image>();
        ewImg.color = SunnyGold;
        ewImg.raycastTarget = false;

        GameObject centerGroup = new GameObject("MenuCenterGroup", typeof(RectTransform));
        centerGroup.transform.SetParent(leftBackdrop.transform, false);
        RectTransform cgRt = centerGroup.GetComponent<RectTransform>();
        cgRt.anchorMin = new Vector2(0.5f, 0.5f);
        cgRt.anchorMax = new Vector2(0.5f, 0.5f);
        cgRt.pivot = new Vector2(0.5f, 0.5f);
        cgRt.anchoredPosition = new Vector2(-4f, 0f);
        cgRt.sizeDelta = new Vector2(430f, 700f);

        // Hero Title Lilita One besar, bersih, dan mengapung lembut
        TMP_Text title = CreatePositionedTmp(centerGroup.transform, "SUNGAI\nBERSIH", new Vector2(0f, 232f), new Vector2(430f, 210f), 94f, BtnPaper, TextAlignmentOptions.MidlineLeft, true);
        title.lineSpacing = -16f;
        title.characterSpacing = 2f;
        AddHardShadow(title.gameObject, new Vector2(5f, -7f));
        startTitleRt = title.GetComponent<RectTransform>();
        startTitleBasePos = startTitleRt.anchoredPosition;

        int bestStars = PlayerPrefs.GetInt(BestStarsKey, 0);
        int bestClarity = PlayerPrefs.GetInt(BestClarityKey, 0);

        GameObject recPill = new GameObject("RecordPill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        recPill.transform.SetParent(centerGroup.transform, false);
        RectTransform recRt = recPill.GetComponent<RectTransform>();
        recRt.anchorMin = new Vector2(0f, 0.5f);
        recRt.anchorMax = new Vector2(0f, 0.5f);
        recRt.pivot = new Vector2(0f, 0.5f);
        recRt.anchoredPosition = new Vector2(0f, 92f);
        recRt.sizeDelta = new Vector2(316f, 56f);
        UnityEngine.UI.Image recImg = recPill.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(recImg, sBoxWhite, TrackDark, 10f);
        recImg.raycastTarget = false;

        GameObject rStar = CreateIcon(recPill.transform, "RecStar", sIconStar, Color.white, new Vector2(32f, 32f));
        rStar.GetComponent<RectTransform>().anchoredPosition = new Vector2(-118f, 0f);
        CreatePositionedTmp(recPill.transform, $"{bestStars}/3", new Vector2(-58f, 0f), new Vector2(74f, 36f), 26f, BtnPaper, TextAlignmentOptions.MidlineLeft, true);

        GameObject rTrophy = CreateIcon(recPill.transform, "RecTrophy", sIconTrophy, SunnyGold, new Vector2(30f, 30f));
        rTrophy.GetComponent<RectTransform>().anchoredPosition = new Vector2(22f, 0f);
        CreatePositionedTmp(recPill.transform, $"{bestClarity}%", new Vector2(88f, 0f), new Vector2(90f, 36f), 26f, BtnPaper, TextAlignmentOptions.MidlineLeft, true);

        startEntries.Clear();
        startEntries.Add(CreateNavButton(centerGroup.transform, "PLAY", sBtnGreen, SoftDim, BrightHover, Color.white, new Vector2(0f, -8f), new Vector2(420f, 74f), StartGameFromMenu, sIconPlay, startEntries, 0));
        startEntries.Add(CreateNavButton(centerGroup.transform, "HOW TO", sBtnWhite, BtnPaper, BtnPaperHover, InkDark, new Vector2(0f, -100f), new Vector2(420f, 74f), OpenHowToModal, sIconHelp, startEntries, 1));
        MenuEntry sSound = CreateNavButton(centerGroup.transform, "SFX: ON", sBtnWhite, BtnPaper, BtnPaperHover, InkDark, new Vector2(0f, -192f), new Vector2(420f, 74f), OnToggleSoundClicked, sIconAudioOn, startEntries, 2);
        startSoundLabel = sSound.Button.GetComponentInChildren<TMP_Text>(true);
        startSoundIcon = sSound.Button.transform.Find("BtnIcon")?.GetComponent<UnityEngine.UI.Image>();
        startEntries.Add(sSound);
        startEntries.Add(CreateNavButton(centerGroup.transform, "EXIT", sBtnWhite, BtnPaper, BtnPaperHover, CoralRed, new Vector2(0f, -284f), new Vector2(420f, 74f), QuitGame, sIconExit, startEntries, 3));

        isStartMenuOpen = true;
        startSel = 0;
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
            float elapsed = 0f;
            const float dur = 0.28f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / dur), 3f);
                panelRt.anchoredPosition = new Vector2(Mathf.Lerp(-560f, 0f, t), 0f);
                yield return null;
            }
            panelRt.anchoredPosition = Vector2.zero;
        }

        // Stagger pop-in tombol menu
        for (int i = 0; i < startEntries.Count; i++)
        {
            if (startEntries[i].Button != null)
                StartCoroutine(AnimatePopIn(startEntries[i].Button.transform, 0.85f, 0.16f));
            yield return new WaitForSecondsRealtime(0.05f);
        }

        yield return new WaitForSecondsRealtime(0.16f);
        isStartIntroPlaying = false;
    }

    private void SetGameplayHudVisible(bool visible)
    {
        if (TryGetComponent(out UnityEngine.UI.Image hudBg))
            hudBg.enabled = visible;
        for (int i = 0; i < transform.childCount; i++)
        {
            GameObject child = transform.GetChild(i).gameObject;
            if (child != finishPanelObj && child != gameOverPanelObj)
                child.SetActive(visible);
        }

        if (hpBadgeObj != null) hpBadgeObj.SetActive(visible);
        if (pauseButtonGroup != null) pauseButtonGroup.SetActive(visible);
    }

    // =========================================================================
    // NAVIGATION & ACTIONS
    // =========================================================================

    private void HandleVerticalMenuNav(List<MenuEntry> entries, ref int selected)
    {
        if (entries == null || entries.Count == 0)
            return;

        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
        {
            selected = (selected + 1) % entries.Count;
            GameSfx.PlayClick();
            ApplyMenuSelectionVisuals(entries, selected);
        }
        else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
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

    private void HandleHorizontalMenuNav(List<MenuEntry> entries, ref int selected)
    {
        if (entries == null || entries.Count == 0)
            return;

        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
        {
            selected = (selected + 1) % entries.Count;
            GameSfx.PlayClick();
            ApplyMenuSelectionVisuals(entries, selected);
        }
        else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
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
            MenuEntry e = entries[i];
            if (e.Background != null)
                e.Background.color = active ? e.HoverBg : e.NormalBg;
            if (e.ArrowObj != null)
                e.ArrowObj.SetActive(active);
            if (e.Button != null)
                e.Button.transform.localScale = active ? Vector3.one * 1.035f : Vector3.one;
        }
    }

    public void StartGameFromMenu()
    {
        if (!isStartMenuOpen)
            return;

        isStartMenuOpen = false;
        if (startMenuRoot != null) startMenuRoot.SetActive(false);
        if (howToModal != null) howToModal.SetActive(false);
        SetGameplayHudVisible(true);
        Time.timeScale = 1f;
    }

    private void OpenHowToModal()
    {
        if (howToModal == null)
            return;
        if (howToOkButtonTf != null)
            howToOkButtonTf.localScale = Vector3.one;
        howToModal.SetActive(true);
        howToModal.transform.SetAsLastSibling();
        StartCoroutine(AnimateModalOpen(howToModal, howToModal.transform.GetChild(0)));
    }

    private void CloseHowToModal()
    {
        if (howToOkButtonTf != null)
            howToOkButtonTf.localScale = Vector3.one;
        if (howToModal != null)
            howToModal.SetActive(false);
    }

    private void OnToggleSoundClicked()
    {
        GameSfx.ToggleSound();
        RefreshSoundButtons();
    }

    private void RefreshSoundButtons()
    {
        bool on = GameSfx.SoundEnabled;
        string text = on ? "SFX: ON" : "SFX: OFF";
        Sprite icon = on ? sIconAudioOn : sIconAudioOff;

        if (startSoundLabel != null) startSoundLabel.text = text;
        if (pauseSoundLabel != null) pauseSoundLabel.text = text;
        if (startSoundIcon != null && icon != null) startSoundIcon.sprite = icon;
        if (pauseSoundIcon != null && icon != null) pauseSoundIcon.sprite = icon;
    }

    public void TogglePause()
    {
        if (pauseModal == null || isStartMenuOpen)
            return;

        if (checkpointManager != null && checkpointManager.IsRespawning)
            return;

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

    private void RestartCurrentScene()
    {
        // Tutup Pause Menu terlebih dahulu.
        isPaused = false;

        if (pauseModal != null)
            pauseModal.SetActive(false);

        Time.timeScale = 1f;

        // Retry dari Pause Menu harus menggunakan checkpoint terakhir,
        // bukan memuat ulang scene dari Environment 01.
        RiverFinishController controller = finishController != null
            ? finishController
            : FindFirstObjectByType<RiverFinishController>();

        if (controller != null)
        {
            controller.RetryFromCheckpoint();
            return;
        }

        // Fallback jika RiverFinishController tidak ditemukan.
        skipStartMenuOnce = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void ReturnToStartMenu()
    {
        skipStartMenuOnce = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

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
    // UI BUILDERS & ANIMATION COROUTINES
    // =========================================================================

    private void DetachModalToFullCanvas(RectTransform modalRt, Color scrim)
    {
        if (mainCanvas == null || modalRt == null)
            return;

        modalRt.SetParent(mainCanvas.transform, false);
        ResetStretchRect(modalRt);
        if (modalRt.TryGetComponent(out UnityEngine.UI.Image img))
            img.color = scrim;
    }

    private static void HideSceneTextsUnder(Transform root)
    {
        foreach (TMP_Text tmp in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (tmp.GetComponentInParent<UnityEngine.UI.Button>(true) == null)
                tmp.gameObject.SetActive(false);
        }
    }

    private RectTransform CreateModalCard(Transform parent, string ribbonText, Sprite bannerSprite, Color ribbonTextColor, Vector2 size)
    {
        GameObject card = new GameObject("ModalCard", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        card.transform.SetParent(parent, false);
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.anchoredPosition = Vector2.zero;
        cardRt.sizeDelta = size;

        UnityEngine.UI.Image cardImg = card.GetComponent<UnityEngine.UI.Image>();
        StyleFramedCard(card, cardImg, 6f, 4.5f, new Vector2(0f, -10f));

        // Penzilla HD Banner Ribbon di puncak kartu
        GameObject ribbon = new GameObject("HeaderBanner", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        ribbon.transform.SetParent(card.transform, false);
        RectTransform ribRt = ribbon.GetComponent<RectTransform>();
        ribRt.anchorMin = new Vector2(0.5f, 1f);
        ribRt.anchorMax = new Vector2(0.5f, 1f);
        ribRt.pivot = new Vector2(0.5f, 0.5f);
        ribRt.anchoredPosition = new Vector2(0f, 4f);
        ribRt.sizeDelta = new Vector2(Mathf.Min(size.x - 40f, 480f), 116f);

        UnityEngine.UI.Image ribImg = ribbon.GetComponent<UnityEngine.UI.Image>();
        if (bannerSprite != null)
        {
            ribImg.sprite = bannerSprite;
            ribImg.type = UnityEngine.UI.Image.Type.Simple;
            ribImg.preserveAspect = true;
            ribImg.color = Color.white;
        }
        else
        {
            ribImg.color = SunnyGold;
        }
        ribImg.raycastTarget = false;

        TMP_Text rTmp = CreateChildTmp(ribbon.transform, ribbonText, 38f, ribbonTextColor, TextAlignmentOptions.Center, true);
        rTmp.characterSpacing = 2.5f;
        rTmp.margin = new Vector4(0f, 0f, 0f, 18f);
        AddHardShadow(rTmp.gameObject, new Vector2(0f, -3f));

        return cardRt;
    }

    private MenuEntry CreateNavButton(Transform parent, string label, Sprite btnSprite, Color normalBg, Color hoverBg, Color textColor, Vector2 pos, Vector2 size, System.Action onClick, Sprite icon, List<MenuEntry> group, int idx, bool isResultGroup = false)
    {
        GameObject btnObj = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        UnityEngine.UI.Button btn = btnObj.GetComponent<UnityEngine.UI.Button>();
        btn.onClick.AddListener(() => onClick?.Invoke());

        return DecorateNavButton(btn, label, btnSprite, normalBg, hoverBg, textColor, icon, onClick, group, idx, isResultGroup);
    }

    private MenuEntry ConfigureBottomResultButton(UnityEngine.UI.Button existingBtn, string label, Sprite btnSprite, Color normalBg, Color hoverBg, Color textColor, float x, float y, Sprite icon, System.Action onClick, List<MenuEntry> group, int idx, bool isResultGroup)
    {
        RectTransform rt = existingBtn.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(284f, 68f);

        return DecorateNavButton(existingBtn, label, btnSprite, normalBg, hoverBg, textColor, icon, onClick, group, idx, isResultGroup);
    }

    private MenuEntry DecorateNavButton(UnityEngine.UI.Button btn, string label, Sprite btnSprite, Color normalBg, Color hoverBg, Color textColor, Sprite icon, System.Action onClick, List<MenuEntry> group, int idx, bool isResultGroup)
    {
        UnityEngine.UI.Image img = btn.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(img, btnSprite, normalBg, 4.8f);
        btn.transition = Selectable.Transition.None;
        AddHardShadow(btn.gameObject, new Vector2(0f, -4f));

        GameObject arrow = CreateIcon(btn.transform, "SelectArrow", sIconArrow, btnSprite == sBtnGreen ? SunnyGold : GoldDeep, new Vector2(20f, 20f));
        RectTransform arRt = arrow.GetComponent<RectTransform>();
        arRt.anchorMin = new Vector2(1f, 0.5f);
        arRt.anchorMax = new Vector2(1f, 0.5f);
        arRt.pivot = new Vector2(1f, 0.5f);
        arRt.anchoredPosition = new Vector2(-22f, 2f);
        arrow.SetActive(false);

        if (icon != null && btn.transform.Find("BtnIcon") == null)
        {
            GameObject icObj = CreateIcon(btn.transform, "BtnIcon", icon, textColor, new Vector2(28f, 28f));
            RectTransform icRt = icObj.GetComponent<RectTransform>();
            icRt.anchorMin = new Vector2(0f, 0.5f);
            icRt.anchorMax = new Vector2(0f, 0.5f);
            icRt.pivot = new Vector2(0f, 0.5f);
            icRt.anchoredPosition = new Vector2(26f, 2f);
        }

        TMP_Text tmp = btn.GetComponentInChildren<TMP_Text>(true);
        if (tmp == null)
            tmp = CreateChildTmp(btn.transform, label, 26f, textColor, TextAlignmentOptions.Center, false);
        else
        {
            tmp.gameObject.SetActive(true);
            ResetStretchRect(tmp.GetComponent<RectTransform>());
        }

        ApplyUiFont(tmp, 26f, textColor, 2f);
        tmp.text = label;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.margin = icon != null ? new Vector4(36f, 0f, 28f, 4f) : new Vector4(14f, 0f, 14f, 4f);

        EventTrigger trigger = btn.gameObject.GetComponent<EventTrigger>() ?? btn.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            bool changed = false;
            if (group == startEntries && startSel != idx) { startSel = idx; ApplyMenuSelectionVisuals(startEntries, startSel); changed = true; }
            else if (group == pauseEntries && pauseSel != idx) { pauseSel = idx; ApplyMenuSelectionVisuals(pauseEntries, pauseSel); changed = true; }
            else if (isResultGroup && resultSel != idx) { resultSel = idx; ApplyMenuSelectionVisuals(group, resultSel); changed = true; }
            else if (group.Count == 0) { btn.transform.localScale = Vector3.one * 1.04f; changed = true; }

            if (changed)
                GameSfx.PlayClick();
        });
        trigger.triggers.Add(enter);

        if (group.Count == 0)
        {
            EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ =>
            {
                isPointerDownOnMenu = false;
                btn.transform.localScale = Vector3.one;
            });
            trigger.triggers.Add(exit);
        }
        else
        {
            EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => isPointerDownOnMenu = false);
            trigger.triggers.Add(exit);
        }

        EventTrigger.Entry down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        down.callback.AddListener(_ =>
        {
            isPointerDownOnMenu = true;
            btn.transform.localScale = Vector3.one * 0.95f;
            GameSfx.PlayClick();
        });
        trigger.triggers.Add(down);

        EventTrigger.Entry up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        up.callback.AddListener(_ =>
        {
            isPointerDownOnMenu = false;
            btn.transform.localScale = group.Count == 0 ? Vector3.one : Vector3.one * 1.035f;
        });
        trigger.triggers.Add(up);

        return new MenuEntry
        {
            Button = btn,
            Background = img,
            ArrowObj = arrow,
            NormalBg = normalBg,
            HoverBg = hoverBg,
            OnInvoke = onClick
        };
    }

    private static void AttachHoverPressJuice(GameObject target)
    {
        EventTrigger trigger = target.GetComponent<EventTrigger>() ?? target.AddComponent<EventTrigger>();

        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            target.transform.localScale = Vector3.one * 1.045f;
            GameSfx.PlayClick();
        });
        trigger.triggers.Add(enter);

        EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => target.transform.localScale = Vector3.one);
        trigger.triggers.Add(exit);

        EventTrigger.Entry down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        down.callback.AddListener(_ =>
        {
            target.transform.localScale = Vector3.one * 0.94f;
            GameSfx.PlayClick();
        });
        trigger.triggers.Add(down);

        EventTrigger.Entry up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
        up.callback.AddListener(_ => target.transform.localScale = Vector3.one * 1.045f);
        trigger.triggers.Add(up);
    }

    private IEnumerator AnimateModalOpen(GameObject modalOverlay, Transform card)
    {
        UnityEngine.UI.Image scrim = modalOverlay != null ? modalOverlay.GetComponent<UnityEngine.UI.Image>() : null;
        float targetAlpha = scrim != null ? ScrimDark.a / 255f : 0.7f;
        float elapsed = 0f;
        const float duration = 0.20f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            if (scrim != null)
            {
                Color c = scrim.color;
                c.a = Mathf.Lerp(0f, targetAlpha, t);
                scrim.color = c;
            }
            if (card != null)
            {
                float s = 1f + 2.4f * Mathf.Pow(t - 1f, 3f) + 1.4f * Mathf.Pow(t - 1f, 2f);
                card.localScale = Vector3.one * Mathf.LerpUnclamped(0.76f, 1f, s);
            }
            yield return null;
        }

        if (scrim != null) scrim.color = ScrimDark;
        if (card != null) card.localScale = Vector3.one;
    }

    private IEnumerator AnimatePopIn(Transform target, float fromScale = 0.80f, float duration = 0.16f)
    {
        if (target == null)
            yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float s = 1f + 2.2f * Mathf.Pow(t - 1f, 3f) + 1.2f * Mathf.Pow(t - 1f, 2f);
            target.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, 1f, s);
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    private IEnumerator AnimateStarSpinPop(Transform target)
    {
        if (target == null)
            yield break;

        float elapsed = 0f;
        const float dur = 0.28f;
        while (elapsed < dur)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / dur);
            float s = 1f + 2.6f * Mathf.Pow(t - 1f, 3f) + 1.6f * Mathf.Pow(t - 1f, 2f);
            target.localScale = Vector3.one * Mathf.LerpUnclamped(0.2f, 1f, s);
            float angle = Mathf.Lerp(-24f, 0f, t);
            target.localRotation = Quaternion.Euler(0f, 0f, angle);
            yield return null;
        }
        target.localScale = Vector3.one;
        target.localRotation = Quaternion.identity;
    }

    private IEnumerator AnimateSlideUpPop(RectTransform target, float targetY, float startY, float duration)
    {
        if (target == null)
            yield break;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f + 2.1f * Mathf.Pow(t - 1f, 3f) + 1.1f * Mathf.Pow(t - 1f, 2f);
            target.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(startY, targetY, ease));
            yield return null;
        }
        target.anchoredPosition = new Vector2(0f, targetY);
    }

    private static GameObject CreateIcon(Transform parent, string name, Sprite sprite, Color color, Vector2 size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
        UnityEngine.UI.Image img = obj.GetComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return obj;
    }

    private static void CreateDivider(Transform parent, float y, float width)
    {
        GameObject line = new GameObject("Divider", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        line.transform.SetParent(parent, false);
        RectTransform rt = line.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(width, 2f);
        UnityEngine.UI.Image img = line.GetComponent<UnityEngine.UI.Image>();
        img.color = DividerCol;
        img.raycastTarget = false;
    }

    private TMP_Text CreateChildTmp(Transform parent, string text, float fontSize, Color color, TextAlignmentOptions align, bool useDisplay)
    {
        GameObject obj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        ResetStretchRect(obj.GetComponent<RectTransform>());
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (useDisplay)
            ApplyDisplayFont(tmp, fontSize, color, 1.5f);
        else
            ApplyUiFont(tmp, fontSize, color, 1f);
        tmp.text = text;
        tmp.alignment = align;
        return tmp;
    }

    private TMP_Text CreatePositionedTmp(Transform parent, string text, Vector2 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align, bool useDisplay)
    {
        GameObject obj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        if (useDisplay)
            ApplyDisplayFont(tmp, fontSize, color, 1.2f);
        else
            ApplyUiFont(tmp, fontSize, color, 0.8f);
        tmp.text = text;
        tmp.alignment = align;
        return tmp;
    }

    private void ApplyDisplayFont(TMP_Text tmp, float size, Color color, float tracking)
    {
        if (displayFont != null)
            tmp.font = displayFont;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Normal;
        tmp.color = color;
        tmp.characterSpacing = tracking;
        tmp.enableAutoSizing = false;
        tmp.raycastTarget = false;
    }

    private void ApplyUiFont(TMP_Text tmp, float size, Color color, float tracking)
    {
        if (uiFont != null)
            tmp.font = uiFont;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.characterSpacing = tracking;
        tmp.enableAutoSizing = false;
        tmp.raycastTarget = false;
    }

    private static void ResetStretchRect(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    private static void ApplySliced(UnityEngine.UI.Image img, Sprite sprite, Color tint, float ppuMultiplier = 1f)
    {
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
        }
        img.color = tint;
    }

    private void StyleFramedCard(GameObject target, UnityEngine.UI.Image outerImg, float ppu, float borderPx, Vector2 shadowDist)
    {
        // Bingkai luar 9-slice + badan kertas inset menggantikan UI.Outline (6x lebih ringan & sudut rapi tanpa celah)
        ApplySliced(outerImg, sBoxWhite, CardBorder, ppu);
        outerImg.raycastTarget = false;
        AddHardShadow(target, shadowDist);

        Transform existing = target.transform.Find("CardBody");
        GameObject body = existing != null
            ? existing.gameObject
            : new GameObject("CardBody", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        body.transform.SetParent(target.transform, false);
        body.transform.SetAsFirstSibling();

        RectTransform bRt = body.GetComponent<RectTransform>();
        bRt.anchorMin = Vector2.zero;
        bRt.anchorMax = Vector2.one;
        bRt.offsetMin = new Vector2(borderPx, borderPx);
        bRt.offsetMax = new Vector2(-borderPx, -borderPx);

        UnityEngine.UI.Image bImg = body.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(bImg, sBoxWhite, CardIvory, ppu + 0.8f);
        bImg.raycastTarget = false;
    }

    private static void AddHardShadow(GameObject target, Vector2 distance)
    {
        if (!target.TryGetComponent(out Shadow shadow))
            shadow = target.AddComponent<Shadow>();
        shadow.effectColor = ShadowCol;
        shadow.effectDistance = distance;
    }

    private void EnsureInputModuleCompatible()
    {
#if ENABLE_INPUT_SYSTEM
        EventSystem es = FindFirstObjectByType<EventSystem>();
        if (es != null && es.TryGetComponent(out StandaloneInputModule oldModule))
        {
            Destroy(oldModule);
            es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
#endif
    }

    // =========================================================================
    // HD FONT & SPRITE LOADERS (90PT SDFAA — SUPER TAJAM, ZERO BURIK!)
    // =========================================================================

    private void LoadFonts()
    {
        if (uiLegacyFont == null)
            uiLegacyFont = Resources.Load<Font>("Fonts/Fredoka-Bold");

        if (uiFont == null && uiLegacyFont != null)
            uiFont = TMP_FontAsset.CreateFontAsset(uiLegacyFont, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);

        if (displayFont == null)
        {
            Font dispSrc = Resources.Load<Font>("Fonts/LilitaOne-Regular");
            if (dispSrc != null)
                displayFont = TMP_FontAsset.CreateFontAsset(dispSrc, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024);
        }

        if (displayFont == null)
            displayFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Anton SDF");
        if (uiFont == null)
            uiFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Oswald Bold SDF");
    }

    private void LoadSprites()
    {
        // Penzilla Ultra-HD 9-Sliced UI
        sBoxWhite = LoadSlicedSprite("gui_box_white", new Vector4(200, 200, 200, 200));
        sBtnGreen = LoadSlicedSprite("gui_btn_green", new Vector4(170, 90, 170, 90));
        sBtnBlue = LoadSlicedSprite("gui_btn_blue", new Vector4(170, 90, 170, 90));
        sBtnWhite = LoadSlicedSprite("gui_btn_white", new Vector4(170, 90, 170, 90));

        // Penzilla Banners & Circle Button
        sBannerOrange = LoadSimpleSprite("gui_banner_orange");
        sBannerRed = LoadSimpleSprite("gui_banner_red");
        sBannerBlue = LoadSimpleSprite("gui_banner_blue");
        sCircleOrange = LoadSimpleSprite("gui_circle_orange");

        // Illustrated Full-Color & Vector HD Icons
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

    private Sprite LoadSimpleSprite(string nameWithoutExt) => LoadSlicedSprite(nameWithoutExt, Vector4.zero);

    private Sprite LoadSlicedSprite(string nameWithoutExt, Vector4 border)
    {
        Texture2D tex = Resources.Load<Texture2D>("UI/Cila/" + nameWithoutExt);
        if (tex == null)
            return null;

        Sprite sprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, tex.width, tex.height),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            border
        );
        runtimeSprites.Add(sprite);
        return sprite;
    }
}
