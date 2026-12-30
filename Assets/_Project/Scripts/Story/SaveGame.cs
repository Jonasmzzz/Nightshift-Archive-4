using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Sammelt den Zustand aller Systeme und stellt ihn wieder her. Gespeichert wird automatisch:
    /// an Checkpoints aus story.json (Aktion "checkpoint"), alle 30 Sekunden im Hintergrund
    /// und beim Verlassen (Hauptmenü, Beenden).
    /// </summary>
    public class SaveGame : MonoBehaviour
    {
        public static SaveGame Instance { get; private set; }

        public FirstPersonController player;
        public SeatController seat;

        const float Interval = 30f;

        float timer;
        bool checkpoint;

        void Awake() => Instance = this;

        void Start() => StoryDirector.Instance.RegisterAction("checkpoint", a => checkpoint = true);

        /// <summary>Nur während einer laufenden Schicht gibt es etwas zu speichern.</summary>
        static bool Possible =>
            StoryDirector.Instance != null && StoryDirector.Instance.Running && !GameState.InMenu && !GameState.Ended && !GameState.Locked && !GameState.Driving
            // Mit dem Cleaner im Nacken wird nicht gespeichert; ein Kontrollpunkt wartet, bis er weg ist.
            && !(Cleaner.Instance != null && Cleaner.Instance.Alarmed) && !Guard.Alarmed && !SpotSweep.Alarmed;

        void LateUpdate()
        {
            if (!Possible) return;
            timer += Time.deltaTime;
            if (checkpoint)
            {
                // Erst am Ende des Bildes, damit alle Systeme auf demselben Stand sind.
                checkpoint = false;
                if (Save()) HUD.Instance.ShowSaved();
            }
            // Solange er im Haus ist, sichern nur Kontrollpunkte und die Rekorder.
            else if (timer >= Interval && !(Cleaner.Instance != null && Cleaner.Instance.Haunting)
                     && !(Pursuer.Instance != null && Pursuer.Instance.Active) && !Guard.Any && !SpotSweep.Any) Save();
        }

        void OnApplicationQuit() => Save();

        public bool Save()
        {
            if (!Possible) return false;
            timer = 0;
            var data = new SaveData();
            StoryDirector.Instance.Capture(data.story);
            data.story.objective = HUD.Instance.CurrentObjective;
            WorldActions.Instance.Capture(data.story);
            DesktopOS.Instance.Capture(data.desktop);
            PhoneController.Instance.Capture(data.phone);
            CaptureWorld(data.world);
            return SaveSystem.Write(data);
        }

        /// <summary>Stellt den Stand wieder her. Die Story läuft erst danach weiter.</summary>
        public void Restore(SaveData data)
        {
            timer = 0;
            RestoreWorld(data.world);
            DesktopOS.Instance.Restore(data.desktop);
            PhoneController.Instance.Restore(data.phone);
            HUD.Instance.SetObjective(data.story.objective);
            WorldActions.Instance.Restore(data.story);
            StoryDirector.Instance.Restore(data.story);
            // Geladen wird immer außerhalb des Verstecks.
            StoryDirector.Instance.SetFlag("hidden", false);
        }

        void CaptureWorld(WorldSave world)
        {
            world.position = player.transform.position;
            world.yaw = player.Yaw;
            world.pitch = player.Pitch;
            world.seated = GameState.Seated;
            Inventory.Instance.Capture(world);
            var lamp = player.GetComponent<Flashlight>();
            if (lamp != null) world.lampOff = lamp.Off;
            OwnCamera.Instance.Capture(world);
            foreach (var door in FindObjectsByType<FrontDoor>())
            {
                world.doorLocked = door.locked;
                world.doorOpen = door.IsOpen;
            }
            foreach (var door in FindObjectsByType<HouseDoor>())
                world.houseDoorOpen = door.swing.IsOpen;
            foreach (var s in FindObjectsByType<LightSwitch>())
                if (s.isOn) world.lightsOn.Add(s.lightName);
            foreach (var i in FindObjectsByType<Inspectable>())
                if (i.Index > 0) world.inspected.Add(new InspectSave { id = i.id, index = i.Index });
        }

        void RestoreWorld(WorldSave world)
        {
            player.SetPose(world.position, world.yaw, world.pitch);
            Inventory.Instance.Restore(world);
            var lamp = player.GetComponent<Flashlight>();
            if (lamp != null) lamp.Off = world.lampOff;
            OwnCamera.Instance.Restore(world);
            foreach (var door in FindObjectsByType<FrontDoor>())
            {
                door.Set(world.doorLocked);
                door.swing.Set(world.doorOpen, true);
            }
            foreach (var door in FindObjectsByType<HouseDoor>())
                door.swing.Set(world.houseDoorOpen, true);
            foreach (var s in FindObjectsByType<LightSwitch>())
                s.Set(world.lightsOn.Contains(s.lightName));
            foreach (var i in FindObjectsByType<Inspectable>())
            {
                var saved = world.inspected.Find(x => x.id == i.id);
                if (saved != null) i.Index = saved.index;
            }
            if (world.seated) seat.SitInstantly();
        }
    }
}
