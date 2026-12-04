using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    [InitializeOnLoad]
    public static class CreaturePlayReview
    {
        private const string Pending = "Marco.CreaturePlayReview";
        private static CriaturaIA ai;
        private static CreatureVisualMotion motion;
        private static Vector3 initial;
        private static Quaternion headPose;
        private static double deadline;
        private static int stage, checks;
        private static float speed;
        static CreaturePlayReview()
        {
            EditorApplication.playModeStateChanged += state => {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
                SessionState.EraseBool(Pending); deadline = EditorApplication.timeSinceStartup + 1;
                EditorApplication.update += Tick;
            };
        }
        public static void Run()
        {
            EditorSceneManager.OpenScene(CreatureDelivery.ScenePath);
            CreatureDelivery.Verify();
            SessionState.SetBool(Pending, true); EditorApplication.EnterPlaymode();
        }
        private static void Check(bool ok, string name)
        { if (!ok) throw new InvalidOperationException(name); checks++; Debug.Log("EFFIGY_PLAY_PASS " + name); }
        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup < deadline) return;
            try
            {
                switch (stage++)
                {
                    case 0:
                        ai = Object.FindFirstObjectByType<CriaturaIA>(); motion = ai.GetComponentInChildren<CreatureVisualMotion>();
                        Check(ai.jugador && ai.jugador.CompareTag("Player"), "IA resuelve al jugador real");
                        Check(motion.animator.isInitialized && motion.animator.avatar && motion.animator.avatar.isValid, "Avatar genérico válido en Play");
                        var target = new GameObject("Review temporary distant player").transform;
                        target.position = new Vector3(-100, 1.5f, -100); ai.jugador = target;
                        initial = ai.transform.position; speed = ai.velocidad;
                        headPose = motion.GetComponentsInChildren<Transform>().First(t => t.name == "L_Thigh").localRotation;
                        deadline = EditorApplication.timeSinceStartup + .8; break;
                    case 1:
                        Check(Vector3.Distance(initial, ai.transform.position) > .2f, "Patrulla original desplaza la criatura");
                        Check(motion.IsWalking && motion.MeasuredSpeed > .5f, "Marcha sigue el desplazamiento real");
                        Check(motion.animator.GetBool("Walking"), "Animator reproduce marcha");
                        Check(motion.spatialAnchors.All(t => Vector3.Distance(t.position, motion.transform.TransformPoint(0,1.5f,0)) < .02f),
                            "Audio espacial sigue al actor sin fuentes duplicadas");
                        Debug.Log("EFFIGY_ANIM_STATE " + motion.animator.GetCurrentAnimatorStateInfo(0).normalizedTime + " rate=" + motion.animator.GetFloat("PlaybackRate") + " pose=" + motion.GetComponentsInChildren<Transform>().First(t => t.name == "L_Thigh").localRotation);
                        Check(Quaternion.Angle(headPose, motion.GetComponentsInChildren<Transform>().First(t => t.name == "L_Thigh").localRotation) > .1f,
                            "Esqueleto se anima, no es una estatua rígida");
                        var guilt = Object.FindFirstObjectByType<NivelCulpa>(); guilt.SubirCulpa();
                        Check(ai.velocidad > speed, "Sistema de culpa del equipo conserva aumento de velocidad");
                        deadline = EditorApplication.timeSinceStartup + .4; break;
                    case 2:
                        Check(motion.animator.GetFloat("PlaybackRate") > 1.5f, "Ritmo de animación responde a velocidad aumentada");
                        ai.enabled = false; ai.transform.position += Vector3.right * 20;
                        deadline = EditorApplication.timeSinceStartup + .1; break;
                    case 3:
                        Check(!motion.IsWalking && motion.MeasuredSpeed < .01f, "Teletransporte no produce marcha falsa");
                        Check(motion.transform.localPosition == new Vector3(0,-1,0), "Visual permanece unido a los pies de la colisión");
                        Time.timeScale = 0; deadline = EditorApplication.timeSinceStartup + .2; break;
                    case 4:
                        Check(!motion.IsWalking && motion.MeasuredSpeed == 0, "Pausa sin división por cero ni movimiento residual");
                        Time.timeScale = 1;
                        Capture();
                        Debug.Log("EFFIGY_PLAY_REVIEW_PASS checks=" + checks);
                        Directory.CreateDirectory("Builds/Verification");
                        File.WriteAllText("Builds/Verification/creature-play.txt", "PASS Unity " + Application.unityVersion + "\n" + checks + " checks\nPatrol, animated skeleton, guilt speed, teleport, pause, render.\n");
                        EditorApplication.update -= Tick; EditorApplication.Exit(0); break;
                }
            }
            catch (Exception error) { Time.timeScale = 1; Debug.LogException(error); EditorApplication.update -= Tick; EditorApplication.Exit(1); }
        }
        private static void Capture()
        {
            var clone = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CreatureDelivery.PrefabPath));
            clone.transform.position = new Vector3(1000,1000,1000);
            foreach (var t in clone.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 30;
            clone.GetComponent<CreatureVisualMotion>().enabled = false;
            var a = clone.GetComponentInChildren<Animator>(); a.SetBool("Walking", false); a.Update(0);
            Vector3 center = clone.transform.position + Vector3.up * 1.05f;
            var camera = new GameObject("Review camera").AddComponent<Camera>();
            camera.transform.position = center + new Vector3(.45f,.28f, 4);
            camera.transform.LookAt(center); camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.018f,.023f,.03f); camera.cullingMask = 1 << 30;
            camera.orthographic = true; camera.orthographicSize = 1.25f; camera.nearClipPlane = .1f; camera.farClipPlane = 10;
            Light AddLight(Vector3 offset, float intensity, Color color)
            {
                var light = new GameObject("Review light").AddComponent<Light>();light.type = LightType.Directional;
                light.transform.position = center + offset; light.transform.LookAt(center);
                light.intensity = intensity; light.color = color; light.cullingMask = 1 << 30;return light;
            }
            var key = AddLight(new Vector3(-2,3,3),1.8f,new Color(.86f,.91f,1));
            var rim = AddLight(new Vector3(2,2,-2),1.1f,new Color(.55f,.7f,1));
            var texture = new RenderTexture(1000,1100,24); camera.targetTexture = texture; camera.Render();
            var old = RenderTexture.active; RenderTexture.active = texture;
            var image = new Texture2D(1000,1100,TextureFormat.RGB24,false); image.ReadPixels(new Rect(0,0,1000,1100),0,0);image.Apply();
            string folder = Path.GetFullPath("../output/Criatura");Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder,"Effigy_Unity.png"),image.EncodeToPNG());RenderTexture.active = old;
            camera.targetTexture = null; texture.Release();
            Object.DestroyImmediate(image);Object.DestroyImmediate(texture);Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(key.gameObject);Object.DestroyImmediate(rim.gameObject);Object.DestroyImmediate(clone);
        }
    }
}
