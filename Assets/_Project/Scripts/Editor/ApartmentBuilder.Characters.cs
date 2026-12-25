using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nachtschicht.EditorTools
{
    /// <summary>
    /// Die Menschen im Spiel: Figuren aus Microsoft Rocketbox (MIT) im Retro-Look, also kleine Texturen ohne
    /// Glättung, fahle Haut und dunkle Augen (die Texturen sind schon so bearbeitet).
    /// </summary>
    public static partial class ApartmentBuilder
    {
        const string CharacterDir = Root + "/ThirdParty/Rocketbox/Figuren";
        const string MotionDir = Root + "/ThirdParty/Rocketbox/Bewegungen";

        /// <summary>
        /// Außendienst: der ältere Mann. Du: der Mann im Kapuzenpulli (auch der Verfolger). Rike: die Frau.
        /// Die übrigen kommen nur auf den Fotos vor.
        /// </summary>
        enum Figur { Aussendienst, Verfolger, Rike, Demir, Brandt, Mieterin }

        static string ModelPath(Figur who) => CharacterDir + "/" + (who switch
        {
            Figur.Aussendienst => "Male_Adult_03",
            Figur.Verfolger => "Male_Adult_20",
            Figur.Demir => "Male_Adult_08",
            Figur.Brandt => "Female_Adult_01",
            Figur.Mieterin => "Female_Adult_12",
            _ => "Female_Adult_07"
        }) + "_facial.fbx";

        static string MotionPath(string motion) => $"{MotionDir}/{motion}.max.fbx";

        static void PrepareCharacters()
        {
            foreach (Figur who in System.Enum.GetValues(typeof(Figur))) PrepareModel(ModelPath(who), false);
            foreach (var motion in new[] { "m_idle_neutral_01", "f_idle_neutral_01", "m_walk_neutral", "m_run_fast_01" })
                PrepareModel(MotionPath(motion), true);

            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { CharacterDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.filterMode == FilterMode.Point) continue;
                importer.filterMode = FilterMode.Point;
                importer.maxTextureSize = 256;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = path.Contains("opacity");
                importer.SaveAndReimport();
            }
        }

        static void PrepareModel(string path, bool motion)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer.animationType == ModelImporterAnimationType.Legacy && importer.importAnimation == motion) return;
            importer.animationType = ModelImporterAnimationType.Legacy;
            importer.importAnimation = motion;
            importer.importCameras = false;
            importer.importLights = false;
            importer.SaveAndReimport();
        }

        static AnimationClip Motion(string motion) => AssetDatabase.LoadAllAssetsAtPath(MotionPath(motion))
            .OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));

        static Material CharacterMaterial(string name)
        {
            var material = Mat("Figur_" + name, "#ffffff", 0.04f);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{CharacterDir}/{name}.png"));
            if (name.EndsWith("opacity")) // Haare und Wimpern: ausgestanzt, von beiden Seiten sichtbar
            {
                material.SetFloat("_AlphaClip", 1);
                material.SetFloat("_Cutoff", 0.35f);
                material.SetFloat("_Cull", (float)CullMode.Off);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            return material;
        }

        /// <summary>
        /// Stellt eine Figur mit den Füßen auf "feet"; bei Drehung 0 schaut sie nach +Z. Die Haltung kommt aus
        /// dem Bild "time" der Bewegung. Liefert die Hülle; das Modell ist ihr einziges Kind.
        /// </summary>
        static Transform Character(Transform parent, Figur who, Vector3 feet, float yaw, string motion = null,
            float time = 1f, bool sitting = false, float headRoll = 0)
        {
            motion ??= who == Figur.Rike || who == Figur.Brandt || who == Figur.Mieterin ? "f_idle_neutral_01" : "m_idle_neutral_01";

            var holder = Group(who.ToString(), parent);
            holder.position = feet;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(who)), holder);
            model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var animation in model.GetComponentsInChildren<Animation>()) animation.enabled = false;

            foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => CharacterMaterial(m.name)).ToArray();
                renderer.updateWhenOffscreen = true;
                Face(renderer, who);
            }

            Motion(motion).SampleAnimation(model, time);
            Transform Bone(string name) => model.GetComponentsInChildren<Transform>().First(t => t.name == name);

            // Laufbewegungen tragen die Figur fort: auf der Stelle halten.
            var root = Bone("Bip01");
            root.position = new Vector3(feet.x, root.position.y, feet.z);

            if (sitting)
            {
                foreach (var side in new[] { "L", "R" })
                {
                    Bone($"Bip01 {side} Thigh").Rotate(Vector3.right, -86, Space.World);
                    Bone($"Bip01 {side} Calf").Rotate(Vector3.right, 86, Space.World);
                    Bone($"Bip01 {side} UpperArm").Rotate(Vector3.right, -28, Space.World);
                    Bone($"Bip01 {side} Forearm").Rotate(Vector3.right, -55, Space.World);
                }
                root.position += Vector3.up * (feet.y + 0.56f - Bone("Bip01 Pelvis").position.y);
            }
            if (headRoll != 0)
            {
                var head = Bone("Bip01 Head");
                head.rotation = Quaternion.AngleAxis(headRoll, Vector3.forward) * head.rotation;
            }

            holder.rotation = Quaternion.Euler(0, yaw, 0);
            return holder;
        }

        /// <summary>Lässt eine Figur in der Szene ruckelig weiteratmen.</summary>
        static void Breathe(Transform holder, float headRoll, string motion = "m_idle_neutral_01")
        {
            var model = holder.GetChild(0);
            var figure = model.gameObject.AddComponent<StiffFigure>();
            figure.clip = Motion(motion);
            figure.head = model.GetComponentsInChildren<Transform>().First(t => t.name == "Bip01 Head");
            figure.headRoll = headRoll;
        }

        /// <summary>Der Außendienst reißt die Augen auf und lächelt starr.</summary>
        static void Face(SkinnedMeshRenderer renderer, Figur who)
        {
            if (who != Figur.Aussendienst) return;
            var mesh = renderer.sharedMesh;
            for (int i = 0; i < mesh.blendShapeCount; i++)
            {
                var name = mesh.GetBlendShapeName(i);
                if (name.EndsWith("EyeWideLeft") || name.EndsWith("EyeWideRight")) renderer.SetBlendShapeWeight(i, 100);
                else if (name.EndsWith("MouthSmileLeft") || name.EndsWith("MouthSmileRight")) renderer.SetBlendShapeWeight(i, 45);
            }
        }
    }
}
