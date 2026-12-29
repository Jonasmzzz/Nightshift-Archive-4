using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Raycast aus der Bildmitte; zeigt den Hinweis und löst mit der Benutzen-Taste aus.</summary>
    public class Interactor : MonoBehaviour
    {
        public Camera playerCamera;
        public float range = 2.0f;
        [Tooltip("So weit darf man neben kleine Dinge zielen (Lichtschalter, Riegel, Spion).")]
        public float assist = 0.11f;

        /// <summary>Bis zu dieser Größe (längste Kante) zählt etwas als klein und bekommt die Zielhilfe.</summary>
        const float Small = 0.45f;

        readonly RaycastHit[] near = new RaycastHit[24];

        void Update()
        {
            var hud = HUD.Instance;
            if (hud == null) return;
            bool pressed = KeyBinds.Down(KeyBinds.Bind.Interact);

            if (GameState.Blocked || GameState.Scare || GameState.Driving || GameState.Puzzle)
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

            var target = Aim();
            if (target == null && PlaceCamera(hud, pressed)) return;
            hud.SetPrompt(target != null ? target.Prompt : null);
            if (pressed && target != null) target.Interact();
        }

        /// <summary>Mit der eigenen Kamera in der Hand lässt sie sich auf jede Fläche in Reichweite stellen.</summary>
        bool PlaceCamera(HUD hud, bool pressed)
        {
            var bag = Inventory.Instance;
            if (bag == null || !bag.Holding(OwnCamera.Item)) return false;
            var eye = playerCamera.transform.position;
            if (!Physics.Raycast(eye, playerCamera.transform.forward, out var hit, range, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
                return false;
            hud.SetPrompt("Kamera aufstellen");
            if (pressed) OwnCamera.Instance.Place(hit.point, hit.normal, eye);
            return true;
        }

        /// <summary>
        /// Worauf man zielt: was genau unter dem Fadenkreuz liegt. Liegt dort nichts oder nur etwas Großes
        /// (eine Tür), gewinnt ein kleines Teil knapp daneben – aber nie durch eine Wand hindurch.
        /// </summary>
        public Interactable Aim()
        {
            var eye = playerCamera.transform.position;
            var forward = playerCamera.transform.forward;
            Interactable direct = null;
            bool big = false;
            if (Physics.Raycast(eye, forward, out var hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                direct = hit.collider.GetComponentInParent<Interactable>();
                big = Size(hit.collider) > Small;
            }
            if (direct != null && !big) return direct;

            int count = Physics.SphereCastNonAlloc(eye, assist, forward, near, range, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide);
            Interactable best = null;
            float bestAngle = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var collider = near[i].collider;
                if (Size(collider) > Small) continue;
                var thing = collider.GetComponentInParent<Interactable>();
                if (thing == null) continue;
                var center = collider.bounds.center;
                float angle = Vector3.Angle(forward, center - eye);
                if (angle >= bestAngle || !Visible(eye, collider, thing)) continue;
                best = thing;
                bestAngle = angle;
            }
            return best != null ? best : direct;
        }

        static float Size(Collider collider)
        {
            var size = collider.bounds.size;
            return Mathf.Max(size.x, Mathf.Max(size.y, size.z));
        }

        static bool Visible(Vector3 eye, Collider target, Interactable thing)
        {
            if (!Physics.Linecast(eye, target.bounds.center, out var block, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return true;
            // Nur wenn das Teil selbst an der getroffenen Fläche sitzt. Alles hinter einer Wand oder
            // auf der anderen Seite des Türblatts bleibt unerreichbar.
            return block.collider.GetComponentInParent<Interactable>() == thing
                   || target.bounds.SqrDistance(block.point) < 0.015f * 0.015f;
        }
    }
}
