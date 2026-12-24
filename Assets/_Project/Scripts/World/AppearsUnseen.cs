using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Taucht erst auf, wenn ein Story-Flag gesetzt ist, und nie vor den Augen des Spielers:
    /// Die Figur erscheint, während die Kamera woanders hinschaut.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class AppearsUnseen : MonoBehaviour
    {
        public string flag = "knocked";

        Renderer shape;
        bool storyRunning;
        readonly Plane[] planes = new Plane[6];

        void Awake()
        {
            shape = GetComponent<Renderer>();
            shape.enabled = false;
        }

        void LateUpdate()
        {
            var story = StoryDirector.Instance;
            if (story == null || !story.Running) return;

            bool justStarted = !storyRunning;
            storyRunning = true;
            if (!story.HasFlag(flag)) return;

            // Ist das Flag schon beim Start gesetzt (Spielstand geladen), stand die Figur bereits da.
            if (!justStarted)
            {
                GeometryUtility.CalculateFrustumPlanes(Camera.main, planes);
                if (GeometryUtility.TestPlanesAABB(planes, shape.bounds)) return;
            }
            shape.enabled = true;
            enabled = false;
        }
    }
}
