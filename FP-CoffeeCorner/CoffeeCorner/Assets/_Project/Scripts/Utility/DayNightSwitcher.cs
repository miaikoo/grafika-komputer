using UnityEngine;
using UnityEngine.InputSystem;

namespace CoffeeCorner
{
    /// <summary>
    /// Tombol L: ganti suasana Siang ↔ Malam saat aplikasi berjalan.
    ///
    /// Scene_Day dan Scene_Night adalah ruangan yang sama dengan lightmap hasil bake masing-masing.
    /// Cahaya Baked tersimpan di lightmap, jadi mematikan/menyalakan lampu saat runtime tidak mengubahnya.
    /// Karena itu pergantian suasana dilakukan dengan memuat scene pasangan (lightmap yang sesuai ikut dimuat),
    /// sementara posisi & arah pandang player, kamera showcase aktif, dan status post-processing dibawa
    /// sehingga terasa seperti satu ruangan yang suasananya berganti.
    /// </summary>
    [DefaultExecutionOrder(100)] // Start() setelah ShowcaseCameraSwitcher & PostProcessToggle
    public class DayNightSwitcher : MonoBehaviour
    {
        [Header("Pergantian")]
        [Tooltip("Tombol untuk ganti suasana siang/malam.")]
        [SerializeField] private Key toggleKey = Key.L;

        [Tooltip("Nama scene pasangan yang dimuat (Scene_Day ↔ Scene_Night). Harus ada di Build Settings.")]
        [SerializeField] private string targetScene = "Scene_Night";

        [Header("Transisi")]
        [Tooltip("Lama layar menggelap dan menerang kembali (detik). 0 = langsung.")]
        [SerializeField, Range(0f, 2f)] private float fadeDuration = 0.4f;

        [Tooltip("Warna layar saat transisi.")]
        [SerializeField] private Color fadeColor = Color.black;

        [Header("Yang dibawa ke scene berikutnya")]
        [Tooltip("Player: posisi & arah pandang.")]
        [SerializeField] private PlayerController player;

        [Tooltip("Kamera showcase yang sedang aktif (tombol 1-4 / 0).")]
        [SerializeField] private ShowcaseCameraSwitcher cameraSwitcher;

        [Tooltip("Status post-processing ON/OFF (tombol P).")]
        [SerializeField] private PostProcessToggle postProcess;

        // State yang dibawa antar-scene (static = tetap ada walau scene berganti).
        private static bool _hasState;
        private static Vector3 _position;
        private static float _yaw, _pitch;
        private static int _cameraIndex = -1;
        private static bool _postProcessOn = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _hasState = false;
            _cameraIndex = -1;
            _postProcessOn = true;
        }

        private void Start()
        {
            if (!_hasState) return;
            _hasState = false;

            if (player != null) player.Teleport(_position, _yaw, _pitch);
            if (cameraSwitcher != null) cameraSwitcher.SetActiveCamera(_cameraIndex);
            if (postProcess != null && !_postProcessOn) postProcess.SetPostProcessing(false, showLabel: false);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || ScreenFader.IsBusy || !keyboard[toggleKey].wasPressedThisFrame) return;

            if (string.IsNullOrEmpty(targetScene) || !Application.CanStreamedLevelBeLoaded(targetScene))
            {
                Debug.LogWarning($"[CoffeeCorner] Scene '{targetScene}' tidak ada di Build Settings, tidak bisa ganti suasana.");
                return;
            }
            ScreenFader.FadeAndLoad(targetScene, fadeDuration, fadeColor, SaveState);
        }

        /// <summary>Dipanggil tepat sebelum scene pasangan dimuat (setelah layar gelap).</summary>
        private void SaveState()
        {
            _hasState = true;
            if (player != null)
            {
                _position = player.transform.position;
                _yaw = player.transform.eulerAngles.y;
                _pitch = player.Pitch;
            }
            _cameraIndex = cameraSwitcher != null ? cameraSwitcher.ActiveIndex : -1;
            _postProcessOn = postProcess == null || postProcess.IsOn;
        }
    }
}
