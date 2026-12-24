using UnityEngine;

namespace Nachtschicht
{
    /// <summary>Der Schrank: vorher nur zum Ansehen, im Finale ein Versteck (Flag "hidden").</summary>
    public class HideSpot : Inspectable
    {
        public FirstPersonController player;
        [Tooltip("Kamerapose im Versteck.")]
        public Transform view;

        static HideSpot current;

        static bool Finale => StoryDirector.Instance != null && StoryDirector.Instance.HasFlag("act4");

        public override string Prompt => Finale ? "Im Schrank verstecken" : base.Prompt;

        public override void Interact()
        {
            if (!Finale)
            {
                base.Interact();
                return;
            }
            current = this;
            GameState.Hidden = true;
            player.playerCamera.transform.SetPositionAndRotation(view.position, view.rotation);
            HUD.Instance.SetHiding(true);
            AudioManager.Play("door_open", 0.3f, 1.6f);
            StoryDirector.Instance.SetFlag("hidden");
            GameEvents.Raise("hid");
        }

        public static void Leave()
        {
            if (!GameState.Hidden || current == null) return;
            var cam = current.player.playerCamera.transform;
            cam.localPosition = current.player.CameraRestLocalPosition;
            cam.localRotation = current.player.CameraLookLocalRotation;
            GameState.Hidden = false;
            HUD.Instance.SetHiding(false);
            AudioManager.Play("door_open", 0.3f, 1.6f);
            StoryDirector.Instance.SetFlag("hidden", false);
            GameEvents.Raise("unhid");
        }
    }
}
