
using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoatMovement))]
[RequireComponent(typeof(Rigidbody))]
public class BoatTrashCollector : MonoBehaviour
{
    [Header("Durasi Klasifikasi")]
    [SerializeField] private float classificationDuration = 5f; // Batas waktu menjawab pilah sampah (5 detik)

    private BoatMovement boatMovement;
    private Coroutine classificationRoutine;

    private bool isClassifying = false;

    public string CurrentTrashName { get; private set; }

    public TrashCategory CurrentTrashCategory { get; private set; }

    public bool IsClassifying => isClassifying;

    public float RemainingTime { get; private set; }

    public float ClassificationDuration => classificationDuration;

    // Event ketika sampah berhasil diambil
    public event Action<string, TrashCategory> OnTrashCollected;

    // Event ketika player menjawab
    public event Action<bool, TrashCategory, TrashCategory>
        OnClassificationAnswered;

    // Event ketika waktu habis
    public event Action<TrashCategory> OnClassificationTimeout;

    // Event ketika klasifikasi dibatalkan (misal Game Over / Finish)
    public event Action OnClassificationCancelled;

    void Awake()
    {
        boatMovement = GetComponent<BoatMovement>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (isClassifying)
            return;

        TrashItem trashItem =
            other.GetComponentInParent<TrashItem>();

        if (trashItem == null)
            return;

        CurrentTrashName = trashItem.TrashDisplayName;
        CurrentTrashCategory = trashItem.Category;

        isClassifying = true;

        boatMovement.SetSlowMotion(true);

        Destroy(trashItem.gameObject);

        RemainingTime = classificationDuration;

        classificationRoutine =
            StartCoroutine(ClassificationTimer());

        OnTrashCollected?.Invoke(
            CurrentTrashName,
            CurrentTrashCategory
        );
    }


    IEnumerator ClassificationTimer()
    {
        while (RemainingTime > 0f)
        {
            if (Time.timeScale > 0f)
            {
                RemainingTime -= Time.unscaledDeltaTime;
                RemainingTime = Mathf.Max(0f, RemainingTime);
            }

            yield return null;
        }

        classificationRoutine = null;

        if (!isClassifying) yield break;

        // Beritahu sistem bahwa player tidak menjawab
        OnClassificationTimeout?.Invoke(
            CurrentTrashCategory
        );

        FinishClassification();
    }

    // Membatalkan proses klasifikasi jika kapal harus respawn.
    // Tidak mengirim penalti timeout karena pemain sedang dipindahkan ke checkpoint.
    public void CancelClassificationForRespawn()
    {
        if (classificationRoutine != null)
        {
            StopCoroutine(classificationRoutine);
            classificationRoutine = null;
        }

        isClassifying = false;
        RemainingTime = 0f;
        CurrentTrashName = string.Empty;

        if (boatMovement != null)
            boatMovement.SetSlowMotion(false);

        OnClassificationCancelled?.Invoke();
    }

    // Dipanggil ketika player memilih salah satu kategori
    public void SubmitAnswer(TrashCategory selectedCategory)
    {
        if (!isClassifying) return;

        bool isCorrect =
            selectedCategory == CurrentTrashCategory;

        // Kirim hasil jawaban ke sistem lain
        OnClassificationAnswered?.Invoke(
            isCorrect,
            selectedCategory,
            CurrentTrashCategory
        );

        FinishClassification();
    }

    public void CancelClassification()
    {
        if (!isClassifying && classificationRoutine == null)
            return;

        FinishClassification();
        OnClassificationCancelled?.Invoke();
    }

    private void FinishClassification()
    {
        if (classificationRoutine != null)
        {
            StopCoroutine(classificationRoutine);
            classificationRoutine = null;
        }

        isClassifying = false;

        RemainingTime = 0f;

        // Kembalikan kecepatan kapal
        boatMovement.SetSlowMotion(false);

        CurrentTrashName = "";
    }
}

// =========================================================================
// CONTEKAN CEPAT: BoatTrashCollector.cs (AMBIL & PILAH SAMPAH - MILIK TEMAN)
// =========================================================================
// Nempel di: GameObject "Boat" (Inspector -> komponen "Boat Trash Collector").
//
// Ringkasan isi:
// - OnTriggerEnter()               : Saat kapal menyentuh sampah -> hapus sampah, nyalakan slow-motion kapal,
//                                    mulai timer 5 detik, dan kirim event OnTrashCollected ke UI.
// - ClassificationTimer()          : Hitung mundur 5 detik (berhenti jika game di-pause Time.timeScale == 0).
//                                    Kalau habis waktu -> kirim event OnClassificationTimeout.
// - SubmitAnswer(TrashCategory)    : Cek jawaban benar/salah -> kirim event OnClassificationAnswered ke UI & RiverClarityUI.
// - CancelClassificationForRespawn(): Batalkan popup tanpa penalti saat kapal respawn di checkpoint.
//
// Cara Live-Edit cepat:
// - Perpanjang / percepat waktu jawab: ubah Classification Duration (detik) di Inspector Boat.
