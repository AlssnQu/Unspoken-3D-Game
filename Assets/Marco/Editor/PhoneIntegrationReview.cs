using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    [InitializeOnLoad]
    public static class PhoneIntegrationReview
    {
        private const string Pending = "Marco.PhoneIntegrationReview";
        private static double deadline;
        private static int phase;
        private static TelefonoTrigger phone;
        private static JugadorMovimiento player;
        private static ObjectMemoryPresentation presentation;
        private static PlayableDirector director;
        private static MemoryAudioLink memory;

        static PhoneIntegrationReview()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
                SessionState.EraseBool(Pending);
                deadline = EditorApplication.timeSinceStartup + 1;
                EditorApplication.update += Tick;
            };
        }

        public static void Run()
        {
            ObjectCinematicsSetup.BuildPhoneReview();
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        public static void RunIntegrated()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");
            if (!Object.FindFirstObjectByType<ObjectMemoryPresentation>())
                throw new InvalidOperationException("Example no contiene la integración de cinemáticas.");
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        private static void Check(bool value, string label)
        {
            if (!value) throw new InvalidOperationException(label);
            Debug.Log("PHONE_INTEGRATION_PASS " + label);
        }

        private static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup < deadline) return;
                switch (phase++)
                {
                    case 0:
                        phone = Object.FindFirstObjectByType<TelefonoTrigger>();
                        player = Object.FindFirstObjectByType<JugadorMovimiento>();
                        presentation = Object.FindFirstObjectByType<ObjectMemoryPresentation>();
                        director = presentation.teamPhoneDirector;
                        memory = director.GetComponent<MemoryAudioLink>();
                        Check(phone && player && director && memory, "Componentes reales del equipo conectados");
                        Check(!presentation.reviewVoicesEnabled && presentation.voice.mute,
                            "Introducción usa efectos y subtítulos sin narración robótica audible");
                        phone.SendMessage("Interactuar", SendMessageOptions.RequireReceiver);
                        deadline = EditorApplication.timeSinceStartup + 1;
                        break;
                    case 1:
                        Check(presentation.IsPlaying && presentation.CurrentShot == 1, "Trigger inicia inspección visual");
                        Check(!player.enabled, "Jugador permanece bloqueado durante inspección");
                        Check(director.state != PlayState.Playing, "Timeline espera la inspección");
                        Check(!memory.fade || memory.fade.alpha < .05f, "El fundido no tapa el objeto durante la introducción");
                        phone.SendMessage("Interactuar", SendMessageOptions.RequireReceiver);
                        deadline = EditorApplication.timeSinceStartup + presentation.shots[1].duration + .8;
                        break;
                    case 2:
                        Check(!presentation.IsPlaying, "La inspección entrega el control a Timeline");
                        Check(director.state == PlayState.Playing, "Evento original de Daya reproduce el recuerdo");
                        Check(!player.enabled, "Jugador sigue bloqueado durante el recuerdo");
                        Check(memory.fade && memory.fade.alpha > .95f, "Fundido del equipo activo en el recuerdo");
                        var subtitles = Object.FindFirstObjectByType<PhoneDialogueSubtitles>();
                        Check(subtitles && subtitles.group.alpha > .9f, "Diálogo y subtítulos visibles durante el fundido");
                        Check(subtitles.subtitle.text.Contains("ESTUDIANTE"), "Subtítulo del estudiante sincronizado");
                        Check(subtitles.subtitle.GetComponent<TextRevealAudio>().PlayCount == 1,
                            "El texto del estudiante emite una sola señal sonora");
                        Check(GameObject.Find("Voces de la llamada · revisión").GetComponent<AudioSource>().isPlaying,
                            "Pista de diálogo enlazada y reproduciéndose");
                        Check(presentation.phoneDialogue && presentation.phoneDialogue.mute,
                            "Diálogo sintético opcional conserva sincronización sin ser audible");
                        deadline = EditorApplication.timeSinceStartup + subtitles.teacherAt - director.time + .5;
                        break;
                    case 3:
                        var teacher = Object.FindFirstObjectByType<PhoneDialogueSubtitles>();
                        Check(teacher.subtitle.text.Contains("PROFESOR"), "Respuesta del profesor sincronizada");
                        Check(teacher.subtitle.GetComponent<TextRevealAudio>().PlayCount == 2,
                            "La respuesta emite una nueva señal sin repetición");
                        deadline = EditorApplication.timeSinceStartup + director.duration - director.time + 1.5;
                        break;
                    default:
                        Check(!phone, "Flujo original retira el teléfono al terminar");
                        Check(player.enabled, "Flujo original devuelve movimiento");
                        Check(!presentation.IsPlaying && presentation.overlay.alpha == 0, "Presentación visual limpia al salir");
                        Check(memory.fade.alpha < .05f, "Fundido vuelve al juego");
                        Finish(0);
                        break;
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                Finish(1);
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



