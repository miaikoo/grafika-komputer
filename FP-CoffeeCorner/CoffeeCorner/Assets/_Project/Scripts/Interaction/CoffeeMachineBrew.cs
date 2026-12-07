using UnityEngine;

namespace CoffeeCorner
{
    /// <summary>
    /// Interaksi mesin kopi: tekan E → "Seduh kopi" → semburan uap (VFX burst) dari steam wand.
    /// Partikel dipancarkan sekali per interaksi (ParticleSystem.Emit), bukan terus-menerus.
    /// Pasang di root mesin kopi; collider badan mesin (child) ikut terdeteksi oleh Interactor.
    /// </summary>
    public class CoffeeMachineBrew : MonoBehaviour, IInteractable
    {
        [Tooltip("Partikel semburan uap (non-loop) di ujung steam wand.")]
        [SerializeField] private ParticleSystem steamBurst;

        [Tooltip("Jumlah partikel uap per semburan.")]
        [SerializeField, Range(5, 200)] private int burstCount = 45;

        [Tooltip("Jeda minimum antar-seduhan (detik).")]
        [SerializeField, Range(0f, 5f)] private float cooldown = 1.2f;

        private float _readyAt;

        private bool Busy => Time.time < _readyAt;

        public string Prompt => Busy ? "Mesin kopi bekerja..." : "Seduh kopi";

        public void Interact()
        {
            if (Busy || steamBurst == null) return;
            _readyAt = Time.time + cooldown;
            steamBurst.Emit(burstCount);
        }
    }
}
