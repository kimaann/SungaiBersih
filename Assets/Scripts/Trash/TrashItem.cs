using UnityEngine;

// Daftar 3 kategori jenis sampah di game ini.
public enum TrashCategory
{
    Organik,
    Anorganik,
    B3
}

public class TrashItem : MonoBehaviour
{
    [Header("Informasi Sampah")]
    [SerializeField] private string trashDisplayName = ""; // Nama sampah yang muncul di Popup (misal: "Botol Plastik")

    [SerializeField] private TrashCategory category =
        TrashCategory.Organik; // Kunci jawaban kategori sampah ini (Organik / Anorganik / B3)

    public string TrashDisplayName => trashDisplayName; // Jendela baca nama sampah
    public TrashCategory Category => category;          // Jendela baca kategori sampah
}

// =========================================================================
// CONTEKAN CEPAT: TrashItem.cs (DATA IDENTITAS SAMPAH - MILIK TEMAN)
// =========================================================================
// Nempel di: Setiap prefab sampah di Assets/Prefabs/Trash/.
// Cara Live-Edit: klik prefab sampah -> ubah Trash Display Name atau Category di Inspector.
