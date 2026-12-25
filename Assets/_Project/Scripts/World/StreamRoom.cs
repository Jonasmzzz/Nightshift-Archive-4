using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Der Livestream des eigenen Zimmers. "Du" auf dem Stuhl und der Mann dahinter liegen auf einer eigenen
    /// Ebene: Man sieht sie nur im Stream, nie mit eigenen Augen.
    /// </summary>
    public class StreamRoom : MonoBehaviour
    {
        /// <summary>Ebene, die die Spielerkamera nicht zeichnet.</summary>
        public const int Layer = 30;

        public static StreamRoom Instance { get; private set; }

        public Camera shelf, corner;    // auf dem Schrank; die zweite, von der man nichts wusste
        public GameObject you, lurker;

        float lurkLeft, lurkWait = 18f;

        public bool Covered => StoryDirector.Instance != null && StoryDirector.Instance.HasFlag("cameraCovered");

        /// <summary>Steht im Stream gerade jemand hinter dem Stuhl?</summary>
        public bool Lurking => lurkLeft > 0;

        void Awake()
        {
            Instance = this;
            shelf.enabled = corner.enabled = false;
            you.SetActive(false);
            lurker.SetActive(false);
        }

        /// <summary>Stream auf diese Fläche rechnen; null = niemand schaut hin.</summary>
        public void Show(RenderTexture target)
        {
            var active = Covered ? corner : shelf;
            foreach (var camera in new[] { shelf, corner })
            {
                bool on = target != null && camera == active;
                camera.targetTexture = on ? target : null;
                camera.enabled = on;
            }
        }

        void Update()
        {
            if (you.activeSelf != GameState.Seated) you.SetActive(GameState.Seated);

            // Er steht nur im Bild, solange man es ansieht. Wer sich umdreht, sieht niemanden.
            bool watched = (shelf.enabled || corner.enabled) && GameState.Seated && !GameState.Blocked;
            if (!watched)
            {
                lurkLeft = 0;
            }
            else if (lurkLeft > 0)
            {
                lurkLeft -= Time.deltaTime;
            }
            else
            {
                lurkWait -= Time.deltaTime;
                if (lurkWait <= 0)
                {
                    lurkLeft = 5f;
                    lurkWait = Random.Range(40f, 75f);
                }
            }
            if (lurker.activeSelf != Lurking) lurker.SetActive(Lurking);
        }
    }
}
