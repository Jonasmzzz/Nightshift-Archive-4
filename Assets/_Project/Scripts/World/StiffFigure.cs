using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Spielt eine Bewegung absichtlich ruckelig ab, wie auf einer alten Kassette, und legt den Kopf schief.
    /// Sitzt auf dem Modell selbst (dort, wo "Bip01" direkt darunter liegt).
    /// </summary>
    public class StiffFigure : MonoBehaviour
    {
        public AnimationClip clip;
        public Transform head;
        public float fps = 7f;
        public float speed = 0.55f;
        public float headRoll = 12f;

        int frame = -1;

        void Update()
        {
            if (clip == null) return;
            int next = Mathf.FloorToInt(Time.time * speed * fps);
            if (next == frame) return;
            frame = next;

            clip.SampleAnimation(gameObject, (frame / fps) % clip.length);
            // Das Abtasten überschreibt den Kopf jedes Mal, deshalb summiert sich die Neigung nicht auf.
            if (head != null) head.rotation = Quaternion.AngleAxis(headRoll, transform.forward) * head.rotation;
        }
    }
}
