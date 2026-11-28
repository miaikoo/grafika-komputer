using UnityEngine;
using UnityEngine.InputSystem;

namespace CoffeeCorner
{
    /// <summary>
    /// Raycast dari kamera ke depan tiap frame. Jika mengenai IInteractable,
    /// tampilkan prompt "[E] ..." dan panggil Interact() saat tombol ditekan.
    /// </summary>
    public class Interactor : MonoBehaviour
    {
        [Tooltip("Jarak maksimum interaksi (m).")]
        [SerializeField, Range(0.5f, 6f)] private float interactDistance = 2.5f;

        [Tooltip("Tombol interaksi.")]
        [SerializeField] private Key interactKey = Key.E;

        [Tooltip("Layer yang bisa dikenai raycast.")]
        [SerializeField] private LayerMask interactMask = ~0;

        [Tooltip("Kamera player (sumber raycast).")]
        [SerializeField] private Camera playerCamera;

        [Tooltip("UI prompt di tengah-bawah layar.")]
        [SerializeField] private InteractionPromptUI promptUI;

        /// <summary>Jarak interaksi, dipakai juga oleh InfoBoard untuk auto-close.</summary>
        public float InteractDistance => interactDistance;

        private IInteractable _current;

        private void Update()
        {
            _current = FindTarget();

            if (_current == null)
            {
                if (promptUI != null) promptUI.Hide();
                return;
            }

            if (promptUI != null) promptUI.Show($"[{interactKey}] {_current.Prompt}");

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard[interactKey].wasPressedThisFrame)
            {
                _current.Interact();
                // Perbarui teks prompt langsung (mis. "Nyalakan" -> "Matikan").
                if (promptUI != null) promptUI.Show($"[{interactKey}] {_current.Prompt}");
            }
        }

        private void OnDisable()
        {
            if (promptUI != null) promptUI.Hide();
        }

        private IInteractable FindTarget()
        {
            if (playerCamera == null) return null;

            Transform cam = playerCamera.transform;
            if (Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, interactDistance,
                    interactMask, QueryTriggerInteraction.Ignore))
            {
                // GetComponentInParent: collider di child (mis. mesh pintu) tetap terdeteksi.
                return hit.collider.GetComponentInParent<IInteractable>();
            }
            return null;
        }

        private void OnDrawGizmosSelected()
        {
            if (playerCamera == null) return;
            Transform cam = playerCamera.transform;
            Gizmos.color = _current != null ? Color.green : Color.yellow;
            Gizmos.DrawLine(cam.position, cam.position + cam.forward * interactDistance);
            Gizmos.DrawWireSphere(cam.position + cam.forward * interactDistance, 0.05f);
        }
    }
}
