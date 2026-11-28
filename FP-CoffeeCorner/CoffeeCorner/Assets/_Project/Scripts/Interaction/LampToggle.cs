using UnityEngine;

namespace CoffeeCorner
{
    /// <summary>
    /// Interaksi #1: menyalakan/mematikan sekelompok lampu.
    /// Mengatur Light.enabled dan emission bohlam via MaterialPropertyBlock
    /// (shared material aset tidak diubah).
    /// Bisa dipasang di saklar (LampSwitch) maupun langsung di lampu.
    /// </summary>
    public class LampToggle : MonoBehaviour, IInteractable
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Tooltip("Light yang dinyalakan/dimatikan. Sebaiknya Mode Realtime (lampu Baked tidak berubah di runtime).")]
        [SerializeField] private Light[] lights;

        [Tooltip("Renderer bohlam yang emission-nya ikut berubah.")]
        [SerializeField] private Renderer[] bulbRenderers;

        [Tooltip("Warna emission saat menyala (HDR).")]
        [SerializeField, ColorUsage(false, true)] private Color emissionColor = new Color(1f, 0.70f, 0.40f);

        [Tooltip("Pengali intensitas emission saat menyala.")]
        [SerializeField, Range(0f, 10f)] private float emissionIntensity = 3f;

        [Tooltip("Kondisi awal lampu saat Play.")]
        [SerializeField] private bool startOn;

        private MaterialPropertyBlock _block;
        private bool _isOn;

        public bool IsOn => _isOn;

        public string Prompt => _isOn ? "Matikan lampu" : "Nyalakan lampu";

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            EnsureEmissionKeyword();
        }

        private void Start()
        {
            SetState(startOn);
        }

        public void Interact()
        {
            SetState(!_isOn);
        }

        public void SetState(bool on)
        {
            _isOn = on;

            if (lights != null)
                foreach (var l in lights)
                    if (l != null) l.enabled = on;

            if (bulbRenderers == null) return;
            Color c = on ? emissionColor * emissionIntensity : Color.black;
            foreach (var r in bulbRenderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor(EmissionColorId, c);
                r.SetPropertyBlock(_block);
            }
        }

        /// <summary>
        /// Keyword _EMISSION tidak bisa di-set lewat PropertyBlock. Jika material bohlam
        /// belum mengaktifkannya, buat instance material (runtime saja) lalu aktifkan.
        /// </summary>
        private void EnsureEmissionKeyword()
        {
            if (bulbRenderers == null) return;
            foreach (var r in bulbRenderers)
            {
                if (r == null || r.sharedMaterial == null) continue;
                if (!r.sharedMaterial.IsKeywordEnabled("_EMISSION"))
                    r.material.EnableKeyword("_EMISSION"); // r.material = instance, aset aman
            }
        }

        private void OnValidate()
        {
            // Saat nilai diubah di Inspector selama Play Mode, langsung terapkan.
            if (Application.isPlaying && _block != null) SetState(_isOn);
        }
    }
}
