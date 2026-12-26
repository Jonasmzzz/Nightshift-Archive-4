using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Die gekaufte Kamera: mit ihr in der Hand auf eine Fläche zeigen und aufstellen. Am PC ist sie dann
    /// das fünfte Bild, und unterwegs sieht man durch sie, wer im Zimmer ist.
    /// </summary>
    public class OwnCamera : Interactable
    {
        public const string Item = "kamera";

        public static OwnCamera Instance { get; private set; }

        public Camera lens;
        public Light infrared;          // nur an, solange jemand hindurchsieht

        public bool Placed { get; private set; }

        /// <summary>Steht sie so, dass sie in die Wohnung filmt?</summary>
        public bool AtHome => Placed && InFlat(transform.position);

        static bool InFlat(Vector3 p) => p.z > -4.05f && p.z < 2.3f && p.x > -1.8f && p.x < 2.4f && p.y > -0.5f && p.y < 2.7f;

        void Awake()
        {
            Instance = this;
            lens.enabled = false;
            Show(false);
        }

        void LateUpdate() => infrared.enabled = Placed && lens.enabled;

        public override string Prompt => "Kamera einpacken";

        public override void Interact()
        {
            Show(false);
            lens.enabled = false;
            Inventory.Instance.Add(Item);
            Report();
        }

        /// <summary>Aufstellen auf der getroffenen Fläche; sie schaut dorthin zurück, wo man steht.</summary>
        public void Place(Vector3 point, Vector3 normal, Vector3 eye)
        {
            var toward = eye - point;
            var flat = Vector3.ProjectOnPlane(toward, Vector3.up);
            if (Mathf.Abs(normal.y) < 0.5f) flat = Vector3.ProjectOnPlane(normal, Vector3.up); // an der Wand
            var at = point + normal * 0.045f;
            float tilt = Mathf.Clamp(Mathf.Atan2(at.y - 1.15f, Mathf.Max(1f, flat.magnitude + 0.8f)) * Mathf.Rad2Deg, -20f, 30f);
            transform.SetPositionAndRotation(at,
                Quaternion.LookRotation(flat.normalized) * Quaternion.Euler(tilt, 0, 0));
            Show(true);
            Inventory.Instance.Remove(Item);
            AudioManager.PlayAt("switch", at, 0.7f);
            HUD.Instance.Think("Sie läuft. Am PC unter „Kameras“ sehe ich, was sie sieht.", 3.5f);
            Report();
        }

        void Report()
        {
            var story = StoryDirector.Instance;
            story.SetFlag("kameraSteht", Placed);
            story.SetFlag("kameraDaheim", AtHome);
        }

        void Show(bool placed)
        {
            Placed = placed;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = placed;
            foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = placed;
        }

        public void Capture(WorldSave save)
        {
            save.cameraPlaced = Placed;
            save.cameraPosition = transform.position;
            save.cameraRotation = transform.rotation;
        }

        public void Restore(WorldSave save)
        {
            if (save.cameraPlaced) transform.SetPositionAndRotation(save.cameraPosition, save.cameraRotation);
            Show(save.cameraPlaced);
        }
    }
}
