using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CoffeeCorner
{
    /// <summary>
    /// Tombol P: post-processing ON/OFF untuk perbandingan dari sudut kamera yang sama.
    /// Mematikan Volume (Global + Local DoF) dan, opsional, Renderer Feature (SSAO).
    /// Label "Post-processing: ON/OFF" tampil sebentar di pojok kanan atas.
    /// </summary>
    public class PostProcessToggle : MonoBehaviour
    {
        [Tooltip("Volume yang di-toggle (Global Volume, Local Volume DoF).")]
        [SerializeField] private Volume[] volumes;

        [Tooltip("Renderer Feature yang ikut di-toggle, mis. Screen Space Ambient Occlusion. Boleh kosong. Status aslinya dikembalikan saat keluar Play Mode.")]
        [SerializeField] private ScriptableRendererFeature[] rendererFeatures;

        [Tooltip("Tombol toggle.")]
        [SerializeField] private Key toggleKey = Key.P;

        [Tooltip("Label status di pojok kanan atas.")]
        [SerializeField] private TMP_Text statusLabel;

        [Tooltip("Lama label tampil (detik).")]
        [SerializeField, Range(0.5f, 5f)] private float labelDuration = 1.5f;

        private bool _isOn = true;
        private float _hideLabelAt;
        private bool[] _featureInitialState;

        /// <summary>Status post-processing saat ini.</summary>
        public bool IsOn => _isOn;

        private void Start()
        {
            if (rendererFeatures != null)
            {
                _featureInitialState = new bool[rendererFeatures.Length];
                for (int i = 0; i < rendererFeatures.Length; i++)
                    _featureInitialState[i] = rendererFeatures[i] != null && rendererFeatures[i].isActive;
            }
            if (statusLabel != null) statusLabel.gameObject.SetActive(false);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard[toggleKey].wasPressedThisFrame)
                SetPostProcessing(!_isOn);

            if (statusLabel != null && statusLabel.gameObject.activeSelf && Time.unscaledTime >= _hideLabelAt)
                statusLabel.gameObject.SetActive(false);
        }

        /// <summary>Nyalakan/matikan post-processing. showLabel = tampilkan label status di pojok kanan atas.</summary>
        public void SetPostProcessing(bool on, bool showLabel = true)
        {
            _isOn = on;

            if (volumes != null)
                foreach (var v in volumes)
                    if (v != null) v.enabled = on;

            if (rendererFeatures != null)
                for (int i = 0; i < rendererFeatures.Length; i++)
                    if (rendererFeatures[i] != null)
                        rendererFeatures[i].SetActive(on && (_featureInitialState == null || _featureInitialState[i]));

            if (statusLabel != null && showLabel)
            {
                statusLabel.text = on ? "Post-processing: ON" : "Post-processing: OFF";
                statusLabel.gameObject.SetActive(true);
                _hideLabelAt = Time.unscaledTime + labelDuration;
            }
        }

        private void OnDisable()
        {
            // Renderer Feature adalah aset: kembalikan ke status awal supaya tidak tersimpan OFF.
            if (rendererFeatures == null || _featureInitialState == null) return;
            for (int i = 0; i < rendererFeatures.Length; i++)
                if (rendererFeatures[i] != null) rendererFeatures[i].SetActive(_featureInitialState[i]);
        }
    }
}
