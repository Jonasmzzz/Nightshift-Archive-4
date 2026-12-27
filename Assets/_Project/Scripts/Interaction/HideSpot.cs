using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Ein Versteck (Flag "hidden"). Der Schrank in der Wohnung ist vor dem Finale nur zum Ansehen;
    /// die Verstecke in Haus Waldruh ("free") gehen immer.
    /// </summary>
    public class HideSpot : Inspectable
    {
        public FirstPersonController player;
        [Tooltip("Kamerapose im Versteck.")]
        public Transform view;
        public bool free;
        public string hidePrompt = "Im Schrank verstecken";
        [Tooltip("Blick unter etwas hervor statt durch einen Türspalt.")]
        public bool low;

        static HideSpot current;

        static bool Finale => StoryDirector.Instance != null && StoryDirector.Instance.HasFlag("act4");

        bool Usable => free || Finale;

        public override string Prompt => Usable ? hidePrompt : base.Prompt;

        public override void Interact()
        {
            if (!Usable)
            {
                base.Interact();
                return;
            }
            current = this;
            GameState.Hidden = true;
            player.playerCamera.transform.SetPositionAndRotation(view.position, view.rotation);
            HUD.Instance.SetHiding(true, low);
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
