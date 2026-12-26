using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nachtschicht
{
    /// <summary>
    /// Er kommt alle paar Minuten: Straße, Hausflur, Treppe, deine Tür, Wohnung.
    /// Wer ihn auf den Hauskameras sieht, kann ihn mit Licht vertreiben. Steht er schon vor der Tür,
    /// hilft nur noch der Riegel (ein einziges Mal) oder der Schrank. Jedes Ende sagt, was schiefging.
    /// </summary>
    public class Stalker : MonoBehaviour
    {
        public const int DoorStage = 4;
        const string Worn = "riegelAngebrochen";

        public static Stalker Instance { get; private set; }

        public Transform figure;
        public Transform[] spots;       // Straße, Hausflur, Treppe, vor der Tür
        public Camera[] feeds;          // gleiche Reihenfolge
        public Light[] nightLights;     // schwaches Licht, nur solange man die Kamera ansieht
        public Light[] floods;          // kurz hell nach "Licht an"
        public FirstPersonController player;
        public FrontDoor door;

        public Vector2 firstVisit = new Vector2(45, 70);
        public Vector2 pause = new Vector2(80, 160);
        public float climbSeconds = 28f;
        public float doorSeconds = 22f;

        /// <summary>0 = nicht da, sonst 1 bis DoorStage.</summary>
        public int Stage { get; private set; }

        public bool IsAtDoor => Stage == DoorStage;

        /// <summary>Er ist gegangen oder weitergezogen: die betroffene Kamera (0 bis 3) bekommt Bildstörung.</summary>
        public event Action<int> Moved;

        float timer = -1;
        bool visited, caught;
        readonly float[] floodLeft = new float[4];

        static StoryDirector Story => StoryDirector.Instance;

        void Awake()
        {
            Instance = this;
            figure.gameObject.SetActive(false);
            foreach (var camera in feeds) camera.enabled = false;
            foreach (var light in nightLights) light.enabled = false;
            foreach (var light in floods) light.enabled = false;
        }

        void Start() => GameEvents.Raised += OnSignal;

        void OnDestroy() => GameEvents.Raised -= OnSignal;

        /// <summary>Ab dem Moment, in dem das Foto der eigenen Tür aufgetaucht ist; im Finale läuft die eigene Uhr.</summary>
        static bool Active =>
            Story != null && Story.Running && Story.HasFlag("act2Door") && !Story.HasFlag("act4")
            && !Story.HasFlag("fahrtStart") && !Story.HasFlag("powerOut") && !Story.HasFlag("visitor") && !Story.HasFlag("manOnStairs")
            // Wer jemand anderen ausgesucht hat, dessen Besuch ist abgesagt - bis man die Person warnt.
            && !(Story.HasFlag("platz5") && !Story.HasFlag("fuenfGewarnt"));

        static bool Frozen => GameState.Blocked || GameState.Ended || GameState.Locked || GameState.Scare || GameState.Driving;

        bool PlayerOutside => Story.HasFlag("imTreppenhaus");

        void Update()
        {
            for (int i = 0; i < floods.Length; i++)
            {
                if (floodLeft[i] <= 0) continue;
                floodLeft[i] -= Time.deltaTime;
                if (floodLeft[i] <= 0) floods[i].enabled = false;
            }

            if (caught || Frozen) return;
            if (!Active)
            {
                if (Stage != 0) Place(0);
                timer = -1;
                return;
            }

            if (Stage > 0 && !GameState.Hidden
                && Vector3.Distance(player.transform.position, figure.position) < 1.15f)
            {
                Catch("Du bist ihm direkt in die Arme gelaufen.");
                return;
            }

            if (timer < 0) timer = Between(visited ? pause : firstVisit);
            // Er fängt keinen Besuch an, während man draußen ist.
            if (Stage == 0 && PlayerOutside) return;
            timer -= Time.deltaTime;
            if (timer > 0) return;

            if (Stage < DoorStage)
            {
                visited = true;
                Place(Stage + 1);
                timer = Stage == DoorStage ? doorSeconds : climbSeconds;
                Cue();
            }
            else Arrive();
        }

        static float Between(Vector2 range) => UnityEngine.Random.Range(range.x, range.y);

        /// <summary>Leise Zeichen, dass jemand im Haus ist. Wer zuhört, sieht rechtzeitig nach.</summary>
        void Cue()
        {
            var audio = AudioManager.Instance;
            if (Stage == 2) audio.PlayAtAnchor("door_open", "stairs", 0.45f);
            else if (Stage == 3) audio.PlayAtAnchor("steps_hall", "stairs", 0.5f);
            else if (Stage == DoorStage) audio.PlayAtAnchor("keys", "door", 0.55f);
        }

        void Place(int stage)
        {
            int before = Stage;
            Stage = stage;
            figure.gameObject.SetActive(stage > 0);
            if (stage > 0) figure.SetPositionAndRotation(spots[stage - 1].position, spots[stage - 1].rotation);
            if (before > 0) Moved?.Invoke(before - 1);
            if (stage > 0) Moved?.Invoke(stage - 1);
        }

        void Leave()
        {
            Place(0);
            timer = Between(pause);
        }

        /// <summary>Die Zeit vor der Tür ist um.</summary>
        void Arrive()
        {
            if (door.IsOpen)
            {
                Catch("Die Wohnungstür stand offen.");
                return;
            }

            if (door.locked && !Story.HasFlag(Worn))
            {
                Story.SetFlag(Worn);
                AudioManager.Instance.PlayAtAnchor("hit", "door", 0.8f);
                AudioManager.Instance.PlayAtAnchor("knock", "door", 1f);
                HUD.Instance.Think("Der Riegel hat gehalten. Aber das Holz ist gesplittert. Noch einmal hält er nicht.", 6f);
                Leave();
                return;
            }

            if (GameState.Hidden)
            {
                AudioManager.Instance.PlayAtAnchor("door_open", "door", 0.8f);
                AudioManager.Instance.PlayAtAnchor("steps_hall", "hallway", 0.8f);
                HUD.Instance.Think("Er war in der Wohnung. Du hast nicht geatmet. Er ist wieder gegangen.", 6f);
                Leave();
                return;
            }

            Catch(door.locked
                ? "Der Riegel war schon angebrochen. Vertreib ihn auf den Kameras, bevor er deine Tür erreicht, oder versteck dich im Schrank."
                : "Der Riegel war offen. Und du hast nicht auf die Kameras gesehen.");
        }

        /// <summary>"Licht an" auf einer Kamera. Hilft nur, wenn er dort gerade steht und noch nicht an der Tür ist.</summary>
        public void Light(int feed)
        {
            floods[feed].enabled = true;
            floodLeft[feed] = 4f;
            if (feed > 0) StairLight.Instance.Press();
            else AudioManager.Play("switch", 0.6f);

            if (Stage != feed + 1) return;
            if (Stage == DoorStage)
            {
                HUD.Instance.Think("Das Licht stört ihn nicht mehr. Der Riegel!", 3f);
                return;
            }
            Leave();
            HUD.Instance.Think("Er hat hochgesehen. Dann ist er gegangen.", 3f);
        }

        /// <summary>Jemand hat sich verraten: Sein nächster Schritt kommt sofort.</summary>
        public bool Hurry()
        {
            if (!Active || caught || Stage >= DoorStage) return false;
            visited = true;
            timer = timer < 0 ? 4f : Mathf.Min(timer, 4f);
            return true;
        }

        /// <summary>Nur die angesehene Kamera rechnet (-1 = keine).</summary>
        public void Watch(int feed)
        {
            for (int i = 0; i < feeds.Length; i++)
            {
                feeds[i].enabled = i == feed;
                nightLights[i].enabled = i == feed;
            }
        }

        void OnSignal(string type, string id)
        {
            if (type != "doorOpened" || !IsAtDoor || caught) return;
            if (player.transform.position.z > -4.08f) Catch("Du hast ihm die Tür aufgemacht.");
        }

        void Catch(string reason)
        {
            if (caught) return;
            caught = true;
            StartCoroutine(Caught(reason));
        }

        IEnumerator Caught(string reason)
        {
            GameState.Locked = true; // ab hier wird auch nicht mehr gespeichert
            PhoneController.Instance.Close();
            yield return JumpscareDirector.Instance.Attack();
            GameState.Locked = true;

            var canvas = UIFactory.OverlayCanvas("Tod", 90, transform);
            var black = UIFactory.Panel("Black", canvas.transform, Color.black, false);
            black.rectTransform.Stretch();
            var title = UIFactory.Text(black.transform, "Er war drin.", 54, new Color(0.75f, 0.16f, 0.14f),
                TextAlignmentOptions.Center);
            title.rectTransform.Place(0.5f, 0.5f, 0, 70, 900, 80);
            var why = UIFactory.Text(black.transform, reason, 26, new Color(0.82f, 0.82f, 0.8f), TextAlignmentOptions.Center);
            why.rectTransform.Place(0.5f, 0.5f, 0, -20, 900, 100);
            var next = UIFactory.Text(black.transform, "[Klick]  Zum letzten Speicherpunkt", 20,
                new Color(0.55f, 0.58f, 0.64f), TextAlignmentOptions.Center);
            next.rectTransform.Place(0.5f, 0.5f, 0, -130, 700, 40);
            next.enabled = false;

            yield return new WaitForSecondsRealtime(1.8f);
            next.enabled = true;
            while (!Pressed()) yield return null;

#if UNITY_EDITOR
            // Testläufe haben keinen eigenen Spielstand: dann nur zurück ins Menü.
            GameSession.ContinueOnLoad = !SaveSystem.TestRun;
#else
            GameSession.ContinueOnLoad = true;
#endif
            GameSession.Restart();
        }

        static bool Pressed() =>
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            || (Keyboard.current != null && (KeyBinds.Down(KeyBinds.Bind.Interact) || Keyboard.current.enterKey.wasPressedThisFrame));
    }
}
