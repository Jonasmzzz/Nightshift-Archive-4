using UnityEngine;
using UnityEngine.InputSystem;

namespace Nachtschicht
{
    /// <summary>Die Fotowand im Hausmeisterraum: herangehen, ein Klick holt einen Abzug groß heran, der nächste zurück.</summary>
    public class PhotoWall : CloseView
    {
        public string id = "fotowand";
        public float distance = 0.5f;
        public string[] thoughts;

        Transform chosen, clicked;
        int seen;

        protected override string HelpText => chosen == null ? "Foto anklicken: groß ansehen" : "Klicken: zurück zur Wand";

        protected override void Opened()
        {
            chosen = clicked = null;
            if (thoughts != null && thoughts.Length > 0) HUD.Instance.Think(thoughts[Mathf.Min(seen++, thoughts.Length - 1)]);
            GameEvents.Raise("inspect", id);
        }

        protected override void Pressed(PuzzlePart part, Ray ray) => clicked = part.transform;

        protected override void Tick(Mouse mouse)
        {
            if (mouse.leftButton.wasPressedThisFrame)
            {
                chosen = chosen == null ? clicked : null;
                clicked = null;
                if (chosen != null) AudioManager.Play("click", 0.4f);
            }
            var cam = player.playerCamera.transform;
            var target = chosen != null ? chosen.position - eye.forward * distance : eye.position;
            cam.position = Vector3.Lerp(cam.position, target, 1f - Mathf.Exp(-12f * Time.deltaTime));
        }
    }
}
