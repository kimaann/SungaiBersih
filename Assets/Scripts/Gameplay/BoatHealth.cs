using UnityEngine;
using UnityEngine.UI;

// Mengelola HP kapal, cooldown kebal tabrakan, warna teks HP kritis, dan reset HP saat respawn checkpoint.
// ExecutionOrder -10 agar BoatHealth memproses damage sebelum BoatCollisionResponse memicu SFX/shake.
[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(Rigidbody))]
public class BoatHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private int damagePerHit = 20;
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
    public void RestoreToMaxHealth()
    {
        currentHealth = maxHealth;
        nextDamageTime = Time.time + damageCooldown;
        UpdateHealthText();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.collider.CompareTag("Obstacle")) return;

        // Abaikan kayu yang sudah terpental agar tidak memicu double damage.
        MovingObstacle movingObstacle = collision.collider.GetComponentInParent<MovingObstacle>();
        if (movingObstacle != null && !movingObstacle.enabled) return;

        if (currentHealth <= 0 || Time.time < nextDamageTime) return;

        nextDamageTime = Time.time + damageCooldown;
        LastDamageTime = Time.time;
        currentHealth = Mathf.Max(0, currentHealth - damagePerHit);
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
