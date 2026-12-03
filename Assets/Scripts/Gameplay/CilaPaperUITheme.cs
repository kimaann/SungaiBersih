using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(200)]
public class CilaPaperUITheme : MonoBehaviour
{
    // Palet Cila Paper & Wood — bersih, hangat, kontras tinggi (tanpa abu-abu keruh)
    private static readonly Color WoodFrame = new Color32(146, 94, 58, 255);       // #925E3A
    private static readonly Color WoodShadow = new Color32(68, 34, 22, 180);       // #442216
    private static readonly Color WoodTrack = new Color32(102, 64, 38, 255);       // #664026
    private static readonly Color PaperBtn = new Color32(255, 248, 232, 255);      // #FFF8E8
    private static readonly Color PaperHover = new Color32(255, 234, 174, 255);    // #FFEAAE
    private static readonly Color PaperTile = new Color32(244, 232, 204, 255);     // #F4E8CC
    private static readonly Color PaperDivider = new Color32(204, 182, 146, 255);  // #CCB692
    private static readonly Color InkDark = new Color32(60, 34, 22, 255);          // #3C2216
    private static readonly Color InkMuted = new Color32(126, 94, 72, 255);        // #7E5E48
    private static readonly Color CilaGold = new Color32(247, 185, 40, 255);       // #F7B928
    private static readonly Color GoldDeep = new Color32(182, 118, 12, 255);       // #B6760C
    private static readonly Color EcoGreen = new Color32(46, 173, 91, 255);        // #2EAD5B
    private static readonly Color EcoGreenHover = new Color32(58, 196, 106, 255);  // #3AC46A
    private static readonly Color RiverTeal = new Color32(31, 154, 184, 255);      // #1F9AB8
    private static readonly Color RiverTealDark = new Color32(18, 118, 143, 255);  // #12768F
    private static readonly Color CoralRed = new Color32(217, 70, 58, 255);        // #D9463A
    private static readonly Color ScrimDark = new Color32(20, 14, 10, 175);
    private static readonly Color ScrimMenuLeft = new Color32(34, 20, 14, 210);
    private static readonly Color HeartLost = new Color32(150, 124, 100, 110);

    private const string BestStarsKey = "SB_BestStars";
    private const string BestClarityKey = "SB_BestClarity";

    private static bool skipStartMenuOnce;

    private readonly List<Sprite> runtimeSprites = new List<Sprite>();

    // 9-Sliced & Symbol Sprites (Resources/UI/Cila)
    private Sprite sPanelWood, sBtnWhite, sCardWhite, sRoundWood, sBoatMarker, sRibbonTitle;
    private Sprite sIconPause, sIconHeart, sIconStar, sIconAudioOn, sIconAudioOff;
    private Sprite sIconHome, sIconRestart, sIconHelp, sIconPlay, sIconTrophy, sIconArrow;
    private Sprite sIconCheck, sIconCross, sIconWarning, sIconTrash, sIconExit;

    private Canvas mainCanvas;
    private RiverFinishController finishController;
    private RiverClarityUI clarityUI;
    private BoatHealth boatHealth;
    private BoatTrashCollector trashCollector;

    // Gameplay HUD references
    private GameObject hpBadgeObj;
    private GameObject hpTextObj;
    private GameObject pauseButtonGroup;
    private UnityEngine.UI.Image journeyFillImage;
    private RectTransform journeyBoatMarkerRt;
    private UnityEngine.UI.Image timerBarFillImage;
    private const float JourneyTrackWidth = 472f;

    // Modals
    private GameObject startMenuRoot;
    private GameObject howToModal;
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

    // HP Hearts + Hit vignette
    private UnityEngine.UI.Image[] heartImages;
    private UnityEngine.UI.Image[] hitEdgeImages;
    private float hitFlashTimer;
    private float heartBlinkTimer;
    private int lostHeartIndex = -1;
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
    private bool isPaused;
    private bool resultPopulated;
    private float prePauseTimeScale = 1f;

    public static void SkipStartMenuOnNextLoad() => skipStartMenuOnce = true;

    private class MenuEntry
    {
        public UnityEngine.UI.Button Button;
        public UnityEngine.UI.Image Background;
        public GameObject ArrowObj;
        public GameObject AccentBar;
        public Color NormalBg;
        public Color HoverBg;
        public System.Action OnInvoke;
    }

    private void Awake()
    {
        EnsureInputModuleCompatible();
        LoadSprites();
    }

    private void Start()
    {
        finishController = GetComponent<RiverFinishController>() ?? FindFirstObjectByType<RiverFinishController>();
        clarityUI = GetComponent<RiverClarityUI>() ?? FindFirstObjectByType<RiverClarityUI>();
        boatHealth = FindFirstObjectByType<BoatHealth>();
        trashCollector = FindFirstObjectByType<BoatTrashCollector>();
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
        UpdateHitFeedbackAndHearts();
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
    // LIVE FEEDBACK
    // =========================================================================

    private void UpdateHitFeedbackAndHearts()
    {
        if (boatHealth != null && boatHealth.CurrentHealth != lastKnownHp)
        {
            if (lastKnownHp >= 0 && boatHealth.CurrentHealth < lastKnownHp)
            {
                hitFlashTimer = 0.30f;
                heartBlinkTimer = 0.60f;
                lostHeartIndex = Mathf.Clamp(Mathf.CeilToInt(boatHealth.CurrentHealth / 20f), 0, 4);
            }

            lastKnownHp = boatHealth.CurrentHealth;
            UpdateHeartsVisual(lastKnownHp);
        }

        if (hitEdgeImages != null && hitFlashTimer > 0f)
        {
            hitFlashTimer = Mathf.Max(0f, hitFlashTimer - Time.unscaledDeltaTime);
            float alpha = (hitFlashTimer / 0.30f) * 0.60f;
            Color c = new Color(0.85f, 0.20f, 0.16f, alpha);
            for (int i = 0; i < hitEdgeImages.Length; i++)
                hitEdgeImages[i].color = c;
        }

        if (heartImages != null && heartBlinkTimer > 0f && lostHeartIndex >= 0 && lostHeartIndex < heartImages.Length)
        {
            heartBlinkTimer = Mathf.Max(0f, heartBlinkTimer - Time.unscaledDeltaTime);
            bool flash = heartBlinkTimer > 0f && Mathf.FloorToInt(heartBlinkTimer * 14f) % 2 == 0;
            heartImages[lostHeartIndex].color = flash ? Color.white : HeartLost;
        }
    }

    private void UpdateHeartsVisual(int hp)
    {
        if (heartImages == null)
            return;

        int filled = Mathf.Clamp(Mathf.CeilToInt(hp / 20f), 0, heartImages.Length);
        for (int i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] != null)
                heartImages[i].color = i < filled ? CoralRed : HeartLost;
        }
    }

    private void UpdateJourneyBoatMarker()
    {
        if (journeyBoatMarkerRt == null || journeyFillImage == null)
            return;

        float p = Mathf.Clamp01(journeyFillImage.fillAmount);
        journeyBoatMarkerRt.anchoredPosition = new Vector2(-JourneyTrackWidth * 0.5f + p * JourneyTrackWidth, 0f);
    }

    private void UpdateClassificationTimerColor()
    {
        if (timerBarFillImage == null || trashCollector == null || !trashCollector.IsClassifying)
            return;

        float ratio = timerBarFillImage.fillAmount;
        timerBarFillImage.color = ratio > 0.5f ? EcoGreen : (ratio > 0.28f ? CilaGold : CoralRed);
    }

    private void HandleTrashCollected(string trashName, TrashCategory category) => GameSfx.PlayPick();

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
        ShowToast($"TIME UP  -5%", CoralRed, sIconWarning);
    }

    // =========================================================================
    // 1. TOP-CENTER HUD: KEJERNIHAN + PERJALANAN (WARM WOOD + HIGH CONTRAST)
    // =========================================================================

    private void StyleTopRiverHUD()
    {
        Transform hud = transform;
        if (hud.TryGetComponent(out UnityEngine.UI.Image hudImg))
        {
            ApplySliced(hudImg, sPanelWood, Color.white, 1.5f);
            hudImg.raycastTarget = false;
            AddHardShadow(hud.gameObject, new Vector2(0f, -4f));
        }

        if (hud.TryGetComponent(out RectTransform hudRt))
        {
            hudRt.anchorMin = new Vector2(0.5f, 1f);
            hudRt.anchorMax = new Vector2(0.5f, 1f);
            hudRt.pivot = new Vector2(0.5f, 1f);
            hudRt.anchoredPosition = new Vector2(0f, -14f);
            hudRt.sizeDelta = new Vector2(540f, 102f);
        }

        // Ikon bintang kecil di kiri label
        GameObject ico = CreateIcon(hud, "ClarityIcon", sIconStar, GoldDeep, new Vector2(18f, 18f));
        RectTransform icoRt = ico.GetComponent<RectTransform>();
        icoRt.anchorMin = new Vector2(0f, 1f);
        icoRt.anchorMax = new Vector2(0f, 1f);
        icoRt.pivot = new Vector2(0f, 1f);
        icoRt.anchoredPosition = new Vector2(22f, -15f);

        Transform title = hud.Find("KejernihanTitle");
        if (title != null && title.TryGetComponent(out TMP_Text titleTmp))
        {
            RectTransform rt = title.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(46f, -12f);
            rt.sizeDelta = new Vector2(240f, 24f);

            titleTmp.text = "KEJERNIHAN";
            titleTmp.color = InkDark;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.fontSize = 16f;
            titleTmp.enableAutoSizing = false;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.raycastTarget = false;
        }

        Transform val = hud.Find("KejernihanValue");
        if (val != null && val.TryGetComponent(out TMP_Text valTmp))
        {
            RectTransform rt = val.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-22f, -10f);
            rt.sizeDelta = new Vector2(110f, 28f);

            valTmp.color = RiverTealDark;
            valTmp.fontStyle = FontStyles.Bold;
            valTmp.fontSize = 22f;
            valTmp.enableAutoSizing = false;
            valTmp.alignment = TextAlignmentOptions.MidlineRight;
            valTmp.raycastTarget = false;
        }

        // Kejernihan Bar + 3 penanda batas bintang (40%, 60%, 80%)
        Transform clarityBg = hud.Find("KejernihanBarBG");
        if (clarityBg != null)
        {
            RectTransform cRt = clarityBg.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 1f);
            cRt.anchorMax = new Vector2(0.5f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.anchoredPosition = new Vector2(0f, -42f);
            cRt.sizeDelta = new Vector2(494f, 18f);

            if (clarityBg.TryGetComponent(out UnityEngine.UI.Image cBg))
            {
                ApplySliced(cBg, sCardWhite, WoodTrack, 2.2f);
                cBg.raycastTarget = false;
            }

            if (clarityBg.childCount > 0 && clarityBg.GetChild(0).TryGetComponent(out UnityEngine.UI.Image cFill))
            {
                RectTransform fRt = cFill.GetComponent<RectTransform>();
                fRt.anchorMin = Vector2.zero;
                fRt.anchorMax = Vector2.one;
                fRt.offsetMin = new Vector2(3f, 3f);
                fRt.offsetMax = new Vector2(-3f, -3f);
                cFill.color = RiverTeal;
                cFill.raycastTarget = false;
            }

            float[] thresholds = { 0.40f, 0.60f, 0.80f };
            foreach (float t in thresholds)
            {
                GameObject tick = new GameObject($"StarTick_{Mathf.RoundToInt(t * 100)}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                tick.transform.SetParent(clarityBg, false);
                RectTransform tRt = tick.GetComponent<RectTransform>();
                tRt.anchorMin = new Vector2(t, 0f);
                tRt.anchorMax = new Vector2(t, 1f);
                tRt.pivot = new Vector2(0.5f, 0.5f);
                tRt.anchoredPosition = Vector2.zero;
                tRt.sizeDelta = new Vector2(2f, 4f);
                UnityEngine.UI.Image tImg = tick.GetComponent<UnityEngine.UI.Image>();
                tImg.color = CilaGold;
                tImg.raycastTarget = false;
            }
        }

        // Journey Track + Boat Marker + Trophy
        Transform journeyBg = hud.Find("PerjalananBarBG");
        if (journeyBg != null)
        {
            RectTransform jRt = journeyBg.GetComponent<RectTransform>();
            jRt.anchorMin = new Vector2(0.5f, 1f);
            jRt.anchorMax = new Vector2(0.5f, 1f);
            jRt.pivot = new Vector2(0.5f, 1f);
            jRt.anchoredPosition = new Vector2(-10f, -76f);
            jRt.sizeDelta = new Vector2(JourneyTrackWidth, 8f);

            if (journeyBg.TryGetComponent(out UnityEngine.UI.Image jBg))
            {
                jBg.sprite = null;
                jBg.color = WoodTrack;
                jBg.raycastTarget = false;
            }

            if (journeyBg.childCount > 0 && journeyBg.GetChild(0).TryGetComponent(out UnityEngine.UI.Image jFill))
            {
                journeyFillImage = jFill;
                jFill.color = CilaGold;
                jFill.raycastTarget = false;
            }

            GameObject boatIcon = CreateIcon(journeyBg, "BoatProgressMarker", sBoatMarker != null ? sBoatMarker : sIconArrow, InkDark, new Vector2(18f, 18f));
            journeyBoatMarkerRt = boatIcon.GetComponent<RectTransform>();
            journeyBoatMarkerRt.localRotation = Quaternion.Euler(0f, 0f, -90f);

            GameObject flagObj = CreateIcon(journeyBg, "FinishGoalIcon", sIconTrophy, GoldDeep, new Vector2(20f, 20f));
            RectTransform flRt = flagObj.GetComponent<RectTransform>();
            flRt.anchorMin = new Vector2(1f, 0.5f);
            flRt.anchorMax = new Vector2(1f, 0.5f);
            flRt.pivot = new Vector2(0f, 0.5f);
            flRt.anchoredPosition = new Vector2(5f, 0f);
        }
    }

    // =========================================================================
    // 2. TOP-LEFT HP PANEL (WARM WOOD + 5 HATI RAPI, TANPA KOTAK ABU-ABU)
    // =========================================================================

    private void StyleHPIndicator()
    {
        hpTextObj = GameObject.Find("HPText");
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

        RectTransform bgRt = hpBadgeObj.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 1f);
        bgRt.anchorMax = new Vector2(0f, 1f);
        bgRt.pivot = new Vector2(0f, 1f);
        bgRt.anchoredPosition = new Vector2(20f, -14f);
        bgRt.sizeDelta = new Vector2(248f, 80f);

        UnityEngine.UI.Image outerImg = hpBadgeObj.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(outerImg, sPanelWood, Color.white, 1.5f);
        outerImg.raycastTarget = false;
        AddHardShadow(hpBadgeObj, new Vector2(0f, -4f));

        // 5 Hati langsung di atas kertas krem panel kayu
        GameObject heartRow = new GameObject("HP_HeartsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        heartRow.transform.SetParent(hpBadgeObj.transform, false);
        RectTransform hrRt = heartRow.GetComponent<RectTransform>();
        hrRt.anchorMin = new Vector2(0.5f, 1f);
        hrRt.anchorMax = new Vector2(0.5f, 1f);
        hrRt.pivot = new Vector2(0.5f, 1f);
        hrRt.anchoredPosition = new Vector2(0f, -15f);
        hrRt.sizeDelta = new Vector2(206f, 28f);

        HorizontalLayoutGroup hlg = heartRow.GetComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = 10f;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        heartImages = new UnityEngine.UI.Image[5];
        for (int i = 0; i < 5; i++)
        {
            GameObject hObj = CreateIcon(heartRow.transform, $"Heart_{i + 1}", sIconHeart, CoralRed, new Vector2(26f, 26f));
            heartImages[i] = hObj.GetComponent<UnityEngine.UI.Image>();
        }

        hpRt.anchorMin = new Vector2(0f, 1f);
        hpRt.anchorMax = new Vector2(0f, 1f);
        hpRt.pivot = new Vector2(0f, 1f);
        hpRt.anchoredPosition = new Vector2(20f, -56f);
        hpRt.sizeDelta = new Vector2(248f, 28f);

        if (hpTextObj.TryGetComponent(out Text legacyText))
        {
            legacyText.color = InkDark;
            legacyText.fontStyle = FontStyle.Bold;
            legacyText.fontSize = 18;
            legacyText.alignment = TextAnchor.MiddleCenter;
            legacyText.raycastTarget = false;
        }
    }

    // =========================================================================
    // 3. POPUP KLASIFIKASI (CLEAN WARM WOOD, LEBAR PAS — ANORGANIK 1 BARIS!)
    // =========================================================================

    private void StyleClassificationPopup()
    {
        if (mainCanvas == null)
            return;

        Transform panel = mainCanvas.transform.Find("ClassificationPanel");
        if (panel == null)
            return;

        RectTransform panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0f);
        panelRt.anchorMax = new Vector2(0.5f, 0f);
        panelRt.pivot = new Vector2(0.5f, 0f);
        panelRt.anchoredPosition = new Vector2(0f, 24f);
        panelRt.sizeDelta = new Vector2(740f, 184f);

        if (panel.TryGetComponent(out UnityEngine.UI.Image panelImg))
        {
            ApplySliced(panelImg, sPanelWood, Color.white, 1.5f);
            AddHardShadow(panel.gameObject, new Vector2(0f, -6f));
        }

        // Ikon sampah kecil di kiri nama sampah (tanpa teks berlebih)
        GameObject trashIco = CreateIcon(panel, "TrashSymbol", sIconTrash, GoldDeep, new Vector2(28f, 28f));
        RectTransform tiRt = trashIco.GetComponent<RectTransform>();
        tiRt.anchorMin = new Vector2(0f, 1f);
        tiRt.anchorMax = new Vector2(0f, 1f);
        tiRt.pivot = new Vector2(0f, 1f);
        tiRt.anchoredPosition = new Vector2(28f, -20f);

        Transform trashTxtTf = panel.Find("TrashNameText");
        if (trashTxtTf != null && trashTxtTf.TryGetComponent(out TMP_Text trashTmp))
        {
            RectTransform rt = trashTxtTf.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(66f, -16f);
            rt.sizeDelta = new Vector2(-96f, 36f);

            trashTmp.color = InkDark;
            trashTmp.fontSize = 26f;
            trashTmp.fontStyle = FontStyles.Bold;
            trashTmp.enableAutoSizing = false;
            trashTmp.alignment = TextAlignmentOptions.MidlineLeft;
            trashTmp.raycastTarget = false;
        }

        Transform timerBg = panel.Find("TimerBarBG");
        if (timerBg != null)
        {
            RectTransform tRt = timerBg.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 1f);
            tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -60f);
            tRt.sizeDelta = new Vector2(684f, 14f);

            if (timerBg.TryGetComponent(out UnityEngine.UI.Image tBgImg))
            {
                ApplySliced(tBgImg, sCardWhite, WoodTrack, 2.2f);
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

        // 3 Kartu Kategori lebar 220px + NoWrap agar ANORGANIK selalu 1 baris sempurna
        string[] btnNames = { "BtnOrganik", "BtnAnorganik", "BtnB3" };
        string[] numLabels = { "1", "2", "3" };
        string[] catLabels = { "ORGANIK", "ANORGANIK", "B3" };
        Color[] catColors = { EcoGreen, RiverTeal, CoralRed };
        float[] xPos = { -232f, 0f, 232f };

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
            bRt.anchoredPosition = new Vector2(xPos[i], 22f);
            bRt.sizeDelta = new Vector2(218f, 70f);

            if (btn.TryGetComponent(out UnityEngine.UI.Image bImg))
                ApplySliced(bImg, sBtnWhite, catColors[i], 2f);
            btn.transition = Selectable.Transition.None;

            // Keycap badge putih-krem bersih di kiri
            GameObject numBadge = new GameObject("KeyNum", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            numBadge.transform.SetParent(bTf, false);
            RectTransform nRt = numBadge.GetComponent<RectTransform>();
            nRt.anchorMin = new Vector2(0f, 0.5f);
            nRt.anchorMax = new Vector2(0f, 0.5f);
            nRt.pivot = new Vector2(0f, 0.5f);
            nRt.anchoredPosition = new Vector2(12f, 2f);
            nRt.sizeDelta = new Vector2(38f, 38f);
            UnityEngine.UI.Image nImg = numBadge.GetComponent<UnityEngine.UI.Image>();
            ApplySliced(nImg, sCardWhite, PaperBtn, 2.5f);
            nImg.raycastTarget = false;

            TMP_Text numTmp = CreateChildTmp(numBadge.transform, numLabels[i], 22f, catColors[i], TextAlignmentOptions.Center);
            numTmp.fontStyle = FontStyles.Bold;

            if (tmp != null)
            {
                tmp.gameObject.SetActive(true);
                ResetStretchRect(tmp.GetComponent<RectTransform>());
                tmp.text = catLabels[i];
                tmp.color = Color.white;
                tmp.fontSize = 18f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.enableAutoSizing = false;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                tmp.margin = new Vector4(58f, 0f, 10f, 4f);
                tmp.raycastTarget = false;
            }

            AttachHoverScaleAndSfx(btn.gameObject);
        }
    }

    // =========================================================================
    // 4 & 5. LAYAR HASIL (VICTORY & GAME OVER) — SIMBOL RINGKAS, TANPA PARAGRAF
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
        RectTransform card = CreateCilaModalCard(panel, "VICTORY!", CilaGold, InkDark, new Vector2(560f, 430f));

        // 3 Bintang Besar
        GameObject starRow = new GameObject("CilaStarsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        starRow.transform.SetParent(card, false);
        RectTransform srRt = starRow.GetComponent<RectTransform>();
        srRt.anchorMin = new Vector2(0.5f, 1f);
        srRt.anchorMax = new Vector2(0.5f, 1f);
        srRt.pivot = new Vector2(0.5f, 1f);
        srRt.anchoredPosition = new Vector2(0f, -64f);
        srRt.sizeDelta = new Vector2(260f, 74f);

        HorizontalLayoutGroup hlg = starRow.GetComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.spacing = 20f;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;

        finishStarImages = new UnityEngine.UI.Image[3];
        for (int i = 0; i < 3; i++)
        {
            float sz = i == 1 ? 72f : 58f;
            GameObject sObj = CreateIcon(starRow.transform, $"Star_{i + 1}", sIconStar, HeartLost, new Vector2(sz, sz));
            finishStarImages[i] = sObj.GetComponent<UnityEngine.UI.Image>();
            AddHardShadow(sObj, new Vector2(0f, -3f));
        }

        CreateDivider(card, 58f, 480f);
        BuildSymbolStatGrid(card, 6f, out finValOk, out finValMiss, out finValLate, out finValAir, out finValHp, out finValBest);

        finishEntries.Clear();
        if (existingRestart != null)
        {
            existingRestart.transform.SetParent(card, false);
            finishEntries.Add(ConfigureBottomResultButton(existingRestart, "RETRY", EcoGreen, EcoGreenHover, Color.white, -116f, -158f, sIconRestart, () => existingRestart.onClick.Invoke(), finishEntries, 0, true));
        }
        finishEntries.Add(CreateNavButton(card, "MENU", PaperBtn, PaperHover, InkDark, new Vector2(116f, -158f), new Vector2(212f, 54f), ReturnToStartMenu, sIconHome, finishEntries, finishEntries.Count, true));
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
        RectTransform card = CreateCilaModalCard(panel, "GAME OVER", CoralRed, Color.white, new Vector2(560f, 404f));

        // Status singkat berbasis ikon (HP HABIS / AIR KERUH)
        GameObject statusRow = new GameObject("OverStatus", typeof(RectTransform));
        statusRow.transform.SetParent(card, false);
        RectTransform srRt = statusRow.GetComponent<RectTransform>();
        srRt.anchorMin = new Vector2(0.5f, 0.5f);
        srRt.anchorMax = new Vector2(0.5f, 0.5f);
        srRt.anchoredPosition = new Vector2(0f, 114f);
        srRt.sizeDelta = new Vector2(300f, 36f);

        GameObject stIco = CreateIcon(statusRow.transform, "StatusIcon", sIconHeart, CoralRed, new Vector2(26f, 26f));
        stIco.GetComponent<RectTransform>().anchoredPosition = new Vector2(-88f, 0f);
        overStatusIcon = stIco.GetComponent<UnityEngine.UI.Image>();

        overStatusLabel = CreatePositionedTmp(statusRow.transform, "HP HABIS", new Vector2(18f, 0f), new Vector2(200f, 34f), 24f, CoralRed, TextAlignmentOptions.MidlineLeft);

        CreateDivider(card, 84f, 480f);
        BuildSymbolStatGrid(card, 24f, out overValOk, out overValMiss, out overValLate, out overValAir, out overValHp, out overValBest);

        gameOverEntries.Clear();
        if (existingRestart != null)
        {
            existingRestart.transform.SetParent(card, false);
            gameOverEntries.Add(ConfigureBottomResultButton(existingRestart, "RETRY", EcoGreen, EcoGreenHover, Color.white, -116f, -144f, sIconRestart, () => existingRestart.onClick.Invoke(), gameOverEntries, 0, true));
        }
        gameOverEntries.Add(CreateNavButton(card, "MENU", PaperBtn, PaperHover, InkDark, new Vector2(116f, -144f), new Vector2(212f, 54f), ReturnToStartMenu, sIconHome, gameOverEntries, gameOverEntries.Count, true));
    }

    private void BuildSymbolStatGrid(Transform card, float topY, out TMP_Text vOk, out TMP_Text vMiss, out TMP_Text vLate, out TMP_Text vAir, out TMP_Text vHp, out TMP_Text vBest)
    {
        vOk = CreateStatTile(card, -162f, topY, sIconCheck, EcoGreen, "OK");
        vMiss = CreateStatTile(card, 0f, topY, sIconCross, CoralRed, "MISS");
        vLate = CreateStatTile(card, 162f, topY, sIconWarning, GoldDeep, "LATE");

        vAir = CreateStatTile(card, -162f, topY - 82f, sIconTrophy, RiverTealDark, "AIR");
        vHp = CreateStatTile(card, 0f, topY - 82f, sIconHeart, CoralRed, "HP");
        vBest = CreateStatTile(card, 162f, topY - 82f, sIconStar, GoldDeep, "BEST");
    }

    private TMP_Text CreateStatTile(Transform parent, float x, float y, Sprite icon, Color accent, string tag)
    {
        GameObject tile = new GameObject("Stat_" + tag, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        tile.transform.SetParent(parent, false);
        RectTransform rt = tile.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(148f, 68f);

        UnityEngine.UI.Image img = tile.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(img, sCardWhite, PaperTile, 2.2f);
        img.raycastTarget = false;

        GameObject ico = CreateIcon(tile.transform, "Icon", icon, accent, new Vector2(24f, 24f));
        RectTransform iRt = ico.GetComponent<RectTransform>();
        iRt.anchorMin = new Vector2(0f, 0.5f);
        iRt.anchorMax = new Vector2(0f, 0.5f);
        iRt.pivot = new Vector2(0f, 0.5f);
        iRt.anchoredPosition = new Vector2(14f, 0f);

        TMP_Text val = CreatePositionedTmp(tile.transform, "0", new Vector2(20f, 10f), new Vector2(96f, 28f), 22f, InkDark, TextAlignmentOptions.MidlineLeft);
        TMP_Text sub = CreatePositionedTmp(tile.transform, tag, new Vector2(20f, -14f), new Vector2(96f, 18f), 12f, InkMuted, TextAlignmentOptions.MidlineLeft);
        sub.fontStyle = FontStyles.Bold;
        return val;
    }

    private void PopulateResultScreen()
    {
        if (pauseButtonGroup != null) pauseButtonGroup.SetActive(false);
        if (toastObj != null) toastObj.SetActive(false);

        int clarity = clarityUI != null ? Mathf.RoundToInt(clarityUI.CurrentClarity) : 0;
        int hp = boatHealth != null ? boatHealth.CurrentHealth : 0;
        int stars = clarity >= 80 ? 3 : (clarity >= 60 ? 2 : (clarity >= 40 ? 1 : 0));
        bool isWin = finishPanelObj != null && finishPanelObj.activeSelf;

        if (isWin && finishPanelObj != null)
            finishPanelObj.transform.SetAsLastSibling();
        else if (!isWin && gameOverPanelObj != null)
            gameOverPanelObj.transform.SetAsLastSibling();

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
                overStatusIcon.sprite = hpEmpty ? sIconHeart : sIconWarning;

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
                yield return new WaitForSecondsRealtime(0.22f);
                finishStarImages[i].color = CilaGold;
                GameSfx.PlayStar();
                StartCoroutine(AnimatePopIn(finishStarImages[i].transform));
            }
            else
            {
                finishStarImages[i].color = HeartLost;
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
        Vector2[] szs = { new Vector2(0, 14), new Vector2(0, 14), new Vector2(14, 0), new Vector2(14, 0) };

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
        tRt.anchoredPosition = new Vector2(0f, -124f);
        tRt.sizeDelta = new Vector2(220f, 42f);

        toastBg = toastObj.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(toastBg, sBtnWhite, EcoGreen, 2.2f);
        toastBg.raycastTarget = false;

        GameObject ic = CreateIcon(toastObj.transform, "ToastIcon", sIconCheck, Color.white, new Vector2(20f, 20f));
        RectTransform icRt = ic.GetComponent<RectTransform>();
        icRt.anchorMin = new Vector2(0f, 0.5f);
        icRt.anchorMax = new Vector2(0f, 0.5f);
        icRt.pivot = new Vector2(0f, 0.5f);
        icRt.anchoredPosition = new Vector2(16f, 2f);
        toastIcon = ic.GetComponent<UnityEngine.UI.Image>();

        toastText = CreateChildTmp(toastObj.transform, "", 18f, Color.white, TextAlignmentOptions.Center);
        toastText.fontStyle = FontStyles.Bold;
        toastText.margin = new Vector4(30f, 0f, 10f, 3f);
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
        StartCoroutine(AnimatePopIn(toastObj.transform));
        yield return new WaitForSecondsRealtime(seconds);
        if (toastObj != null)
            toastObj.SetActive(false);
        toastRoutine = null;
    }

    // =========================================================================
    // 7. TOP-RIGHT PAUSE BUTTON (DARK ICON KONTRAS) + MODAL PAUSED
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
        gRt.anchoredPosition = new Vector2(-20f, -14f);
        gRt.sizeDelta = new Vector2(60f, 80f);

        GameObject btnObj = new GameObject("Btn_Pause_Cila", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
        btnObj.transform.SetParent(pauseButtonGroup.transform, false);
        RectTransform btnRt = btnObj.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.5f, 1f);
        btnRt.anchorMax = new Vector2(0.5f, 1f);
        btnRt.pivot = new Vector2(0.5f, 1f);
        btnRt.anchoredPosition = Vector2.zero;
        btnRt.sizeDelta = new Vector2(56f, 56f);

        UnityEngine.UI.Image bg = btnObj.GetComponent<UnityEngine.UI.Image>();
        bg.sprite = sRoundWood;
        bg.color = Color.white;
        bg.preserveAspect = true;
        AddHardShadow(btnObj, new Vector2(0f, -3f));

        // Ikon pause warna InkDark agar sangat kontras di atas lingkaran krem!
        CreateIcon(btnObj.transform, "Icon", sIconPause, InkDark, new Vector2(22f, 22f));

        UnityEngine.UI.Button pBtn = btnObj.GetComponent<UnityEngine.UI.Button>();
        pBtn.transition = Selectable.Transition.None;
        pBtn.onClick.AddListener(TogglePause);
        AttachHoverScaleAndSfx(btnObj);

        // Badge ESC kecil
        GameObject escBadge = new GameObject("EscHint", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        escBadge.transform.SetParent(pauseButtonGroup.transform, false);
        RectTransform ebRt = escBadge.GetComponent<RectTransform>();
        ebRt.anchorMin = new Vector2(0.5f, 0f);
        ebRt.anchorMax = new Vector2(0.5f, 0f);
        ebRt.pivot = new Vector2(0.5f, 0f);
        ebRt.anchoredPosition = Vector2.zero;
        ebRt.sizeDelta = new Vector2(48f, 20f);
        UnityEngine.UI.Image ebImg = escBadge.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(ebImg, sCardWhite, WoodFrame, 2.5f);
        ebImg.raycastTarget = false;
        TMP_Text ebTmp = CreateChildTmp(escBadge.transform, "ESC", 11f, PaperBtn, TextAlignmentOptions.Center);
        ebTmp.fontStyle = FontStyles.Bold;

        // Pause Modal
        pauseModal = new GameObject("PauseModal_Cila", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        pauseModal.transform.SetParent(mainCanvas.transform, false);
        ResetStretchRect(pauseModal.GetComponent<RectTransform>());
        pauseModal.GetComponent<UnityEngine.UI.Image>().color = ScrimDark;

        RectTransform card = CreateCilaModalCard(pauseModal.transform, "PAUSED", CilaGold, InkDark, new Vector2(390f, 416f));

        pauseEntries.Clear();
        pauseEntries.Add(CreateNavButton(card, "RESUME", EcoGreen, EcoGreenHover, Color.white, new Vector2(0f, 106f), new Vector2(280f, 50f), TogglePause, sIconPlay, pauseEntries, 0));
        pauseEntries.Add(CreateNavButton(card, "RETRY", PaperBtn, PaperHover, InkDark, new Vector2(0f, 44f), new Vector2(280f, 50f), RestartCurrentScene, sIconRestart, pauseEntries, 1));
        MenuEntry pSound = CreateNavButton(card, "SFX: ON", PaperBtn, PaperHover, InkDark, new Vector2(0f, -18f), new Vector2(280f, 50f), OnToggleSoundClicked, sIconAudioOn, pauseEntries, 2);
        pauseSoundLabel = pSound.Button.GetComponentInChildren<TMP_Text>(true);
        pauseSoundIcon = pSound.Button.transform.Find("BtnIcon")?.GetComponent<UnityEngine.UI.Image>();
        pauseEntries.Add(pSound);
        pauseEntries.Add(CreateNavButton(card, "MENU", PaperBtn, PaperHover, InkDark, new Vector2(0f, -80f), new Vector2(280f, 50f), ReturnToStartMenu, sIconHome, pauseEntries, 3));
        pauseEntries.Add(CreateNavButton(card, "EXIT", PaperBtn, PaperHover, CoralRed, new Vector2(0f, -142f), new Vector2(280f, 50f), QuitGame, sIconExit, pauseEntries, 4));

        pauseModal.SetActive(false);
    }

    // =========================================================================
    // 8. MODAL HOW TO PLAY (VISUAL KEYCAPS + SIMBOL ATURAN, TANPA PARAGRAF)
    // =========================================================================

    private void BuildHowToModal()
    {
        if (mainCanvas == null)
            return;

        howToModal = new GameObject("HowToModal_Cila", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        howToModal.transform.SetParent(mainCanvas.transform, false);
        ResetStretchRect(howToModal.GetComponent<RectTransform>());
        howToModal.GetComponent<UnityEngine.UI.Image>().color = ScrimDark;

        RectTransform card = CreateCilaModalCard(howToModal.transform, "HOW TO PLAY", RiverTeal, Color.white, new Vector2(620f, 446f));

        AddHowToKeyRow(card, 126f, new[] { "key_a", "key_d" }, "Belok / Steer");
        AddHowToKeyRow(card, 78f, new[] { "key_w", "key_s" }, "Laju / Speed");
        AddHowToKeyRow(card, 30f, new[] { "key_1", "key_2", "key_3" }, "Organik  |  Anorganik  |  B3");
        AddHowToKeyRow(card, -18f, new[] { "key_escape" }, "Pause");

        CreateDivider(card, -54f, 540f);

        // 4 kartu simbol aturan singkat (tanpa paragraf)
        CreateMiniRulePill(card, -204f, -102f, sIconCheck, EcoGreen, "+10%");
        CreateMiniRulePill(card, -68f, -102f, sIconCross, CoralRed, "-5%");
        CreateMiniRulePill(card, 68f, -102f, sIconHeart, CoralRed, "-20 HP");
        CreateMiniRulePill(card, 204f, -102f, sIconStar, GoldDeep, "40/60/80");

        List<MenuEntry> dummy = new List<MenuEntry>();
        CreateNavButton(card, "OK", EcoGreen, EcoGreenHover, Color.white, new Vector2(0f, -172f), new Vector2(180f, 48f), CloseHowToModal, sIconCheck, dummy, 0);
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
        rRt.sizeDelta = new Vector2(540f, 42f);

        float startX = -256f;
        for (int i = 0; i < keyNames.Length; i++)
        {
            Sprite ks = LoadSimpleSprite(keyNames[i]);
            GameObject kObj = CreateIcon(row.transform, keyNames[i], ks, Color.white, new Vector2(38f, 38f));
            kObj.GetComponent<RectTransform>().anchoredPosition = new Vector2(startX + i * 44f + 20f, 0f);
        }

        CreatePositionedTmp(row.transform, label, new Vector2(72f, 0f), new Vector2(360f, 36f), 19f, InkDark, TextAlignmentOptions.MidlineLeft);
    }

    private void CreateMiniRulePill(Transform parent, float x, float y, Sprite icon, Color accent, string valText)
    {
        GameObject pill = new GameObject("RulePill_" + valText, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        pill.transform.SetParent(parent, false);
        RectTransform rt = pill.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(126f, 52f);

        UnityEngine.UI.Image img = pill.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(img, sCardWhite, PaperTile, 2.2f);
        img.raycastTarget = false;

        GameObject ico = CreateIcon(pill.transform, "Icon", icon, accent, new Vector2(22f, 22f));
        RectTransform iRt = ico.GetComponent<RectTransform>();
        iRt.anchorMin = new Vector2(0f, 0.5f);
        iRt.anchorMax = new Vector2(0f, 0.5f);
        iRt.pivot = new Vector2(0f, 0.5f);
        iRt.anchoredPosition = new Vector2(12f, 0f);

        TMP_Text t = CreateChildTmp(pill.transform, valText, 16f, InkDark, TextAlignmentOptions.MidlineLeft);
        t.fontStyle = FontStyles.Bold;
        t.margin = new Vector4(40f, 0f, 6f, 0f);
    }

    // =========================================================================
    // 9. START MENU MINIMALIS PRO (TANPA TEKS FILLER / SDG / UNITY)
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

        startMenuRoot = new GameObject("StartMenu_Cila", typeof(RectTransform));
        startMenuRoot.transform.SetParent(mainCanvas.transform, false);
        ResetStretchRect(startMenuRoot.GetComponent<RectTransform>());

        // Panel samping kiri hangat agar sungai 3D tetap terbuka indah di kanan
        GameObject leftBackdrop = new GameObject("LeftBackdrop", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        leftBackdrop.transform.SetParent(startMenuRoot.transform, false);
        RectTransform lbRt = leftBackdrop.GetComponent<RectTransform>();
        lbRt.anchorMin = new Vector2(0f, 0f);
        lbRt.anchorMax = new Vector2(0f, 1f);
        lbRt.pivot = new Vector2(0f, 0.5f);
        lbRt.anchoredPosition = Vector2.zero;
        lbRt.sizeDelta = new Vector2(460f, 0f);
        UnityEngine.UI.Image lbImg = leftBackdrop.GetComponent<UnityEngine.UI.Image>();
        lbImg.color = ScrimMenuLeft;
        lbImg.raycastTarget = false;

        // Lis kayu tipis di sisi kanan panel
        GameObject edgeWood = new GameObject("RightWoodEdge", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        edgeWood.transform.SetParent(leftBackdrop.transform, false);
        RectTransform ewRt = edgeWood.GetComponent<RectTransform>();
        ewRt.anchorMin = new Vector2(1f, 0f);
        ewRt.anchorMax = new Vector2(1f, 1f);
        ewRt.pivot = new Vector2(1f, 0.5f);
        ewRt.sizeDelta = new Vector2(6f, 0f);
        UnityEngine.UI.Image ewImg = edgeWood.GetComponent<UnityEngine.UI.Image>();
        ewImg.color = WoodFrame;
        ewImg.raycastTarget = false;

        // Judul Game bersih tanpa teks filler
        TMP_Text title = CreateLeftAnchoredTmp(leftBackdrop.transform, "SUNGAI\nBERSIH", new Vector2(54f, -110f), new Vector2(360f, 148f), 62f, PaperBtn);
        title.fontStyle = FontStyles.Bold;
        title.lineSpacing = -12f;
        AddHardShadow(title.gameObject, new Vector2(4f, -5f));

        // Badge Rekor berbasis simbol (bintang & trofi, tanpa kalimat panjang)
        int bestStars = PlayerPrefs.GetInt(BestStarsKey, 0);
        int bestClarity = PlayerPrefs.GetInt(BestClarityKey, 0);

        GameObject recPill = new GameObject("RecordPill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        recPill.transform.SetParent(leftBackdrop.transform, false);
        RectTransform recRt = recPill.GetComponent<RectTransform>();
        recRt.anchorMin = new Vector2(0f, 1f);
        recRt.anchorMax = new Vector2(0f, 1f);
        recRt.pivot = new Vector2(0f, 1f);
        recRt.anchoredPosition = new Vector2(54f, -272f);
        recRt.sizeDelta = new Vector2(236f, 40f);
        UnityEngine.UI.Image recImg = recPill.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(recImg, sCardWhite, WoodTrack, 2.2f);
        recImg.raycastTarget = false;

        GameObject rStar = CreateIcon(recPill.transform, "RecStar", sIconStar, CilaGold, new Vector2(20f, 20f));
        rStar.GetComponent<RectTransform>().anchoredPosition = new Vector2(-90f, 0f);
        CreatePositionedTmp(recPill.transform, $"{bestStars}/3", new Vector2(-46f, 0f), new Vector2(54f, 26f), 17f, PaperBtn, TextAlignmentOptions.MidlineLeft);

        GameObject rTrophy = CreateIcon(recPill.transform, "RecTrophy", sIconTrophy, CilaGold, new Vector2(20f, 20f));
        rTrophy.GetComponent<RectTransform>().anchoredPosition = new Vector2(18f, 0f);
        CreatePositionedTmp(recPill.transform, $"{bestClarity}%", new Vector2(68f, 0f), new Vector2(64f, 26f), 17f, PaperBtn, TextAlignmentOptions.MidlineLeft);

        // Menu Stack Kiri
        startEntries.Clear();
        GameObject stack = new GameObject("MenuStack", typeof(RectTransform));
        stack.transform.SetParent(leftBackdrop.transform, false);
        RectTransform stRt = stack.GetComponent<RectTransform>();
        stRt.anchorMin = new Vector2(0f, 1f);
        stRt.anchorMax = new Vector2(0f, 1f);
        stRt.pivot = new Vector2(0f, 1f);
        stRt.anchoredPosition = new Vector2(54f, -346f);
        stRt.sizeDelta = new Vector2(320f, 290f);

        startEntries.Add(CreateLeftMenuButton(stack.transform, "PLAY", EcoGreen, EcoGreenHover, Color.white, 0f, StartGameFromMenu, sIconPlay, startEntries, 0));
        startEntries.Add(CreateLeftMenuButton(stack.transform, "HOW TO", PaperBtn, PaperHover, InkDark, -68f, OpenHowToModal, sIconHelp, startEntries, 1));
        MenuEntry sSound = CreateLeftMenuButton(stack.transform, "SFX: ON", PaperBtn, PaperHover, InkDark, -136f, OnToggleSoundClicked, sIconAudioOn, startEntries, 2);
        startSoundLabel = sSound.Button.GetComponentInChildren<TMP_Text>(true);
        startSoundIcon = sSound.Button.transform.Find("BtnIcon")?.GetComponent<UnityEngine.UI.Image>();
        startEntries.Add(sSound);
        startEntries.Add(CreateLeftMenuButton(stack.transform, "EXIT", PaperBtn, PaperHover, CoralRed, -204f, QuitGame, sIconExit, startEntries, 3));

        isStartMenuOpen = true;
        startSel = 0;
        ApplyMenuSelectionVisuals(startEntries, startSel);
        SetGameplayHudVisible(false);
        Time.timeScale = 0f;
        startMenuRoot.transform.SetAsLastSibling();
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
        if (hpTextObj != null) hpTextObj.SetActive(visible);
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
            if (e.AccentBar != null)
                e.AccentBar.SetActive(active);
            if (e.Button != null)
                e.Button.transform.localScale = active ? Vector3.one * 1.03f : Vector3.one;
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
        howToModal.SetActive(true);
        howToModal.transform.SetAsLastSibling();
        StartCoroutine(AnimatePopIn(howToModal.transform.GetChild(0)));
    }

    private void CloseHowToModal()
    {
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
            StartCoroutine(AnimatePopIn(pauseModal.transform.GetChild(0)));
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
        RiverFinishController finishController =
            FindFirstObjectByType<RiverFinishController>();

        if (finishController != null)
        {
            finishController.RetryFromCheckpoint();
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
    // UI BUILDERS & MOUSE/KEYBOARD AUDIO HOOKS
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
            // includeInactive = true agar teks tombol di panel non-aktif TIDAK ikut disembunyikan!
            if (tmp.GetComponentInParent<UnityEngine.UI.Button>(true) == null)
                tmp.gameObject.SetActive(false);
        }
    }

    private RectTransform CreateCilaModalCard(Transform parent, string ribbonText, Color ribbonColor, Color ribbonTextColor, Vector2 size)
    {
        GameObject woodCard = new GameObject("CilaWoodCard", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        woodCard.transform.SetParent(parent, false);
        RectTransform cardRt = woodCard.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.anchoredPosition = Vector2.zero;
        cardRt.sizeDelta = size;

        // ui_panel_wood sudah memiliki bingkai kayu hangat + kertas krem hangat (tidak perlu kotak inset abu-abu!)
        UnityEngine.UI.Image woodImg = woodCard.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(woodImg, sPanelWood, Color.white, 1.4f);
        woodImg.raycastTarget = false;
        AddHardShadow(woodCard, new Vector2(0f, -8f));

        // Pita Header Cila
        GameObject ribbon = new GameObject("CilaHeaderRibbon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        ribbon.transform.SetParent(woodCard.transform, false);
        RectTransform ribRt = ribbon.GetComponent<RectTransform>();
        ribRt.anchorMin = new Vector2(0.5f, 1f);
        ribRt.anchorMax = new Vector2(0.5f, 1f);
        ribRt.pivot = new Vector2(0.5f, 0.5f);
        ribRt.anchoredPosition = new Vector2(0f, -4f);
        ribRt.sizeDelta = new Vector2(Mathf.Min(size.x - 60f, 360f), 62f);

        UnityEngine.UI.Image ribImg = ribbon.GetComponent<UnityEngine.UI.Image>();
        if (sRibbonTitle != null)
        {
            ribImg.sprite = sRibbonTitle;
            ribImg.type = UnityEngine.UI.Image.Type.Simple;
            ribImg.color = ribbonColor == CilaGold ? Color.white : ribbonColor;
        }
        else
        {
            ribImg.color = ribbonColor;
        }
        ribImg.raycastTarget = false;
        AddHardShadow(ribbon, new Vector2(0f, -3f));

        TMP_Text rTmp = CreateChildTmp(ribbon.transform, ribbonText, 26f, ribbonTextColor, TextAlignmentOptions.Center);
        rTmp.fontStyle = FontStyles.Bold;

        return cardRt;
    }

    private MenuEntry CreateLeftMenuButton(Transform parent, string label, Color normalBg, Color hoverBg, Color textColor, float y, System.Action onClick, Sprite icon, List<MenuEntry> group, int idx)
    {
        MenuEntry entry = CreateNavButton(parent, label, normalBg, hoverBg, textColor, Vector2.zero, new Vector2(320f, 54f), onClick, icon, group, idx, false);
        RectTransform rt = entry.Button.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(0f, y);
        return entry;
    }

    private MenuEntry CreateNavButton(Transform parent, string label, Color normalBg, Color hoverBg, Color textColor, Vector2 pos, Vector2 size, System.Action onClick, Sprite icon, List<MenuEntry> group, int idx, bool isResultGroup = false)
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

        return DecorateNavButton(btn, label, normalBg, hoverBg, textColor, icon, onClick, group, idx, isResultGroup);
    }

    private MenuEntry ConfigureBottomResultButton(UnityEngine.UI.Button existingBtn, string label, Color normalBg, Color hoverBg, Color textColor, float x, float y, Sprite icon, System.Action onClick, List<MenuEntry> group, int idx, bool isResultGroup)
    {
        RectTransform rt = existingBtn.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(212f, 54f);

        return DecorateNavButton(existingBtn, label, normalBg, hoverBg, textColor, icon, onClick, group, idx, isResultGroup);
    }

    private MenuEntry DecorateNavButton(UnityEngine.UI.Button btn, string label, Color normalBg, Color hoverBg, Color textColor, Sprite icon, System.Action onClick, List<MenuEntry> group, int idx, bool isResultGroup)
    {
        UnityEngine.UI.Image img = btn.GetComponent<UnityEngine.UI.Image>();
        ApplySliced(img, sBtnWhite, normalBg, 2f);
        btn.transition = Selectable.Transition.None;

        GameObject accent = new GameObject("SelectAccent", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        accent.transform.SetParent(btn.transform, false);
        RectTransform aRt = accent.GetComponent<RectTransform>();
        aRt.anchorMin = new Vector2(0f, 0f);
        aRt.anchorMax = new Vector2(0f, 1f);
        aRt.pivot = new Vector2(0f, 0.5f);
        aRt.offsetMin = new Vector2(6f, 8f);
        aRt.offsetMax = new Vector2(11f, -6f);
        UnityEngine.UI.Image aImg = accent.GetComponent<UnityEngine.UI.Image>();
        aImg.color = CilaGold;
        aImg.raycastTarget = false;
        accent.SetActive(false);

        GameObject arrow = CreateIcon(btn.transform, "SelectArrow", sIconArrow, normalBg == EcoGreen ? CilaGold : GoldDeep, new Vector2(16f, 16f));
        RectTransform arRt = arrow.GetComponent<RectTransform>();
        arRt.anchorMin = new Vector2(1f, 0.5f);
        arRt.anchorMax = new Vector2(1f, 0.5f);
        arRt.pivot = new Vector2(1f, 0.5f);
        arRt.anchoredPosition = new Vector2(-14f, 2f);
        arrow.SetActive(false);

        if (icon != null && btn.transform.Find("BtnIcon") == null)
        {
            GameObject icObj = CreateIcon(btn.transform, "BtnIcon", icon, textColor, new Vector2(22f, 22f));
            RectTransform icRt = icObj.GetComponent<RectTransform>();
            icRt.anchorMin = new Vector2(0f, 0.5f);
            icRt.anchorMax = new Vector2(0f, 0.5f);
            icRt.pivot = new Vector2(0f, 0.5f);
            icRt.anchoredPosition = new Vector2(20f, 2f);
        }

        // Pastikan TMP_Text selalu aktif dan stretch penuh di dalam tombol!
        TMP_Text tmp = btn.GetComponentInChildren<TMP_Text>(true);
        if (tmp == null)
            tmp = CreateChildTmp(btn.transform, label, 19f, textColor, TextAlignmentOptions.Center);
        else
        {
            tmp.gameObject.SetActive(true);
            ResetStretchRect(tmp.GetComponent<RectTransform>());
        }

        tmp.text = label;
        tmp.color = textColor;
        tmp.fontSize = 19f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.enableAutoSizing = false;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.margin = icon != null ? new Vector4(30f, 0f, 22f, 4f) : new Vector4(12f, 0f, 12f, 4f);
        tmp.raycastTarget = false;

        // Mouse hover & mouse click sound + sinkronisasi highlight
        EventTrigger trigger = btn.gameObject.GetComponent<EventTrigger>() ?? btn.gameObject.AddComponent<EventTrigger>();

        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            bool changed = false;
            if (group == startEntries && startSel != idx) { startSel = idx; ApplyMenuSelectionVisuals(startEntries, startSel); changed = true; }
            else if (group == pauseEntries && pauseSel != idx) { pauseSel = idx; ApplyMenuSelectionVisuals(pauseEntries, pauseSel); changed = true; }
            else if (isResultGroup && resultSel != idx) { resultSel = idx; ApplyMenuSelectionVisuals(group, resultSel); changed = true; }
            else if (group.Count == 0) { btn.transform.localScale = Vector3.one * 1.03f; changed = true; }

            if (changed)
                GameSfx.PlayClick();
        });
        trigger.triggers.Add(enter);

        if (group.Count == 0)
        {
            EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => btn.transform.localScale = Vector3.one);
            trigger.triggers.Add(exit);
        }

        EventTrigger.Entry down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        down.callback.AddListener(_ => GameSfx.PlayClick());
        trigger.triggers.Add(down);

        return new MenuEntry
        {
            Button = btn,
            Background = img,
            ArrowObj = arrow,
            AccentBar = accent,
            NormalBg = normalBg,
            HoverBg = hoverBg,
            OnInvoke = onClick
        };
    }

    private static void AttachHoverScaleAndSfx(GameObject target)
    {
        EventTrigger trigger = target.GetComponent<EventTrigger>() ?? target.AddComponent<EventTrigger>();

        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ =>
        {
            target.transform.localScale = Vector3.one * 1.04f;
            GameSfx.PlayClick();
        });
        trigger.triggers.Add(enter);

        EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => target.transform.localScale = Vector3.one);
        trigger.triggers.Add(exit);

        EventTrigger.Entry down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        down.callback.AddListener(_ => GameSfx.PlayClick());
        trigger.triggers.Add(down);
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
        img.color = PaperDivider;
        img.raycastTarget = false;
    }

    private static TMP_Text CreateChildTmp(Transform parent, string text, float fontSize, Color color, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        ResetStretchRect(obj.GetComponent<RectTransform>());
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = align;
        tmp.enableAutoSizing = false;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static TMP_Text CreatePositionedTmp(Transform parent, string text, Vector2 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions align)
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
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = align;
        tmp.enableAutoSizing = false;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static TMP_Text CreateLeftAnchoredTmp(Transform parent, string text, Vector2 pos, Vector2 size, float fontSize, Color color)
    {
        GameObject obj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.enableAutoSizing = false;
        tmp.raycastTarget = false;
        return tmp;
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

    private static void AddHardShadow(GameObject target, Vector2 distance)
    {
        if (!target.TryGetComponent(out Shadow shadow))
            shadow = target.AddComponent<Shadow>();
        shadow.effectColor = WoodShadow;
        shadow.effectDistance = distance;
    }

    private IEnumerator AnimatePopIn(Transform target)
    {
        if (target == null)
            yield break;

        float elapsed = 0f;
        const float duration = 0.15f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float s = 1f + 2.2f * Mathf.Pow(t - 1f, 3f) + 1.2f * Mathf.Pow(t - 1f, 2f);
            target.localScale = Vector3.one * Mathf.LerpUnclamped(0.80f, 1f, s);
            yield return null;
        }
        target.localScale = Vector3.one;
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
    // SPRITE LOADER (9-SLICE PRESISI DARI RESOURCES)
    // =========================================================================

    private void LoadSprites()
    {
        sPanelWood = LoadSlicedSprite("ui_panel_wood", new Vector4(24, 24, 24, 24));
        sBtnWhite = LoadSlicedSprite("ui_btn_slice", new Vector4(28, 32, 28, 24));
        sCardWhite = LoadSlicedSprite("ui_card_white", new Vector4(24, 24, 24, 24));

        sRoundWood = LoadSimpleSprite("ui_round_wood");
        sBoatMarker = LoadSimpleSprite("ui_boat_marker");
        sRibbonTitle = LoadSimpleSprite("ribbon_title");
        sIconPause = LoadSimpleSprite("icon_pause");
        sIconHeart = LoadSimpleSprite("icon_heart");
        sIconStar = LoadSimpleSprite("icon_star");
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
