using UnityEngine;
using UnityEngine.InputSystem;

namespace Nachtschicht
{
    /// <summary>Raycast aus der Bildmitte; zeigt den Hinweis und löst mit [E] aus.</summary>
    public class Interactor : MonoBehaviour
    {
        public Camera playerCamera;
        public float range = 2.0f;

        void Update()
        {
            var hud = HUD.Instance;
            if (hud == null) return;
            var kb = Keyboard.current;
            bool pressed = kb != null && kb.eKey.wasPressedThisFrame;

            if (GameState.Blocked || GameState.Scare)
            {
                hud.SetPrompt(null);
                return;
            }

            if (GameState.Overlay)
            {
                hud.SetPrompt(null);
                if (pressed) hud.ClosePeephole();
                return;
            }

            if (GameState.Hidden)
            {
                hud.SetPrompt(GameState.PhoneOpen || GameState.Locked || GameState.Ended ? null : "Herauskommen");
                if (pressed && !GameState.PhoneOpen && !GameState.Locked && !GameState.Ended) HideSpot.Leave();
                return;
            }

            if (GameState.Seated || GameState.PhoneOpen || GameState.Ended || GameState.Locked)
            {
                hud.SetPrompt(null);
                return;
            }

            Interactable target = null;
            var ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (Physics.Raycast(ray, out var hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                target = hit.collider.GetComponentInParent<Interactable>();

            hud.SetPrompt(target != null ? target.Prompt : null);
            if (pressed && target != null) target.Interact();
        }
    }
}
