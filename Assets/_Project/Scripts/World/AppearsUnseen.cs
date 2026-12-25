using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Taucht erst auf, wenn ein Story-Flag gesetzt ist, und verschwindet mit einem zweiten wieder.
    /// Beides nie vor den Augen des Spielers: nur während die Kamera woanders hinschaut.
    /// Gilt für alles, was an diesem Objekt und darunter gezeichnet wird.
    /// </summary>
    public class AppearsUnseen : MonoBehaviour
    {
        public string flag = "knocked";
        public string hideFlag;

        Renderer[] shapes;
        bool visible;
        bool storyRunning;
        readonly Plane[] planes = new Plane[6];

        void Awake()
        {
            shapes = GetComponentsInChildren<Renderer>();
            Show(false);
        }

        void LateUpdate()
        {
            var story = StoryDirector.Instance;
            if (story == null || !story.Running || shapes.Length == 0) return;

            bool justStarted = !storyRunning;
            storyRunning = true;
            bool wanted = story.HasFlag(flag) && !(!string.IsNullOrEmpty(hideFlag) && story.HasFlag(hideFlag));
            if (wanted == visible) return;

            // Beim Start (Spielstand geladen) gilt der Zustand sofort.
            if (!justStarted)
            {
                GeometryUtility.CalculateFrustumPlanes(Camera.main, planes);
                var bounds = shapes[0].bounds;
                foreach (var shape in shapes) bounds.Encapsulate(shape.bounds);
                if (GeometryUtility.TestPlanesAABB(planes, bounds)) return;
            }
            Show(wanted);
        }

        void Show(bool on)
        {
            visible = on;
            foreach (var shape in shapes) shape.enabled = on;
        }
    }
}
