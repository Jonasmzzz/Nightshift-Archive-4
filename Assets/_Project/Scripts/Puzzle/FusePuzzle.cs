using System.Linq;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Der Sicherungskasten: gefundene Sicherungen in die Fassungen drücken, dann den Hebel umlegen.</summary>
    public class FusePuzzle : CloseView
    {
        public string flag = "hausStrom";
        public string[] items;
        public GameObject[] fuses;
        public Renderer[] lamps;
        public Material lampOff, lampOn;
        public Transform lever;

        float leverAngle;

        protected override bool Finished => Story != null && Story.HasFlag(flag);

        int Placed => fuses.Count(f => f.activeSelf);

        int Carried => Inventory.Instance == null ? 0 : items.Count(Inventory.Instance.Has);

        protected override string HelpText => Placed >= fuses.Length
            ? "Hebel anklicken"
            : $"Fassung anklicken zum Einsetzen     Sicherungen dabei: {Mathf.Max(0, Carried - Placed)}";

        protected override void Update()
        {
            bool done = Finished;
            if (done)
                foreach (var fuse in fuses)
                    if (!fuse.activeSelf) fuse.SetActive(true);
            for (int i = 0; i < lamps.Length; i++) lamps[i].sharedMaterial = fuses[i].activeSelf ? lampOn : lampOff;
            leverAngle = Mathf.MoveTowards(leverAngle, done ? 110f : 0f, Time.deltaTime * 400f);
            lever.localRotation = Quaternion.Euler(-leverAngle, 0, 0);
            base.Update();
        }

        protected override void Pressed(PuzzlePart part, Ray ray)
        {
            if (part.id == "hebel") Pull();
            else Insert(int.Parse(part.id));
        }

        void Insert(int socket)
        {
            if (fuses[socket].activeSelf) return;
            if (Placed >= Carried)
            {
                AudioManager.PlayAt("door_lock", lever.position, 0.4f);
                HUD.Instance.Think("Dafür fehlt mir noch eine Sicherung.", 3f);
                return;
            }
            fuses[socket].SetActive(true);
            AudioManager.PlayAt("switch", fuses[socket].transform.position, 0.8f);
        }

        void Pull()
        {
            if (Placed < fuses.Length)
            {
                AudioManager.PlayAt("door_lock", lever.position, 0.5f);
                HUD.Instance.Think("Ohne alle drei Sicherungen tut sich nichts.", 3f);
                return;
            }
            foreach (var item in items) Inventory.Instance.Remove(item);
            AudioManager.PlayAt("switch", lever.position, 1f);
            Story.SetFlag(flag);
            GameEvents.Raise("use", "sicherungskasten");
            CloseSoon(1.5f);
        }
    }
}
