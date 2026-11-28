using TMPro;
using UnityEngine;

namespace CoffeeCorner
{
    /// <summary>
    /// Menampilkan teks prompt interaksi (mis. "[E] Buka pintu") di tengah-bawah layar.
    /// </summary>
    public class InteractionPromptUI : MonoBehaviour
    {
        [Tooltip("Teks TMP untuk prompt.")]
        [SerializeField] private TMP_Text promptText;

        [Tooltip("Objek yang ditampilkan/disembunyikan (mis. panel latar). Kosong = objek teks itu sendiri.")]
        [SerializeField] private GameObject root;

        private GameObject Target => root != null ? root : (promptText != null ? promptText.gameObject : null);

        private void Awake()
        {
            Hide();
        }

        public void Show(string message)
        {
            if (promptText == null) return;
            if (promptText.text != message) promptText.text = message;
            if (!Target.activeSelf) Target.SetActive(true);
        }

        public void Hide()
        {
            var target = Target;
            if (target != null && target.activeSelf) target.SetActive(false);
        }
    }
}
