
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ClassificationUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject classificationPanel;
    [SerializeField] private TMP_Text trashNameText;
    [SerializeField] private Image timerBarFill;

    [Header("Classification Buttons")]
    [SerializeField] private Button btnOrganik;
    [SerializeField] private Button btnAnorganik;
    [SerializeField] private Button btnB3;

    [Header("Game References")]
    [SerializeField] private BoatTrashCollector boatTrashCollector;

    void Awake()
    {
        if (classificationPanel != null)
            classificationPanel.SetActive(false);

        if (timerBarFill != null)
            timerBarFill.fillAmount = 1f;
    }

    void OnEnable()
    {
        if (boatTrashCollector != null)
        {
            boatTrashCollector.OnTrashCollected += ShowPanel;
            boatTrashCollector.OnClassificationAnswered += HidePanel;
            boatTrashCollector.OnClassificationTimeout += HidePanel;
            boatTrashCollector.OnClassificationCancelled += HidePanelImmediate;
        }

        if (btnOrganik != null)
            btnOrganik.onClick.AddListener(ChooseOrganik);

        if (btnAnorganik != null)
            btnAnorganik.onClick.AddListener(ChooseAnorganik);

        if (btnB3 != null)
            btnB3.onClick.AddListener(ChooseB3);
    }

    void OnDisable()
    {
        if (boatTrashCollector != null)
        {
            boatTrashCollector.OnTrashCollected -= ShowPanel;
            boatTrashCollector.OnClassificationAnswered -= HidePanel;
            boatTrashCollector.OnClassificationTimeout -= HidePanel;
            boatTrashCollector.OnClassificationCancelled -= HidePanelImmediate;
        }

        if (btnOrganik != null)
            btnOrganik.onClick.RemoveListener(ChooseOrganik);

        if (btnAnorganik != null)
            btnAnorganik.onClick.RemoveListener(ChooseAnorganik);

        if (btnB3 != null)
            btnB3.onClick.RemoveListener(ChooseB3);
    }

    void Update()
    {
        if (Time.timeScale <= 0f ||
            boatTrashCollector == null ||
            !boatTrashCollector.IsClassifying)
            return;

        // Update timer bar
        float progress =
            boatTrashCollector.RemainingTime /
            boatTrashCollector.ClassificationDuration;

        timerBarFill.fillAmount = Mathf.Clamp01(progress);

        // Keyboard input (tombol angka 1, 2, 3 untuk memilih kategori sampah)
        if (Input.GetKeyDown(KeyCode.Alpha1) ||
            Input.GetKeyDown(KeyCode.Keypad1))
        {
            ChooseOrganik(); // 1 = Organik
        }

        if (Input.GetKeyDown(KeyCode.Alpha2) ||
            Input.GetKeyDown(KeyCode.Keypad2))
        {
            ChooseAnorganik(); // 2 = Anorganik
        }

        if (Input.GetKeyDown(KeyCode.Alpha3) ||
            Input.GetKeyDown(KeyCode.Keypad3))
        {
            ChooseB3(); // 3 = B3
        }
    }

    void ShowPanel(string trashName, TrashCategory category)
    {
        trashNameText.text = trashName;
        timerBarFill.fillAmount = 1f;
        classificationPanel.SetActive(true);
    }

    void HidePanelImmediate()
    {
        if (classificationPanel != null)
            classificationPanel.SetActive(false);
    }

    void HidePanel(TrashCategory category) => HidePanelImmediate();

    void HidePanel(
        bool isCorrect,
        TrashCategory selectedCategory,
        TrashCategory correctCategory) => HidePanelImmediate();

    // Button Organik
    public void ChooseOrganik()
    {
        SubmitAnswer(TrashCategory.Organik);
    }

    // Button Anorganik
    public void ChooseAnorganik()
    {
        SubmitAnswer(TrashCategory.Anorganik);
    }

    // Button B3
    public void ChooseB3()
    {
        SubmitAnswer(TrashCategory.B3);
    }

    void SubmitAnswer(TrashCategory category)
    {
        if (Time.timeScale <= 0f ||
            boatTrashCollector == null ||
            !boatTrashCollector.IsClassifying)
            return;

        boatTrashCollector.SubmitAnswer(category);
    }
}

// =========================================================================
// CONTEKAN CEPAT: ClassifationUI.cs (LOGIKA POPUP & TOMBOL 1/2/3 - MILIK TEMAN)
// =========================================================================
// Tugasnya: memunculkan/menyembunyikan panel klasifikasi, mengisi bar waktu,
// dan menerima klik tombol atau tekan keyboard angka 1 (Organik), 2 (Anorganik), 3 (B3).
// (Tampilan/gaya visual panelnya dipercantik oleh CilaPaperUITheme.cs milikmu).
//
// Cara Live-Edit cepat:
// - Ubah tombol keyboard klasifikasi: ubah KeyCode.Alpha1 / Alpha2 / Alpha3 di fungsi Update().
