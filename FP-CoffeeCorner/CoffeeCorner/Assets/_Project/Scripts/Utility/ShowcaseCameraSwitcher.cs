using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace CoffeeCorner
{
    /// <summary>
    /// Tombol 1-4 pindah ke kamera showcase, 0 kembali ke kamera player.
    /// Kontrol player dinonaktifkan selama mode showcase.
    /// </summary>
    public class ShowcaseCameraSwitcher : MonoBehaviour
    {
        [Tooltip("Kamera player (first-person).")]
        [SerializeField] private Camera playerCamera;

        [Tooltip("Kamera showcase, urutan = tombol 1, 2, 3, 4.")]
        [SerializeField] private Camera[] showcaseCameras;

        [Tooltip("Komponen yang dimatikan selama mode showcase (PlayerController, Interactor).")]
        [SerializeField] private Behaviour[] disableInShowcase;

        [Tooltip("Objek UI yang disembunyikan selama mode showcase (mis. crosshair).")]
        [SerializeField] private GameObject[] hideInShowcase;

        private static readonly Key[] DigitKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
        private static readonly Key[] NumpadKeys = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4 };

        /// <summary>Kamera yang aktif: -1 = kamera player, 0..3 = kamera showcase (tombol 1..4).</summary>
        public int ActiveIndex { get; private set; } = -1;

        /// <summary>Aktifkan kamera dari script lain (mis. saat ganti suasana siang/malam).</summary>
        public void SetActiveCamera(int index)
        {
            int count = showcaseCameras != null ? showcaseCameras.Length : 0;
            ActivateCamera(index >= 0 && index < count ? index : -1);
        }

        private void Start()
        {
            // Semua kamera wajib Post Processing ON.
            EnablePostProcessing(playerCamera);
            if (showcaseCameras != null)
                foreach (var cam in showcaseCameras) EnablePostProcessing(cam);

            ActivateCamera(-1);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard[Key.Digit0].wasPressedThisFrame || keyboard[Key.Numpad0].wasPressedThisFrame)
            {
                ActivateCamera(-1);
                return;
            }

            int count = showcaseCameras != null ? Mathf.Min(showcaseCameras.Length, DigitKeys.Length) : 0;
            for (int i = 0; i < count; i++)
            {
                if (keyboard[DigitKeys[i]].wasPressedThisFrame || keyboard[NumpadKeys[i]].wasPressedThisFrame)
                {
                    ActivateCamera(i);
                    return;
                }
            }
        }

        /// <summary>index -1 = kamera player.</summary>
        private void ActivateCamera(int index)
        {
            bool showcase = index >= 0;
            ActiveIndex = index;

            if (showcaseCameras != null)
                for (int i = 0; i < showcaseCameras.Length; i++)
                    if (showcaseCameras[i] != null) showcaseCameras[i].enabled = i == index;

            if (playerCamera != null) playerCamera.enabled = !showcase;

            if (disableInShowcase != null)
                foreach (var b in disableInShowcase)
                    if (b != null) b.enabled = !showcase;

            if (hideInShowcase != null)
                foreach (var go in hideInShowcase)
                    if (go != null) go.SetActive(!showcase);
        }

        private static void EnablePostProcessing(Camera cam)
        {
            if (cam == null) return;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }
    }
}
