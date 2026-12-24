using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Taucht erst auf, wenn ein Story-Flag gesetzt ist, und verschwindet mit einem zweiten wieder.
    /// Beides nie vor den Augen des Spielers: nur während die Kamera woanders hinschaut.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class AppearsUnseen : MonoBehaviour
    {
        public string flag = "knocked";
        public string hideFlag;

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
            bool wanted = story.HasFlag(flag) && !(!string.IsNullOrEmpty(hideFlag) && story.HasFlag(hideFlag));
            if (wanted == shape.enabled) return;

            // Beim Start (Spielstand geladen) gilt der Zustand sofort.
            if (!justStarted)
            {
                GeometryUtility.CalculateFrustumPlanes(Camera.main, planes);
                if (GeometryUtility.TestPlanesAABB(planes, shape.bounds)) return;
            }
            shape.enabled = wanted;
        }
    }
}
