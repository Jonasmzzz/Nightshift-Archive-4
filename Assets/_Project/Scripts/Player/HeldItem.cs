using System;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Unten rechts im Bild, was in der Leiste ausgewählt ist, von der Hand nur ein kleines Stück. Modelle baut
    /// der Szenenbau (ApartmentBuilder.Hand) an die Kamera, hier wird nur gezeigt und bewegt.
    /// </summary>
    public class HeldItem : MonoBehaviour
    {
        [Serializable]
        public struct Entry
        {
            public string kind;      // Sorte wie in der Leiste
            public GameObject hand;  // Haltung samt Arm
            public GameObject item;  // das Ding darin
        }

        public Transform root;
        public Entry[] entries;
        public Light fill;

        CharacterController body;
        Camera view;
        string shown = "";
        float raised, phase, stride;
        Vector2 sway;
        Quaternion lastLook;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            view = root.GetComponentInParent<Camera>(true);
            foreach (var entry in entries)
            {
                entry.hand.SetActive(false);
                entry.item.SetActive(false);
            }
            root.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            var bag = Inventory.Instance;
            var story = StoryDirector.Instance;
            bool free = bag != null && story != null && story.Running && Inventory.HandsFree;
            string wanted = free ? bag.HeldKind : "";

            float dt = Time.deltaTime;
            // Beim Hinsetzen, Verstecken oder in Ansichten ist die Hand sofort weg, sonst senkt sie sich.
            if (!free) raised = 0;
            else raised = Mathf.MoveTowards(raised, wanted == shown && shown != "" ? 1f : 0f, dt * 5f);
            if (wanted != shown && raised <= 0) Show(wanted);

            bool visible = shown != "" && free;
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) return;

            var look = root.parent.rotation;
            var turned = Quaternion.Inverse(lastLook) * look;
            lastLook = look;
            float yaw = Mathf.DeltaAngle(0, turned.eulerAngles.y), pitch = Mathf.DeltaAngle(0, turned.eulerAngles.x);
            // Die Hand hinkt dem Blick ein wenig nach.
            var lag = new Vector2(Mathf.Clamp(-yaw * 0.006f, -0.035f, 0.035f), Mathf.Clamp(pitch * 0.006f, -0.03f, 0.03f));
            sway = Vector2.Lerp(sway, lag, 1f - Mathf.Exp(-9f * dt));

            var velocity = body != null ? body.velocity : Vector3.zero;
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            stride = Mathf.MoveTowards(stride, Mathf.Clamp01(speed / 2f), dt * 3f);
            phase += dt * (4f + speed * 2.4f);
            float breath = Mathf.Sin(Time.time * 1.4f) * 0.003f;
            var bob = new Vector3(Mathf.Sin(phase) * 0.012f, Mathf.Abs(Mathf.Cos(phase)) * 0.01f, 0) * stride;

            float down = 1f - raised * raised * (3f - 2f * raised);
            var offset = new Vector3(sway.x, sway.y + breath - down * 0.3f, 0) + bob;
            // Gebaut für 16:9: auf breiteren Bildschirmen wandert alles mit in die Ecke.
            if (view != null) offset.x += (view.aspect - 16f / 9f) * 0.21f;
            // Alles im Maßstab der Hand, die verkleinert dicht vor der Kamera liegt und so nicht in Wänden steckt.
            root.localPosition = offset * root.localScale.x;
        }

        void Show(string kind)
        {
            shown = "";
            foreach (var entry in entries)
            {
                entry.hand.SetActive(false);
                entry.item.SetActive(false);
            }
            foreach (var entry in entries)
            {
                if (entry.kind != kind) continue;
                entry.hand.SetActive(true);
                entry.item.SetActive(true);
                shown = kind;
                lastLook = root.parent.rotation;
                sway = Vector2.zero;
                return;
            }
        }
    }
}
