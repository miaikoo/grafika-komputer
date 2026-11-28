using TMPro;
using UnityEngine;

namespace CoffeeCorner
{
    /// <summary>
    /// Interaksi #3 (bonus): menampilkan panel informasi (mis. menu kafe).
    /// Panel tertutup jika E ditekan lagi atau player menjauh.
    /// </summary>
    public class InfoBoard : MonoBehaviour, IInteractable
    {
        [Header("Isi")]
        [Tooltip("Judul panel informasi.")]
        [SerializeField] private string title = "Menu Hari Ini";

        [Tooltip("Isi panel informasi.")]
        [TextArea(4, 12)]
        [SerializeField] private string body =
            "Espresso ............ 18K\n" +
            "Americano ........... 22K\n" +
            "Cappuccino .......... 28K\n" +
            "Caffe Latte ......... 28K\n" +
            "Kopi Susu Gula Aren . 25K\n" +
            "Croissant ........... 20K";

        [Header("Referensi UI")]
        [Tooltip("Root panel info (default nonaktif).")]
        [SerializeField] private GameObject infoPanel;

        [Tooltip("Teks judul di panel.")]
        [SerializeField] private TMP_Text titleText;

        [Tooltip("Teks isi di panel.")]
        [SerializeField] private TMP_Text bodyText;

        [Header("Auto-close")]
        [Tooltip("Transform player untuk cek jarak.")]
        [SerializeField] private Transform player;

        [Tooltip("Panel otomatis tertutup jika player lebih jauh dari jarak ini (m). Default = interactDistance + 1.")]
        [SerializeField, Range(1f, 10f)] private float autoCloseDistance = 3.5f;

        private bool _isOpen;

        public string Prompt => _isOpen ? "Tutup menu" : "Lihat menu";

        private void Start()
        {
            SetOpen(false);
        }

        public void Interact()
        {
            SetOpen(!_isOpen);
        }

        private void Update()
        {
            if (!_isOpen || player == null) return;
            if (Vector3.Distance(player.position, transform.position) > autoCloseDistance)
                SetOpen(false);
        }

        private void SetOpen(bool open)
        {
            _isOpen = open;
            if (open)
            {
                if (titleText != null) titleText.text = title;
                if (bodyText != null) bodyText.text = body;
            }
            if (infoPanel != null) infoPanel.SetActive(open);
        }
    }
}
