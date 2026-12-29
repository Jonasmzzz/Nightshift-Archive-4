using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Nachtschicht
{
    /// <summary>Erwischt: Schreckmoment, schwarzer Bildschirm mit dem Grund, Klick lädt den letzten Stand.</summary>
    public static class DeathScreen
    {
        public static IEnumerator Show(Transform parent, string headline, string reason, string who = "aussendienst")
        {
            GameState.Locked = true; // ab hier wird auch nicht mehr gespeichert
            PhoneController.Instance.Close();
            yield return JumpscareDirector.Instance.Attack(who);
            GameState.Locked = true;

            var canvas = UIFactory.OverlayCanvas("Tod", 90, parent);
            var black = UIFactory.Panel("Black", canvas.transform, Color.black, false);
            black.rectTransform.Stretch();
            var title = UIFactory.Text(black.transform, headline, 54, new Color(0.75f, 0.16f, 0.14f),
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
