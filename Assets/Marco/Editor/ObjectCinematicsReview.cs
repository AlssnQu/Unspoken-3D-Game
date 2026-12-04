using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    [InitializeOnLoad]
    public static class ObjectCinematicsReview
    {
        private const string Pending = "Marco.FourCinematicsReview";
        private static ObjectMemoryPresentation presentation;
        private static int step, shot;
        private static int endShot = 4;
        private static double deadline;
        private static float originalFov;
        private static bool[] states;
        private static int textCountBefore;
        private static bool previousBeam;

        static ObjectCinematicsReview()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
                SessionState.EraseBool(Pending);
                shot = SessionState.GetInt(Pending + ".start", 0);
                endShot = SessionState.GetInt(Pending + ".end", 4);
                deadline = EditorApplication.timeSinceStartup + 2;
                EditorApplication.update += Tick;
            };
        }

        public static void Run()
        {
            ObjectCinematicsSetup.BuildPhoneReview();
            var phonePresentation = Object.FindFirstObjectByType<ObjectMemoryPresentation>();
            Check(phonePresentation.teamPhoneDirector, "Referencia al Timeline real de Daya configurada");
            ObjectCinematicsSetup.Build();
            SessionState.SetBool(Pending, true);
            SessionState.SetInt(Pending + ".start", 0);
            SessionState.SetInt(Pending + ".end", 4);
            EditorApplication.EnterPlaymode();
        }

        public static void RunPhone()
        {
            ObjectCinematicsSetup.BuildPhoneReview();
            ObjectCinematicsSetup.Build();
            SessionState.SetBool(Pending, true);
            SessionState.SetInt(Pending + ".start", 1);
            SessionState.SetInt(Pending + ".end", 2);
            EditorApplication.EnterPlaymode();
        }

        public static void RunIntegrated()
        {
            MainCinematicsDelivery.IntegrateAndVerify();
            SessionState.SetBool(Pending, true);
            SessionState.SetInt(Pending + ".start", 0);
            SessionState.SetInt(Pending + ".end", 4);
            EditorApplication.EnterPlaymode();
        }

        public static void RunPhoneIntegrated()
        {
            MainCinematicsDelivery.IntegrateAndVerify();
            SessionState.SetBool(Pending, true);
            SessionState.SetInt(Pending + ".start", 1);
            SessionState.SetInt(Pending + ".end", 2);
            EditorApplication.EnterPlaymode();
        }

        public static void RunExistingIntegrated()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");
            SessionState.SetBool(Pending, true);
            SessionState.SetInt(Pending + ".start", 0);
            SessionState.SetInt(Pending + ".end", 4);
            EditorApplication.EnterPlaymode();
        }

        private static void Check(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException(name);
            Debug.Log("FOUR_CINEMATICS_PASS " + name);
        }

        private static void Tick()
        {
            try
            {
                if (step == 2)
                {
                    if (presentation.IsPlaying && EditorApplication.timeSinceStartup < deadline) return;
                }
                else if (EditorApplication.timeSinceStartup < deadline) return;
                if (!presentation)
                {
                    presentation = Object.FindFirstObjectByType<ObjectMemoryPresentation>();
                    Check(presentation && presentation.shots.Length == 4, "Cuatro secuencias configuradas");
                    Check(presentation.shots.All(item => item.model.GetComponentsInChildren<Renderer>(true)
                        .Any(renderer => renderer.sharedMaterial && renderer.sharedMaterial.HasProperty("_BaseMap")
                            && renderer.sharedMaterial.GetTexture("_BaseMap"))), "Objetos con materiales detallados");
                    originalFov = presentation.view.fieldOfView;
                    states = presentation.controls.Select(control => control && control.enabled).ToArray();
                    Check(!presentation.reviewVoicesEnabled && presentation.voice.mute
                        && (!presentation.phoneDialogue || presentation.phoneDialogue.mute), "Presentación sin voz sintética audible por defecto");
                    presentation.SetReviewVoices(true);
                    Check(!presentation.voice.mute && (!presentation.phoneDialogue || !presentation.phoneDialogue.mute), "Voces de revisión activables");
                    presentation.SetReviewVoices(false);

                }
                if (shot == endShot)
                {
                    presentation.controls[0].enabled = false;
                    presentation.Play(0);
                    presentation.enabled = false;
                    Check(!presentation.IsPlaying && !presentation.controls[0].enabled, "Desactivación conserva control previamente apagado");
                    presentation.controls[0].enabled = states[0];
                    Finish(0);
                    return;
                }
                if (step == 0)
                {
                    textCountBefore = presentation.titleCue.PlayCount + presentation.captionCue.PlayCount;
                    previousBeam = presentation.walkthroughBeam && presentation.walkthroughBeam.enabled;
                    presentation.Play(shot);
                    Check(presentation.CurrentShot == shot, "Inicio " + shot);
                    Check(presentation.controls.All(control => !control || !control.enabled), "Bloqueo " + shot);
                    if (shot == 0) Check(!presentation.walkthroughBeam || !presentation.walkthroughBeam.enabled,
                        "El haz real sustituye la luz de recorrido durante el encendido");
                    deadline = EditorApplication.timeSinceStartup + 4.6;
                    step = 1;
                }
                else if (step == 1)
                {
                    Check(presentation.caption.text.Length > 0, "Subtítulo " + shot);
                    Check(presentation.shots[shot].model.gameObject.activeSelf, "Objeto visible " + shot);
                    var item = presentation.shots[shot];
                    Check(item.hands.Length == 2 && item.hands.All(hand => hand && hand.fingerJoints.Length == 8),
                        "Dos manos articuladas " + shot);
                    Check(item.hands.All(hand => hand.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                        .Any(renderer => renderer.sharedMesh && renderer.sharedMesh.triangles.Length > 300)), "Geometría de manos presente " + shot);
                    Check(item.hands.All(hand => hand.curlAxes.Length == hand.fingerJoints.Length
                        && hand.curlAxes.All(axis => axis.sqrMagnitude > .9f)), "Ejes de flexión válidos " + shot);
                    Check(item.firstVoice && item.secondVoice && item.firstVoice.channels == 1 && item.firstVoice.frequency == 48000,
                        "Narración sintética mono a 48 kHz " + shot);
                    Check(presentation.voice.isPlaying, "Primera línea reproduciéndose " + shot);
                    Check(presentation.view.fieldOfView < originalFov, "Acercamiento óptico " + shot);
                    Check((item.model.lossyScale - Vector3.one).sqrMagnitude < .0001f,
                        "Proporciones independientes de la escala del jugador " + shot);
                    Check(presentation.titleCue.PlayCount + presentation.captionCue.PlayCount == textCountBefore + 2,
                        "Una señal de título y una de primera frase sin repetición " + shot);
                    if (shot == 1) VerifyPhoneContact(item);
                    float lit = Capture(shot);
                    if (shot == 0 && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "ObjectCinematicsReview")
                    {
                        var light = item.practical;
                        Debug.Log("FLASHLIGHT_RAY origin=" + light.transform.position + " direction=" + light.transform.forward
                            + " intensity=" + light.intensity);
                        var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
                        Debug.Log("FLASHLIGHT_PIPELINE " + (pipeline ? pipeline.name + " mode=" + pipeline.additionalLightsRenderingMode
                            + " limit=" + pipeline.maxAdditionalLightsCount : "none") + " active=" + light.isActiveAndEnabled
                            + " layer=" + light.gameObject.layer + " mask=" + light.cullingMask);
                        if (Physics.Raycast(light.transform.position, light.transform.forward, out var beamHit, light.range,
                            ~(1 << 31), QueryTriggerInteraction.Ignore))
                            Debug.Log("FLASHLIGHT_HIT " + beamHit.collider.name + " distance=" + beamHit.distance);
                        float intensity = light.intensity;
                        Check(intensity > 25 && light.innerSpotAngle < light.spotAngle && light.range >= 25, "Haz potente con centro y bordes suaves");
                        float unlit;
                        try { light.intensity = 0; unlit = Capture(shot, "linterna-haz-apagado.png"); }
                        finally { light.intensity = intensity; }
                        Debug.Log("FLASHLIGHT_LUMINANCE on=" + lit + " off=" + unlit);
                        Check(lit > unlit + .01f, "Iluminación visible y medible sobre el pasillo");
                    }
                    step = 2;
                    deadline = EditorApplication.timeSinceStartup + 14;
                }
                else if (step == 2)
                {
                    Check(!presentation.IsPlaying && Mathf.Abs(presentation.view.fieldOfView - originalFov) < .01f, "Cámara restaurada " + shot);
                    Check(presentation.controls.Select(control => control && control.enabled).SequenceEqual(states), "Controles restaurados " + shot);
                    Check(presentation.overlay.alpha == 0, "Marco retirado " + shot);
                    Check(!presentation.voice.isPlaying, "Voz detenida al finalizar " + shot);
                    Check(!presentation.textAudio.isPlaying, "Señales de texto detenidas al salir " + shot);
                    Check(presentation.titleCue.PlayCount + presentation.captionCue.PlayCount == textCountBefore + 3,
                        "Segunda frase emite una única señal " + shot);
                    Check(!presentation.walkthroughBeam || presentation.walkthroughBeam.enabled == previousBeam,
                        "Luz de recorrido restaurada " + shot);
                    Check(presentation.caption.text == presentation.shots[shot].secondCaption,
                        "Segundo momento narrativo completado " + shot);
                    shot++;
                    step = 0;
                    deadline = EditorApplication.timeSinceStartup + .3;
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                Finish(1);
            }
        }

        private static void VerifyPhoneContact(ObjectMemoryPresentation.Shot item)
        {
            for (int side = 0; side < 2; side++)
            {
                string suffix = side == 0 ? ".L" : ".R";
                var bones = item.hands[side].GetComponentsInChildren<Transform>(true);
                var thumb = new[] { "thumb.01", "thumb.02", "thumb.03", "thumb.03" }
                    .Select((name, i) => bones.Single(bone => bone.name == name + suffix + (i == 3 ? "_end" : ""))).ToArray();
                Vector3 tip = item.model.InverseTransformPoint(thumb[3].position);
                Debug.Log("PHONE_GRIP_PAD " + suffix + " " + tip.ToString("F4"));
                Check(tip.z < -.006f && tip.z > -.04f && tip.x * (side == 0 ? -1 : 1) > .015f,
                    "Pulgar apoyado en el borde frontal " + suffix);
                bool intersects = false;
                for (int segment = 0; segment < 3; segment++)
                    for (int sample = 0; sample <= 12; sample++)
                    {
                        Vector3 point = item.model.InverseTransformPoint(Vector3.Lerp(thumb[segment].position,
                            thumb[segment + 1].position, sample / 12f));
                        intersects |= Mathf.Abs(point.x) < .039f && Mathf.Abs(point.y) < .079f
                            && point.z > -.005f && point.z < .0045f;
                    }
                Check(!intersects, "Cadena del pulgar rodea la carcasa sin atravesarla " + suffix);
                Check(new[] { "f_index", "f_middle", "f_ring", "f_pinky" }.All(name =>
                    item.model.InverseTransformPoint(bones.Single(bone => bone.name == name + ".03" + suffix + "_end").position).z > .0045f),
                    "Cuatro dedos recogidos detrás del teléfono " + suffix);
            }
        }

        private static float Capture(int index, string fileName = null)
        {
            var camera = presentation.view;
            var canvas = presentation.overlay.GetComponent<Canvas>();
            var previousMode = canvas.renderMode;
            var previousCamera = canvas.worldCamera;
            float previousDistance = canvas.planeDistance;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = .31f;
            var previous = camera.targetTexture;
            var active = RenderTexture.active;
            var render = new RenderTexture(1280, 720, 24);
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = render;
                camera.Render();
                RenderTexture.active = render;
                image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                image.Apply();
                string directory = Path.GetFullPath("Builds/Verification/" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
                Directory.CreateDirectory(directory);
                File.WriteAllBytes(Path.Combine(directory, fileName ?? ("objeto-" + index + ".png")), image.EncodeToPNG());
                var pixels = image.GetPixels32();
                double brightness = 0; int count = 0;
                for (int y = 140; y < 410; y++)
                    for (int x = 280; x < 760; x++)
                    {
                        var pixel = pixels[y * 1280 + x];
                        brightness += (.2126 * pixel.r + .7152 * pixel.g + .0722 * pixel.b) / 255;
                        count++;
                    }
                return (float)(brightness / count);
            }
            finally
            {
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                canvas.planeDistance = previousDistance;
                camera.targetTexture = previous;
                RenderTexture.active = active;
                Object.DestroyImmediate(image);
                Object.DestroyImmediate(render);
            }
        }

        private static void Finish(int code)
        {
            EditorApplication.update -= Tick;
            if (presentation) presentation.StopPresentation();
            EditorApplication.Exit(code);
        }
    }
}
