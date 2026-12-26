using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Nachtschicht
{
    /// <summary>
    /// Der Tisch hinter dem Hauptmenü. Die Menüpunkte sind beschriftete Kassetten; wer eine wählt, legt sie in
    /// den Rekorder. Wer zögert, merkt, dass er nicht allein ist: erst steht jemand in der Tür, dann summt das
    /// Telefon, dann geht die Lampe aus.
    /// </summary>
    public class MenuStage : MonoBehaviour
    {
        [Serializable]
        public class Tape
        {
            public Transform body;
            public Renderer label;
            public TextMeshPro text;
            public Collider hit;
        }

        public Transform view;                 // Kamerastandpunkt
        public Tape[] tapes;                   // Fortsetzen, Neue Schicht, Einstellungen, Beenden
        public Vector3[] places;               // Ablageplätze von oben nach unten (lokal)
        public Material paper, paperLit;
        public Transform slot;                 // hier verschwindet die Kassette im Rekorder
        public GameObject lastStand;           // die Leiste des vierten Platzes

        public Light lamp, doorLight, phoneLight, faceLight;
        public Transform figure, doorSpot, nearSpot;
        public Renderer photo, phoneScreen, led;
        public Material photoEmpty, photoVisitor, screenOff, screenOn;
        public TextMeshPro phoneText;
        public Transform clockFace, hourHand, minuteHand, secondHand;

        // Der Fernseher zeigt den Tisch von hinten. Auf dem Bild sitzt jemand davor: du.
        public Camera feed;
        public Renderer tvScreen;
        public Texture tvNoise;
        public GameObject tvBehind;            // nur im Fernseher: jemand hinter deinem Stuhl
        public TextMeshPro tvText;

        public event Action<int> Chosen;

        /// <summary>Aus, solange ein Fenster davor liegt oder die Schicht anläuft.</summary>
        public bool Interactive { get; set; }

        static readonly string[] Messages = { "du bist noch da.", "warum fängst du nicht an?", "ich sehe dich zögern." };

        int selected = -1, message;
        float lampPower, doorPower, facePower, idle, flickerAt, phoneUntil;
        bool inserting, scared, busy;
        Vector2 lastMouse;
        RenderTexture picture;
        Material tvMaterial;
        float nextFrame, staticUntil;
        Vector3[] rest;
        Quaternion[] turned;
        Quaternion hourStart, minuteStart, secondStart;
        float hourOffset, minuteOffset, secondOffset;

        void Awake()
        {
            lampPower = lamp.intensity;
            doorPower = doorLight.intensity;
            rest = new Vector3[tapes.Length];
            turned = new Quaternion[tapes.Length];
            for (int i = 0; i < tapes.Length; i++)
            {
                rest[i] = tapes[i].body.localPosition;
                turned[i] = tapes[i].body.localRotation;
            }
            hourStart = hourHand.rotation;
            minuteStart = minuteHand.rotation;
            secondStart = secondHand.rotation;
            hourOffset = HandAngle(hourHand);
            minuteOffset = HandAngle(minuteHand);
            secondOffset = HandAngle(secondHand);
            figure.gameObject.SetActive(false);
            doorLight.intensity = 0;
            picture = new RenderTexture(400, 304, 16) { name = "Menuefernseher" };
            feed.targetTexture = picture;
            feed.enabled = false;
            tvMaterial = tvScreen.material;
            tvBehind.SetActive(false);
            facePower = faceLight.intensity;
            faceLight.intensity = 0;
            Screen(null);
        }

        void OnEnable() => flickerAt = Time.unscaledTime + 7f;

        void OnDisable() => feed.enabled = false;

        void OnDestroy()
        {
            if (picture != null) picture.Release();
            if (tvMaterial != null) Destroy(tvMaterial);
        }

        /// <summary>Zwölf Bilder in der Sekunde, wie eine billige Überwachung; bei Störungen nur Rauschen.</summary>
        void Television()
        {
            float t = Time.unscaledTime;
            feed.enabled = t >= nextFrame;
            if (feed.enabled) nextFrame = t + 1f / 12f;

            bool noise = t < staticUntil;
            tvMaterial.SetTexture("_BaseMap", noise ? tvNoise : picture);
            tvMaterial.SetTextureOffset("_BaseMap", noise
                ? new Vector2(UnityEngine.Random.value, UnityEngine.Random.value)
                : Vector2.zero);
            tvText.text = noise ? "" : (t % 1.6f < 0.8f ? "<color=#ff5040>●</color> " : "   ") + "04   " + DateTime.Now.ToString("HH:mm:ss");
        }

        /// <summary>Ohne Spielstand fehlt "Fortsetzen", die anderen rücken auf.</summary>
        public void Arrange(string continueNote)
        {
            bool save = continueNote != null;
            tapes[0].body.gameObject.SetActive(save);
            lastStand.SetActive(save);
            if (save) tapes[0].text.text = "FORTSETZEN\n<size=52%>" + continueNote + "</size>";
            int place = 0;
            for (int i = save ? 0 : 1; i < tapes.Length; i++)
            {
                rest[i] = places[place++];
                tapes[i].body.localPosition = rest[i];
            }
            Select(save ? 0 : 1, false);
        }

        void Select(int index, bool click = true)
        {
            if (index == selected) return;
            selected = index;
            for (int i = 0; i < tapes.Length; i++)
                tapes[i].label.sharedMaterial = i == index ? paperLit : paper;
            if (click && index >= 0) AudioManager.Play("key", 0.6f);
        }

        void Update()
        {
            var mouse = Mouse.current;
            var keys = Keyboard.current;
            var position = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            bool moved = (position - lastMouse).sqrMagnitude > 36f;
            if (moved) lastMouse = position;
            idle = moved || keys != null && keys.anyKey.wasPressedThisFrame ? 0 : idle + Time.unscaledDeltaTime;

            if (Interactive && !inserting) Point(mouse, keys, position, moved);
            Tapes();
            Clock();
            led.enabled = Time.unscaledTime % 1.6f < 0.8f;
            Television();
            if (phoneUntil > 0 && Time.unscaledTime > phoneUntil) Screen(null);
            if (!inserting) Haunt();
        }

        // ---- Bedienung ----

        void Point(Mouse mouse, Keyboard keys, Vector2 position, bool moved)
        {
            int over = -1;
            var camera = Camera.main;
            bool blocked = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (camera != null && !blocked && Physics.Raycast(camera.ScreenPointToRay(position), out var hit, 5f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                for (int i = 0; i < tapes.Length; i++)
                    if (hit.collider == tapes[i].hit) over = i;
            if (moved && over >= 0) Select(over);

            if (keys != null)
            {
                if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) Step(1);
                if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) Step(-1);
                if (selected >= 0 && (keys.enterKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame))
                {
                    Chosen?.Invoke(selected);
                    return;
                }
            }
            if (mouse != null && over >= 0 && mouse.leftButton.wasPressedThisFrame)
            {
                Select(over);
                Chosen?.Invoke(over);
            }
        }

        void Step(int direction)
        {
            int next = selected;
            for (int i = 0; i < tapes.Length; i++)
            {
                next = (next + direction + tapes.Length) % tapes.Length;
                if (tapes[next].body.gameObject.activeSelf) break;
            }
            Select(next);
        }

        /// <summary>Die gewählte Kassette hebt sich ein Stück aus der Reihe.</summary>
        void Tapes()
        {
            if (inserting) return;
            for (int i = 0; i < tapes.Length; i++)
            {
                bool on = i == selected;
                var goal = rest[i] + (on ? new Vector3(-0.045f, 0.028f, 0) : Vector3.zero);
                tapes[i].body.localPosition = Vector3.Lerp(tapes[i].body.localPosition, goal, Time.unscaledDeltaTime * 12f);
            }
        }

        /// <summary>Kassette einlegen, Klappe zu, Band läuft. "done" kommt, wenn es losgeht.</summary>
        public void Insert(int index, Action done)
        {
            if (inserting) return;
            StartCoroutine(InsertRoutine(index, done));
        }

        IEnumerator InsertRoutine(int index, Action done)
        {
            inserting = true;
            var tape = tapes[index].body;
            Vector3 from = tape.position;
            Quaternion turn = tape.rotation;
            Vector3 size = tape.localScale;
            tapes[index].label.sharedMaterial = paper;
            var over = slot.position + Vector3.up * 0.13f;

            AudioManager.Play("switch", 0.7f);
            for (float t = 0; t < 0.55f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / 0.55f);
                tape.position = Vector3.Lerp(from, over, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.06f;
                tape.rotation = Quaternion.Slerp(turn, slot.rotation, k);
                tape.localScale = Vector3.Lerp(size, size * 0.66f, k);
                yield return null;
            }
            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                tape.position = Vector3.Lerp(over, slot.position, Mathf.Pow(t / 0.3f, 2));
                yield return null;
            }
            tape.position = slot.position;
            AudioManager.Play("door_lock", 1f);
            yield return new WaitForSecondsRealtime(0.25f);
            AudioManager.Play("tape", 1f);
            staticUntil = Time.unscaledTime + 0.6f;
            for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime)
            {
                lamp.intensity = UnityEngine.Random.value < 0.4f ? lampPower * 0.1f : lampPower;
                yield return null;
            }
            lamp.intensity = lampPower;
            done?.Invoke();

            // Falls man im Menü bleibt (kein Spielstand): Kassette zurück auf den Tisch.
            yield return new WaitForSecondsRealtime(2.5f);
            tape.localRotation = turned[index];
            tape.localPosition = rest[index];
            tape.localScale = size;
            tapes[index].label.sharedMaterial = index == selected ? paperLit : paper;
            inserting = false;
        }

        // ---- Die Uhr zeigt die echte Zeit ----

        float HandAngle(Transform hand)
        {
            var bounds = hand.GetComponent<Renderer>().bounds;
            var direction = Vector3.ProjectOnPlane(bounds.center - hand.position, clockFace.forward);
            return Vector3.SignedAngle(clockFace.up, direction, clockFace.forward);
        }

        void Clock()
        {
            var now = DateTime.Now;
            hourHand.rotation = Quaternion.AngleAxis((now.Hour % 12 + now.Minute / 60f) * 30f - hourOffset, clockFace.forward) * hourStart;
            minuteHand.rotation = Quaternion.AngleAxis(now.Minute * 6f - minuteOffset, clockFace.forward) * minuteStart;
            secondHand.rotation = Quaternion.AngleAxis(now.Second * 6f - secondOffset, clockFace.forward) * secondStart;
        }

        // ---- Wer zögert ----

        void Screen(string text)
        {
            bool on = text != null;
            phoneScreen.sharedMaterial = on ? screenOn : screenOff;
            phoneText.text = on ? "<size=65%>Unbekannt</size>\n\n" + text : "";
            phoneLight.enabled = on;
            phoneUntil = on ? Time.unscaledTime + 6f : 0;
        }

        void Haunt()
        {
            if (busy) return;
            if (!scared && idle > 45f && Interactive)
            {
                StartCoroutine(Visit());
                return;
            }
            if (idle > 27f && idle - Time.unscaledDeltaTime <= 27f && Interactive)
            {
                AudioManager.Play("vibrate", 0.7f);
                Screen(Messages[message++ % Messages.Length]);
            }

            // Er ist schwach zu sehen, je länger man wartet.
            float goal = figure.gameObject.activeSelf ? doorPower : 0;
            doorLight.intensity = Mathf.MoveTowards(doorLight.intensity, goal, Time.unscaledDeltaTime * doorPower * 0.25f);

            if (Time.unscaledTime >= flickerAt) StartCoroutine(Flicker(UnityEngine.Random.Range(0.25f, 0.7f)));
        }

        /// <summary>Alles ändert sich nur, während die Lampe flackert: nie sieht man es geschehen.</summary>
        IEnumerator Flicker(float seconds)
        {
            busy = true;
            staticUntil = Time.unscaledTime + seconds * 0.6f;
            for (float t = 0; t < seconds;)
            {
                lamp.intensity = UnityEngine.Random.value < 0.55f ? lampPower * 0.04f : lampPower;
                float step = UnityEngine.Random.Range(0.04f, 0.1f);
                t += step;
                yield return new WaitForSecondsRealtime(step);
            }
            lamp.intensity = 0;
            tvBehind.SetActive(idle > 8f);
            bool there = idle > 18f;
            if (there && !figure.gameObject.activeSelf) figure.SetPositionAndRotation(doorSpot.position, doorSpot.rotation);
            figure.gameObject.SetActive(there);
            if (!there) doorLight.intensity = 0;
            photo.sharedMaterial = idle > 18f ? photoVisitor : photoEmpty;
            yield return new WaitForSecondsRealtime(0.12f);
            lamp.intensity = lampPower;
            flickerAt = Time.unscaledTime + UnityEngine.Random.Range(6f, 12f);
            busy = false;
        }

        /// <summary>Einmal: Die Lampe geht aus. Als sie wiederkommt, steht er am Tisch.</summary>
        IEnumerator Visit()
        {
            busy = scared = true;
            lamp.intensity = 0;
            tvBehind.SetActive(false);
            staticUntil = Time.unscaledTime + 1.8f;
            doorLight.intensity = 0;
            figure.gameObject.SetActive(false);
            AudioManager.Play("switch", 0.8f);
            yield return new WaitForSecondsRealtime(1.8f);

            figure.SetPositionAndRotation(nearSpot.position, nearSpot.rotation);
            figure.gameObject.SetActive(true);
            faceLight.intensity = facePower;
            lamp.intensity = lampPower;
            doorLight.intensity = doorPower * 2.2f;
            AudioManager.Play("hit", 0.8f);
            yield return new WaitForSecondsRealtime(0.9f);
            for (float t = 0; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                lamp.intensity = UnityEngine.Random.value < 0.5f ? 0 : lampPower;
                yield return null;
            }
            figure.gameObject.SetActive(false);
            faceLight.intensity = 0;
            doorLight.intensity = 0;
            lamp.intensity = lampPower;
            flickerAt = Time.unscaledTime + 9f;
            idle = 0;
            busy = false;
        }
    }
}
