using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Die Standuhr: beide Zeiger mit der Maus ziehen. Bei 03:58 springt unten die Lade auf.
    /// "face" liegt in der Mitte des Zifferblatts, +Z zeigt in die Uhr hinein.
    /// </summary>
    public class ClockPuzzle : CloseView
    {
        public Transform face, hourHand, minuteHand;
        public string flag = "uhrGestellt";
        public int hour = 1, minute;
        public float grip = 0.09f;

        const int Hour = 3, Minute = 58;

        protected override bool Finished => Story != null && Story.HasFlag(flag);

        protected override string HelpText => $"Zeiger ziehen: außen der große, innen der kleine     Stand: {hour:00}:{minute:00}";

        protected override void Update()
        {
            if (Finished && Active != this)
            {
                hour = Hour;
                minute = Minute;
            }
            Show();
            base.Update();
        }

        void Show()
        {
            minuteHand.localRotation = Quaternion.Euler(0, 0, -minute * 6f);
            hourHand.localRotation = Quaternion.Euler(0, 0, -(hour % 12 * 30f + minute * 0.5f));
        }

        bool big = true;

        protected override void Pressed(PuzzlePart part, Ray ray)
        {
            // Innen auf dem Zifferblatt greift man den kleinen Zeiger, außen den großen.
            if (!Local(ray, out var local)) return;
            big = new Vector2(local.x, local.y).magnitude > grip;
            Turn(local);
        }

        protected override void Held(PuzzlePart part, Ray ray)
        {
            if (Local(ray, out var local)) Turn(local);
        }

        bool Local(Ray ray, out Vector3 local)
        {
            local = default;
            var plane = new Plane(face.forward, face.position);
            if (!plane.Raycast(ray, out float distance)) return false;
            local = face.InverseTransformPoint(ray.GetPoint(distance));
            return true;
        }

        void Turn(Vector3 local)
        {
            float angle = Mathf.Repeat(Mathf.Atan2(local.x, local.y) * Mathf.Rad2Deg, 360f);
            int newHour = hour, newMinute = minute;
            if (big) newMinute = Mathf.RoundToInt(angle / 6f) % 60;
            else
            {
                newHour = Mathf.RoundToInt(Mathf.Repeat(angle - minute * 0.5f, 360f) / 30f) % 12;
                if (newHour == 0) newHour = 12;
            }
            if (newHour == hour && newMinute == minute) return;
            hour = newHour;
            minute = newMinute;
            AudioManager.PlayAt("click", face.position, 0.6f);
        }

        protected override void Released(PuzzlePart part)
        {
            // Eine Minute daneben zählt mit: man stellt mit der Maus, nicht mit der Lupe.
            if (hour != Hour || Mathf.Abs(minute - Minute) > 1) return;
            minute = Minute;
            AudioManager.PlayAt("coin", face.position, 0.7f);
            AudioManager.PlayAt("door_lock", face.position, 0.8f);
            Story.SetFlag(flag);
            GameEvents.Raise("use", "standuhr");
            CloseSoon(1.8f);
        }
    }
}
