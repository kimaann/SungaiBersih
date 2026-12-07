using UnityEngine;
using UnityEngine.UI;

// Mengelola HP kapal, cooldown kebal tabrakan, warna teks HP kritis, dan reset HP saat respawn checkpoint.
// ExecutionOrder -10 agar BoatHealth memproses damage sebelum BoatCollisionResponse memicu SFX/shake.
[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(Rigidbody))]
public class BoatHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 100; // bisa juga diubah ini jadi 200
    [SerializeField] private int damagePerHit = 20; // ini bisa disesuaikan jika mau 10 berarti 10
    [SerializeField] private float damageCooldown = 1f;

    [Header("UI")]
    [SerializeField] private Text healthText;

    [Header("Game Flow")]
    [SerializeField] private RiverFinishController finishController;

    private int currentHealth;
    private float nextDamageTime;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public int DamagePerHit => damagePerHit;
    public bool IsAlive => currentHealth > 0;
    public float LastDamageTime { get; private set; } = -999f;

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        damagePerHit = Mathf.Max(1, damagePerHit);
        damageCooldown = Mathf.Max(0f, damageCooldown);

        currentHealth = maxHealth;
        UpdateHealthText();
    }

    private void Start()
    {
        if (finishController == null)
            finishController = FindFirstObjectByType<RiverFinishController>();
    }

    // Dipanggil oleh EnvironmentCheckpointManager ketika kapal respawn di checkpoint.
    // fungsi untuk mengembalikan hp menjadi penuh, cooldown, mengupdate tulisan hp
    // fungsi isi ulang nyawa saat respawn
    public void RestoreToMaxHealth()
    {
        currentHealth = maxHealth;
        nextDamageTime = Time.time + damageCooldown;
        UpdateHealthText();
    }

    // mekanik damage kapal
    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.collider.CompareTag("Obstacle")) return; //untuk cek tag ini yang ngebedain obstacle sama trash ga memberika damage

        // Abaikan kayu yang sudah terpental agar tidak memicu double damage.
        MovingObstacle movingObstacle = collision.collider.GetComponentInParent<MovingObstacle>();
        if (movingObstacle != null && !movingObstacle.enabled) return; // movingobstacle dinonaktifkan after kayunya di tabrak biar pergerakan nya fisika natural

        if (currentHealth <= 0 || Time.time < nextDamageTime) return; // ini buat cooldown hit 1 detik biar kebal

        nextDamageTime = Time.time + damageCooldown;
        LastDamageTime = Time.time;
        currentHealth = Mathf.Max(0, currentHealth - damagePerHit); // pengurangan hp kapal -20
        UpdateHealthText();

        if (currentHealth <= 0 && finishController != null)
            finishController.NotifyBoatHealthDepleted();
    }

    private void UpdateHealthText()
    {
        if (healthText == null) return;
        healthText.text = $"HP: {currentHealth}/{maxHealth}";
        healthText.color = currentHealth <= 40
            ? new Color32(190, 42, 32, 255)
            : new Color32(58, 31, 24, 255);
    }
}











































// =========================================================================
// CONTEKAN CEPAT: BoatHealth.cs (HP KAPAL)
// =========================================================================
// Nempel di: GameObject "Boat" (cek Inspector -> komponen "Boat Health").
// Urutan jalan: ExecutionOrder -10 (jalan sebelum BoatCollisionResponse agar LastDamageTime tercatat duluan).
//
// Ringkasan isi:
// - Awake()              : Set HP awal = maxHealth (100) dan tampilkan teks HP.
// - RestoreToMaxHealth() : Dipanggil checkpoint teman saat respawn -> isi HP penuh + kebal 1 detik.
// - OnCollisionEnter()   : Cek tag "Obstacle" -> abaikan kayu mati -> cek cooldown -> kurangi HP -> cek Game Over.
// - UpdateHealthText()   : Ubah tulisan "HP: X/100", warna merah jika HP <= 40.
//
// Cara Live-Edit cepat:
// - Ubah nyawa / damage / cooldown: cukup ubah di Inspector Boat (Max Health, Damage Per Hit, Damage Cooldown).
// - Ubah batas HP kritis (merah): ubah angka 40 di fungsi UpdateHealthText().
// - Ubah jumlah ikon hati di layar: buka CilaPaperUITheme.cs (lihat contekan di paling bawah file itu).
