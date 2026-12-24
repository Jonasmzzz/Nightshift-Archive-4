using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>Platzhalter-"Video": zeichnet die Szene laufend neu.</summary>
    public class VideoClipView : MonoBehaviour
    {
        public string imageKey;
        public RawImage target;
        public TextMeshProUGUI timecode;
        public float length = 14f;
        public float fps = 7f;
        public bool playing = true;

        readonly System.Collections.Generic.List<Texture2D> stills = new System.Collections.Generic.List<Texture2D>();
        Texture2D frame;
        float time, nextFrame;

        void Start()
        {
            // Fertige Einzelbilder, falls vorhanden; sonst wird zur Laufzeit gemalt.
            for (Texture2D still; (still = ProceduralImages.Find(imageKey + "_" + stills.Count)) != null;)
                stills.Add(still);
            if (stills.Count > 0)
            {
                target.texture = stills[0];
                return;
            }
            frame = ProceduralImages.NewTexture();
            target.texture = frame;
            ProceduralImages.Draw(imageKey, frame, 0);
        }

        void Update()
        {
            if (!playing) return;
            time = (time + Time.deltaTime) % length;
            timecode.text = $"00:{(int)time:00} / 00:{(int)length:00}";
            if (stills.Count > 0)
            {
                target.texture = stills[(int)(time * fps) % stills.Count];
                // Leicht wackelige Handkamera; fest montierte Kameras (wenige Bilder) stehen still.
                if (fps >= 5f)
                    target.uvRect = new Rect(0.015f + Mathf.Sin(time * 2.3f) * 0.006f, 0.015f + Mathf.Sin(time * 3.1f) * 0.005f, 0.97f, 0.97f);
                return;
            }
            if (Time.time < nextFrame) return;
            nextFrame = Time.time + 0.12f;
            ProceduralImages.Draw(imageKey, frame, time);
        }

        void OnDestroy()
        {
            if (frame != null) Destroy(frame);
        }
    }
}
