using UnityEngine;

namespace CoffeeCorner
{
    /// <summary>
    /// Interaksi #2: membuka/menutup pintu dengan rotasi lokal sumbu Y.
    /// Pasang di objek parent yang pivot-nya berada di engsel;
    /// mesh + collider ada di child sehingga ikut berputar.
    /// </summary>
    public class DoorToggle : MonoBehaviour, IInteractable
    {
        [Tooltip("Sudut buka pintu (derajat). Negatif = membuka ke arah sebaliknya.")]
        [SerializeField, Range(-180f, 180f)] private float openAngle = 90f;

        [Tooltip("Kecepatan animasi buka/tutup.")]
        [SerializeField, Range(0.5f, 15f)] private float openSpeed = 4f;

        [Tooltip("Pintu terbuka saat mulai.")]
        [SerializeField] private bool startOpen;

        private Quaternion _closedRotation;
        private bool _isOpen;

        public bool IsOpen => _isOpen;

        public string Prompt => _isOpen ? "Tutup pintu" : "Buka pintu";

        private void Awake()
        {
            _closedRotation = transform.localRotation;
            _isOpen = startOpen;
            transform.localRotation = TargetRotation();
        }

        private void Update()
        {
            transform.localRotation = Quaternion.Slerp(
                transform.localRotation, TargetRotation(), openSpeed * Time.deltaTime);
        }

        public void Interact()
        {
            _isOpen = !_isOpen;
        }

        private Quaternion TargetRotation()
        {
            return _isOpen ? _closedRotation * Quaternion.Euler(0f, openAngle, 0f) : _closedRotation;
        }
    }
}
