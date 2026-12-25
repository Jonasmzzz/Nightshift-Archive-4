using System.Linq;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Eine Schreckgestalt, die der JumpscareDirector beliebig hinstellt: ruckelige Bewegung, zuckender Kopf,
    /// aufgerissener Mund und ein eigenes fahles Licht von unten. Im Ruhezustand unsichtbar.
    /// </summary>
    public class ScareFigure : MonoBehaviour
    {
        public string id = "aussendienst";
        public Transform hips;   // "Bip01"
        public Transform head;
        public AnimationClip idle;
        public AnimationClip run;
        public SkinnedMeshRenderer[] faces;
        public Light faceLight;

        Renderer[] shapes;
        Vector3 hipsRest;
        AnimationClip playing;
        float fps = 8f, speed = 0.6f, clock, mouth, tilt;
        int frame = -1;

        public bool Visible { get; private set; }

        /// <summary>Ungefähr zwischen den Augen.</summary>
        public Vector3 Eyes => head.position + Vector3.up * 0.075f + transform.forward * 0.085f;

        void Awake()
        {
            shapes = GetComponentsInChildren<Renderer>(true);
            hipsRest = transform.InverseTransformPoint(hips.position);
            Hide();
        }

        public void Show(Vector3 feet, float yaw, bool running = false, float mouthOpen = 0f)
        {
            transform.SetPositionAndRotation(feet, Quaternion.Euler(0, yaw, 0));
            playing = running ? run : idle;
            fps = running ? 14f : 7f;
            speed = running ? 1.35f : 0.5f;
            clock = Random.value * 3f;
            mouth = mouthOpen;
            tilt = Random.Range(8f, 24f) * (Random.value < 0.5f ? -1f : 1f);
            frame = -1;
            Visible = true;
            foreach (var shape in shapes) shape.enabled = true;
            if (faceLight != null) faceLight.enabled = true;
            Sample();
            LightFace();
        }

        public void SetMouth(float open) => mouth = open;

        /// <summary>Verschiebt die Gestalt so, dass ihre Augen genau an diesem Punkt sind.</summary>
        public void PutEyesAt(Vector3 point)
        {
            transform.position += point - Eyes;
            LightFace();
        }

        public void Hide()
        {
            Visible = false;
            if (shapes != null)
                foreach (var shape in shapes) shape.enabled = false;
            if (faceLight != null) faceLight.enabled = false;
        }

        void LateUpdate()
        {
            if (!Visible) return;
            clock += Time.deltaTime;
            Sample();
            LightFace();
        }

        void Sample()
        {
            if (playing == null) return;
            int next = Mathf.FloorToInt(clock * speed * fps);
            if (next != frame)
            {
                frame = next;
                playing.SampleAnimation(hips.parent.gameObject, (frame / fps) % playing.length);
                // Laufbewegungen tragen die Figur fort: auf der Stelle halten, der Director bewegt sie.
                var local = transform.InverseTransformPoint(hips.position);
                hips.position = transform.TransformPoint(new Vector3(hipsRest.x, local.y, hipsRest.z));
                // Ab und zu zuckt der Kopf in eine neue Schräglage.
                if (Random.value < 0.18f) tilt = Random.Range(-32f, 32f);
                head.rotation = Quaternion.AngleAxis(tilt, transform.forward) * head.rotation;
            }
            foreach (var face in faces) Mouth(face);
        }

        void Mouth(SkinnedMeshRenderer face)
        {
            var mesh = face.sharedMesh;
            for (int i = 0; i < mesh.blendShapeCount; i++)
            {
                var name = mesh.GetBlendShapeName(i);
                if (name.EndsWith("AK_25_JawOpen")) face.SetBlendShapeWeight(i, mouth);
                else if (name.EndsWith("MouthStretchLeft") || name.EndsWith("MouthStretchRight"))
                    face.SetBlendShapeWeight(i, mouth * 0.7f);
                else if (name.EndsWith("EyeWideLeft") || name.EndsWith("EyeWideRight")) face.SetBlendShapeWeight(i, 100f);
                else if (name.EndsWith("BrowInnerUp")) face.SetBlendShapeWeight(i, mouth * 0.5f);
            }
        }

        void LightFace()
        {
            if (faceLight != null)
                faceLight.transform.position = Eyes + transform.forward * 0.38f - Vector3.up * 0.28f + transform.right * 0.12f;
        }
    }
}
