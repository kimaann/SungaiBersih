
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;  // Objek yang diikuti kamera (Kapal / Boat)
    public Rigidbody boatRb;  // Rigidbody kapal (untuk baca kecepatan biar ada efek lag halus)

    [Header("Camera Position")]
    public Vector3 offset = new Vector3(0f, 13f, -15f); // Jarak kamera dari kapal (tinggi 13m, belakang 15m)
    public float lookAhead = 7f;                        // Kamera menatap 7m di depan kapal

    [Header("Smooth Follow")]
    [Range(0.01f, 0.5f)]
    public float smoothTime = 0.08f; // Kehalusan kamera mengikuti kapal (makin kecil = makin nempel)

    [Header("Subtle Parallax")]
    public float sideLag = 0.3f;       // Efek telat tipis ke samping saat belok
    public float forwardLag = 0.15f;   // Efek telat tipis ke belakang saat ngebut
    public float lagSmoothness = 10f;
    public float referenceSpeed = 7f;

    private Vector3 followVelocity;
    private Vector3 currentLag;
    private float shakeTimer;
    private float shakeDuration;
    private float shakeMagnitude;

    public void TriggerShake(float duration = 0.16f, float magnitude = 0.3f)
    {
        shakeDuration = Mathf.Max(0.01f, duration);
        shakeTimer = shakeDuration;
        shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
    }

    void Start()
    {
        if (target == null)
        {
            Debug.LogError("Camera target belum diisi!");
            enabled = false;
            return;
        }

        if (boatRb == null)
            boatRb = target.GetComponent<Rigidbody>();

        transform.position = target.position + offset;

        // Tentukan sudut kamera satu kali.
        // Sudut tetap agar tidak bergoyang tiap frame.
        Vector3 lookDirection =
            Vector3.forward * lookAhead - offset;

        transform.rotation = Quaternion.LookRotation(
            lookDirection,
            Vector3.up
        );
    }

    void LateUpdate()
    {
        if (target == null) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 velocity = Vector3.zero;

        if (boatRb != null)
        {
#if UNITY_6000_0_OR_NEWER
            velocity = boatRb.linearVelocity;
#else
            velocity = boatRb.velocity;
#endif
        }

        float speed = Mathf.Max(referenceSpeed, 0.1f);

        Vector3 desiredLag = new Vector3(
            -Mathf.Clamp(velocity.x / speed, -1f, 1f)
                * sideLag,
            0f,
            -Mathf.Clamp(velocity.z / speed, -1f, 1f)
                * forwardLag
        );

        float blend = 1f - Mathf.Exp(
            -lagSmoothness * dt
        );

        currentLag = Vector3.Lerp(
            currentLag,
            desiredLag,
            blend
        );

        Vector3 shakeOffset = Vector3.zero;
        if (shakeTimer > 0f)
        {
            shakeTimer = Mathf.Max(0f, shakeTimer - dt);
            float falloff = shakeTimer / shakeDuration;
            shakeOffset = Random.insideUnitSphere * (shakeMagnitude * falloff);
            if (shakeTimer <= 0f)
                shakeMagnitude = 0f;
        }

        Vector3 desiredPosition =
            target.position + offset + currentLag + shakeOffset;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref followVelocity,
            smoothTime,
            Mathf.Infinity,
            dt
        );
    }
}























// =========================================================================
// CONTEKAN CEPAT: CameraFollow.cs (KAMERA PENGIKUT KAPAL - MILIK TEMAN)
// =========================================================================
// Nempel di: Main Camera.
//
// Ringkasan isi:
// - Start()        : Set posisi & sudut pandang awal kamera menghadap ke depan kapal (lookAhead).
// - LateUpdate()   : Ikuti kapal dengan halus (SmoothDamp) setelah semua gerak selesai, plus efek getar jika aktif.
// - TriggerShake() : Dipanggil BoatCollisionResponse.cs untuk menggetarkan kamera saat kapal nabrak batu/kayu.
//
// Cara Live-Edit cepat:
// - Ubah tinggi / jarak kamera: langsung ubah Offset (X, Y, Z) dan Look Ahead di Inspector Main Camera.
