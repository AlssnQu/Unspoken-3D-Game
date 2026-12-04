using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    [InitializeOnLoad]
    public static class CinematicPolishReview
    {
        private const string Pending = "Marco.CinematicPolishReview";
        private static ObjectMemoryPresentation presentation;
        private static double deadline;
        private static int stage, checks, pausedSample;
        private static Vector3 pausedPosition;
        private static float gain;
        private static bool[] controls;

        static CinematicPolishReview()
        {
            EditorApplication.playModeStateChanged += state => {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
                SessionState.EraseBool(Pending);
                stage = checks = 0;
                deadline = EditorApplication.timeSinceStartup + 2;
                EditorApplication.update += Tick;
            };
        }

        public static void Run()
        {
            MainCinematicsDelivery.IntegrateAndVerify();
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }
        public static void RunExistingIntegrated()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");
            SessionState.SetBool(Pending,true);EditorApplication.EnterPlaymode();
        }

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            checks++;
            Debug.Log("CINEMATIC_POLISH_PASS " + message);
        }

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup < deadline) return;
            try
            {
                switch (stage++)
                {
                    case 0:
                        presentation = Object.FindFirstObjectByType<ObjectMemoryPresentation>();
                        controls = presentation.controls.Select(item => item && item.enabled).ToArray();
                        presentation.PlayPhone();
                        Check(presentation.IsPlaying, "Inspección del teléfono iniciada en Example");
                        deadline = EditorApplication.timeSinceStartup + 4.6;
                        break;
                    case 1:
                        Check(presentation.voice.isPlaying, "Referencia de diálogo disponible para comprobar sincronía");
                        var mix = presentation.mix;
                        var channel = mix.channels.Single(item => item.source == presentation.foley);
                        gain = presentation.foley.volume;
                        Check(channel.foregroundInCinematics && Mathf.Abs(gain - channel.authoredVolume * mix.Master * mix.Effects) < .001f,
                            "Foley cercano conserva su ganancia durante el recuerdo");
                        mix.SetReducedImpact(true);
                        Check(Mathf.Abs(presentation.foley.volume - gain * .6f) < .001f, "Mezcla cercana respeta impactos suaves");
                        mix.SetReducedImpact(false);
                        mix.SetEffects(0);
                        Check(presentation.foley.volume == 0 && presentation.textAudio.volume == 0, "Categoría efectos silencia foley y textos");
                        mix.SetEffects(1);
                        Time.timeScale = 0;
                        deadline = EditorApplication.timeSinceStartup + .3;
                        break;
                    case 2:
                        Check(!presentation.voice.isPlaying, "La voz se pausa junto a la imagen");
                        pausedSample = presentation.voice.timeSamples;
                        pausedPosition = presentation.shots[1].model.localPosition;
                        deadline = EditorApplication.timeSinceStartup + .7;
                        break;
                    case 3:
                        Check(presentation.voice.timeSamples == pausedSample, "El audio no avanza durante la pausa");
                        Check(presentation.shots[1].model.localPosition == pausedPosition, "El objeto permanece inmóvil durante la pausa");
                        Time.timeScale = 1;
                        deadline = EditorApplication.timeSinceStartup + .25;
                        break;
                    case 4:
                        Check(presentation.voice.isPlaying && presentation.voice.timeSamples > pausedSample, "Audio reanudado desde su posición");
                        Time.timeScale = 0;
                        deadline = EditorApplication.timeSinceStartup + .2;
                        break;
                    case 5:
                        presentation.StopPresentation();
                        Check(!presentation.IsPlaying && !presentation.voice.isPlaying && !presentation.foley.isPlaying && !presentation.textAudio.isPlaying,
                            "Cancelar en pausa detiene todas las fuentes propias");
                        Check(presentation.controls.Select((item, i) => !item || item.enabled == controls[i]).All(value => value), "Cancelar restaura controles previos");
                        presentation.PlayBackpack();
                        Check(!presentation.IsPlaying, "No inicia una inspección mientras el juego está pausado");
                        Time.timeScale = 1;
                        presentation.PlayBackpack();
                        Check(presentation.IsPlaying && presentation.shots[3].release, "Mochila reiniciable con foley de cierre");
                        presentation.StopPresentation();
                        deadline = EditorApplication.timeSinceStartup + .3;
                        break;
                    default:
                        Check(!presentation.voice.isPlaying, "La voz cancelada no reaparece al reanudar");
                        Finish(0, checks + " comprobaciones aprobadas");
                        break;
                }
            }
            catch (Exception exception) { Debug.LogException(exception); Finish(1, exception.ToString()); }
        }

        private static void Finish(int code, string result)
        {
            Time.timeScale = 1;
            if (presentation) presentation.StopPresentation();
            EditorApplication.update -= Tick;
            Directory.CreateDirectory("Builds/Verification");
            File.WriteAllText("Builds/Verification/cinematic-polish.txt", result);
            Debug.Log("CINEMATIC_POLISH_RESULT " + result);
            EditorApplication.Exit(code);
        }
    }
}
