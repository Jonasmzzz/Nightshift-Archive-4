using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Die Limousine ("Retro Car With Interior" von Bricchi Games, CC BY 4.0). 4,73 m lang, Lenkrad links,
    /// Haube, Türen, Räder, Lenkrad und Kofferraum sind eigene Teile. Vorn ist +Z, der Ursprung liegt
    /// mittig auf dem Boden.
    /// </summary>
    public static partial class ApartmentBuilder
    {
        const string CarFolder = Root + "/ThirdParty/Bricchi/RetroCar";

        static Material CarPaint(string color, bool lights)
        {
            // Etwas abgedunkelt: unverändert leuchtet der Lack wie Spielzeug.
            var tint = color == "Red" ? "#b09a9a" : color == "White" ? "#b8bab8" : "#b4b6bc";
            var m = Mat($"Auto_Lack_{color}{(lights ? "_an" : "")}", tint, 0.55f, metallic: 0.25f,
                emission: lights ? new Color(0.46f, 0.36f, 0.3f) : (Color?)null);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarFolder}/{color} Car Texture.png"));
            if (lights) m.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CarFolder}/Emissive Texture.png"));
            EditorUtility.SetDirty(m);
            return m;
        }

        static Transform RetroCar(Transform parent, Vector3 ground, float yaw, string color, bool lights, bool solid)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CarFolder}/Car.fbx");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            var car = Group("Limousine", parent);
            car.position = ground;
            // Die Datei liegt nicht mittig: so stehen die Reifen auf dem Boden und die Mitte im Ursprung.
            model.transform.position = ground + new Vector3(0.08f, 0.775f, 0.38f);
            model.transform.SetParent(car, true);
            car.rotation = Quaternion.Euler(0, yaw, 0);

            var paint = CarPaint(color, lights);
            var glass = Mat("Auto_Scheibe", "#223044", 0.9f, transparent: true);
            glass.SetColor("_BaseColor", new Color(0.13f, 0.18f, 0.27f, 0.3f));
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterials = renderer.sharedMaterials
                    .Select(m => m != null && m.name.Contains("window") ? glass : paint).ToArray();

            if (solid)
            {
                CarBlock(car, "Rumpf", new Vector3(0, 0.6f, 0), new Vector3(1.72f, 0.75f, 4.7f));
                CarBlock(car, "Dach", new Vector3(0, 1.25f, -0.3f), new Vector3(1.5f, 0.55f, 2.2f));
            }
            return car;
        }

        static void CarBlock(Transform car, string name, Vector3 local, Vector3 size)
        {
            var block = new GameObject(name);
            block.transform.SetParent(car, false);
            block.transform.localPosition = local;
            block.AddComponent<BoxCollider>().size = size;
        }

        static Transform CarPart(Transform car, string name) =>
            car.GetComponentsInChildren<Transform>().First(t => t.name == name);
    }
}
