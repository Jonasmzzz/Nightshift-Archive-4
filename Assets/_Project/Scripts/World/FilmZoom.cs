using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Holt den Blick an die Leinwand, solange dort etwas läuft, das man sehen muss (Ende 3). Aus dem
    /// Vorführraum wäre sie sonst nur ein kleines Rechteck. Der Spieler steht dabei still.
    /// </summary>
    public class FilmZoom : MonoBehaviour
    {
        public FirstPersonController player;
        public Transform eye;
        public float fov = 17f;
        [Tooltip("Paarweise: ab diesem Flag ...")]
        public string[] from;
        [Tooltip("... bis zu diesem.")]
        public string[] until;

        float amount;
        bool active;

        bool Wanted()
        {
            var story = StoryDirector.Instance;
            if (story == null || !story.Running || GameState.Ended) return false;
            for (int i = 0; i < from.Length; i++)
                if (story.HasFlag(from[i]) && !story.HasFlag(until[i])) return true;
            return false;
        }

        void LateUpdate()
        {
            bool wanted = Wanted();
            if (!active)
            {
                if (!wanted) return;
                active = true;
                GameState.Puzzle = true;
            }
            amount = Mathf.MoveTowards(amount, wanted ? 1 : 0, Time.deltaTime / 1.4f);
            var cam = player.playerCamera;
            var rest = player.transform.TransformPoint(player.CameraRestLocalPosition);
            var look = player.transform.rotation * player.CameraLookLocalRotation;
            float k = Mathf.SmoothStep(0, 1, amount);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(rest, eye.position, k), Quaternion.Slerp(look, eye.rotation, k));
            cam.fieldOfView = Mathf.Lerp(GameSettings.FieldOfView.Value, fov, k);
            if (wanted || amount > 0) return;

            cam.transform.localPosition = player.CameraRestLocalPosition;
            cam.transform.localRotation = player.CameraLookLocalRotation;
            active = false;
            GameState.Puzzle = false;
        }
    }
}
