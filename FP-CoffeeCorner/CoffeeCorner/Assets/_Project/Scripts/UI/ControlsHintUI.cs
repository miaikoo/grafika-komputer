using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CoffeeCorner
{
    /// <summary>
    /// Panel petunjuk kontrol di pojok kiri atas. Tab untuk sembunyikan/tampilkan.
    /// </summary>
    public class ControlsHintUI : MonoBehaviour
    {
        [Tooltip("Root panel yang disembunyikan/ditampilkan.")]
        [SerializeField] private GameObject panel;

        [Tooltip("Teks TMP isi petunjuk.")]
        [SerializeField] private TMP_Text hintText;

        [Tooltip("Tombol untuk toggle panel.")]
        [SerializeField] private Key toggleKey = Key.Tab;

        [Tooltip("Tampilkan panel saat mulai.")]
        [SerializeField] private bool startVisible = true;

        [TextArea(6, 14)]
        [SerializeField] private string hint =
            "WASD  : Jalan\n" +
            "Mouse : Lihat\n" +
            "Shift : Lari\n" +
            "E     : Interaksi\n" +
            "1-4   : Kamera showcase\n" +
            "0     : Kembali ke player\n" +
            "P     : Post-processing ON/OFF\n" +
            "Tab   : Sembunyikan petunjuk\n" +
            "Esc   : Lepas cursor";

        private void Awake()
        {
            if (hintText != null) hintText.text = hint;
            if (panel != null) panel.SetActive(startVisible);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (panel != null && keyboard != null && keyboard[toggleKey].wasPressedThisFrame)
                panel.SetActive(!panel.activeSelf);
        }
    }
}
