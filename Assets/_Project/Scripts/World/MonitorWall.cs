using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Die Bildschirme im Hausmeisterraum: zweimal dein Zimmer, Hausflur und deine Etage. Gerechnet wird nur,
    /// solange die Tür offen ist und man nah dran ist. Ab und zu steht in deinem Zimmer jemand hinter dem leeren Stuhl.
    /// </summary>
    public class MonitorWall : MonoBehaviour
    {
        public Renderer[] screens;
        public Transform player;
        public Bounds room;

        RenderTexture[] images;
        Camera[] cameras;
        float inside;
        bool on;

        void LateUpdate()
        {
            var story = StoryDirector.Instance;
            var eyes = player.position + Vector3.up * 0.5f;
            // Schon durch die offene Tür sollen Bilder zu sehen sein, nicht leere Scheiben.
            bool near = story != null && story.Running && !GameState.Blocked && story.HasFlag("hausmeisterOffen")
                        && room.SqrDistance(eyes) < 16f;
            if (!near)
            {
                if (on) Switch(false, false);
                return;
            }
            // Jedes Bild neu setzen: Das Kameraprogramm am PC schaltet die Hauskameras sonst wieder ab.
            bool here = room.Contains(eyes);
            Switch(true, here);
            if (!here) return;
            inside += Time.deltaTime;
            float beat = inside % 26f;
            StreamRoom.Instance.lurker.SetActive(beat > 11f && beat < 16f);
        }

        void Switch(bool value, bool lights)
        {
            if (images == null)
            {
                var stream = StreamRoom.Instance;
                var stalker = Stalker.Instance;
                cameras = new[] { stream.shelf, stream.corner, stalker.feeds[3], stalker.feeds[1] };
                images = new RenderTexture[screens.Length];
                for (int i = 0; i < screens.Length; i++)
                {
                    images[i] = new RenderTexture(320, 180, 24) { filterMode = FilterMode.Point };
                    screens[i].material.SetTexture("_BaseMap", images[i]);
                }
            }
            on = value;
            for (int i = 0; i < cameras.Length; i++)
            {
                cameras[i].targetTexture = value ? images[i] : null;
                cameras[i].enabled = value;
            }
            // Die Nachtsicht-Lampen im Haus nur, wenn man im Raum steht und sie nicht selbst sieht.
            Stalker.Instance.nightLights[3].enabled = lights;
            Stalker.Instance.nightLights[1].enabled = lights;
            if (!value) StreamRoom.Instance.lurker.SetActive(false);
        }

        void OnDestroy()
        {
            if (images == null) return;
            foreach (var image in images) image.Release();
        }
    }
}
