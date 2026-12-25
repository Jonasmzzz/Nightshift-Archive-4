using System.Linq;
using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Die Schreckgestalten (die bekannten Figuren mit Leichen-Texturen) und der Regisseur, der sie auftauchen lässt.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        static void BuildScares(FirstPersonController player)
        {
            var root = Group("Schreckmomente");
            var director = root.gameObject.AddComponent<JumpscareDirector>();
            director.player = player;
            director.figures = new[]
            {
                ScareGhost(root, Figur.Aussendienst, "aussendienst"),
                ScareGhost(root, Figur.Rike, "rike"),
                ScareGhost(root, Figur.Verfolger, "verfolger")
            };

            var window = Group("Gesicht am Fenster", root);
            window.SetPositionAndRotation(new Vector3(0.2f, 1.52f, 2.43f), Quaternion.Euler(0, 180, 0));
            director.windowSpot = window;
        }

        static ScareFigure ScareGhost(Transform parent, Figur who, string id)
        {
            // Weit unter der Straße geparkt; sichtbar wird sie erst, wenn der Regisseur sie holt.
            var holder = Character(parent, who, new Vector3(0, -30f, 0), 0);
            holder.name = "Gestalt " + id;
            var model = holder.GetChild(0);
            foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m =>
                {
                    var name = m.name.Substring("Figur_".Length);
                    return name.EndsWith("opacity") ? m : CharacterMaterial(name + "_horror");
                }).ToArray();

            Transform Bone(string bone) => model.GetComponentsInChildren<Transform>().First(t => t.name == bone);
            var figure = holder.gameObject.AddComponent<ScareFigure>();
            figure.id = id;
            figure.hips = Bone("Bip01");
            figure.head = Bone("Bip01 Head");
            figure.idle = Motion(who == Figur.Rike ? "f_idle_neutral_01" : "m_idle_neutral_01");
            figure.run = Motion("m_run_fast_01");
            figure.faces = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            figure.faceLight = PointLight("Gesichtslicht", holder, holder.position + new Vector3(0, 1.4f, 0.4f), "#c9d6ff",
                0.75f, 1.7f);
            figure.faceLight.enabled = false;
            return figure;
        }
    }
}
