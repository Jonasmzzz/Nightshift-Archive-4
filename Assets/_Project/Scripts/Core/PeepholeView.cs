using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Nachtschicht
{
    /// <summary>
    /// Der Blick durch den Türspion: erst beugt man sich zur Linse vor, dann erscheint das runde Bild.
    /// Darin atmet man (es schwankt leicht), es rauscht und im Treppenhaus summt es.
    /// </summary>
    public class PeepholeView : MonoBehaviour
    {
        const float LeanSeconds = 0.65f, FocusSeconds = 0.3f, BackSeconds = 0.4f;
        const float Diameter = 1080f, LeanFov = 34f, Stand = 0.11f;

        CanvasGroup group, caption, glass;
        RawImage picture, grain;
        Texture2D noise, rim;

        Camera view;
        Vector3 fromPosition;
        Quaternion fromRotation;
        float fromFov, grainTimer, burst;
        Coroutine routine;
        bool open;

        public static PeepholeView Create(Transform canvas)
        {
            var back = UIFactory.Panel("Peephole", canvas, Color.black, false);
            back.rectTransform.Stretch();
            var self = back.gameObject.AddComponent<PeepholeView>();
            self.Build();
            return self;
        }

        void Build()
        {
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;

            var hole = UIFactory.Panel("Loch", transform, Color.white, false);
            hole.sprite = UISprites.Circle;
            hole.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var iris = hole.rectTransform.Place(0.5f, 0.5f, 0, 0, Diameter, Diameter);
            glass = hole.gameObject.AddComponent<CanvasGroup>();

            // Etwas größer als das Loch, damit beim Schwanken kein Rand auftaucht.
            picture = UIFactory.Rect("Bild", iris).Place(0.5f, 0.5f, 0, 0, Diameter * 1.04f, Diameter * 1.04f)
                .gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;

            noise = Grain(256);
            grain = UIFactory.Rect("Rauschen", iris).Place(0.5f, 0.5f, 0, 0, Diameter, Diameter)
                .gameObject.AddComponent<RawImage>();
            grain.texture = noise;
            grain.raycastTarget = false;

            // Der Linsenrand: weich ins Schwarze, das verdeckt auch die harte Kante der Maske.
            rim = Rim(512);
            var edge = UIFactory.Rect("Linsenrand", iris).Place(0.5f, 0.5f, 0, 0, Diameter + 4, Diameter + 4)
                .gameObject.AddComponent<RawImage>();
            edge.texture = rim;
            edge.raycastTarget = false;

            var text = UIFactory.Text(transform, $"[{KeyBinds.Name(KeyBinds.Bind.Interact)}] / [ESC]  zurück", 22, new Color(1, 1, 1, 0.5f), TMPro.TextAlignmentOptions.Center);
            text.rectTransform.Place(0.5f, 0, 0, 30, 600, 30);
            caption = text.gameObject.AddComponent<CanvasGroup>();
        }

        static Texture2D Grain(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            var pixels = new Color32[size * size];
            var random = new System.Random(7);
            // Vor allem dunkle Körner, damit das Bild nicht grau wird; selten ein heller Funke.
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = random.Next(14) == 0
                    ? new Color32(150, 160, 175, (byte)random.Next(20, 90))
                    : new Color32(0, 0, 0, (byte)random.Next(256));
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        static Texture2D Rim(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = new Vector2(x + 0.5f - size * 0.5f, y + 0.5f - size * 0.5f).magnitude / (size * 0.5f);
                pixels[y * size + x] = new Color32(0, 0, 0, (byte)(255 * Mathf.SmoothStep(0, 1, (r - 0.72f) / 0.255f)));
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        void OnDestroy()
        {
            if (rim != null) Destroy(rim);
            if (noise != null) Destroy(noise);
        }

        /// <summary>Was man hinter der Linse sieht.</summary>
        public void Show(Texture texture)
        {
            if (picture.texture != null && picture.texture != texture) burst = 0.45f; // das Bild reißt kurz
            picture.texture = texture;
        }

        /// <summary>"looked" läuft erst, wenn man wirklich hindurchsieht.</summary>
        public void Open(Transform lens, Camera camera, System.Action looked)
        {
            if (open || routine != null) return;
            open = true;
            view = camera;
            GameState.Overlay = true;
            routine = StartCoroutine(LeanIn(lens, looked));
        }

        IEnumerator LeanIn(Transform lens, System.Action looked)
        {
            var cam = view.transform;
            fromPosition = cam.localPosition;
            fromRotation = cam.localRotation;
            fromFov = view.fieldOfView;
            Vector3 start = cam.position, end = lens.position + Vector3.forward * Stand;
            Quaternion turn = cam.rotation, straight = Quaternion.Euler(0, 180, 0);

            AudioManager.Play("creak", 0.3f);
            for (float t = 0; t < LeanSeconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / LeanSeconds);
                cam.SetPositionAndRotation(Vector3.Lerp(start, end, k), Quaternion.Slerp(turn, straight, k));
                view.fieldOfView = Mathf.Lerp(fromFov, LeanFov, k);
                // Kurz vor der Linse wird es dunkel: das Auge liegt am Glas.
                group.alpha = Mathf.InverseLerp(0.7f, 1f, t / LeanSeconds);
                glass.alpha = 0;
                caption.alpha = 0;
                yield return null;
            }
            group.alpha = 1;
            if (AudioManager.Instance != null) AudioManager.Instance.SetLoop("peep", 0.6f, 0.3f);
            // Das Bild steht sofort in voller Größe da und wird nur hell. Ein aufwachsender Kreis sah aus
            // wie ein zweiter, winziger Spion mitten auf der Tür.
            for (float t = 0; t < FocusSeconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / FocusSeconds);
                glass.alpha = caption.alpha = k;
                yield return null;
            }
            glass.alpha = caption.alpha = 1;
            routine = null;
            looked?.Invoke();
        }

        public void Close(bool instant)
        {
            if (!open) return;
            open = false;
            if (routine != null) StopCoroutine(routine);
            routine = null;
            if (AudioManager.Instance != null) AudioManager.Instance.SetLoop("peep", 0, instant ? 0.05f : 0.3f);
            if (instant) Restore();
            else routine = StartCoroutine(LeanBack());
        }

        IEnumerator LeanBack()
        {
            var cam = view.transform;
            Vector3 start = cam.localPosition;
            Quaternion turn = cam.localRotation;
            float fov = view.fieldOfView, shade = group.alpha;
            for (float t = 0; t < BackSeconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / BackSeconds);
                cam.localPosition = Vector3.Lerp(start, fromPosition, k);
                cam.localRotation = Quaternion.Slerp(turn, fromRotation, k);
                view.fieldOfView = Mathf.Lerp(fov, fromFov, k);
                group.alpha = shade * (1 - Mathf.Clamp01(t / (BackSeconds * 0.4f)));
                yield return null;
            }
            routine = null;
            Restore();
        }

        void Restore()
        {
            group.alpha = 0;
            view.transform.localPosition = fromPosition;
            view.transform.localRotation = fromRotation;
            view.fieldOfView = fromFov;
            picture.texture = null;
            GameState.Overlay = false;
        }

        void Update()
        {
            if (group.alpha <= 0) return;
            // Atmen: das Auge hält nie ganz still.
            float breath = Time.time * 1.7f;
            var shift = new Vector2(Mathf.Sin(breath * 0.53f) * 5f, Mathf.Sin(breath) * 8f);
            if (burst > 0)
            {
                burst -= Time.deltaTime;
                shift += Random.insideUnitCircle * 14f;
            }
            picture.rectTransform.anchoredPosition = shift;

            grainTimer -= Time.deltaTime;
            if (grainTimer > 0) return;
            grainTimer = 0.04f;
            grain.uvRect = new Rect(Random.value, Random.value, 2.2f, 2.2f);
            grain.color = new Color(1, 1, 1, burst > 0 ? 0.9f : 0.28f + Random.value * 0.14f);
        }
    }
}
