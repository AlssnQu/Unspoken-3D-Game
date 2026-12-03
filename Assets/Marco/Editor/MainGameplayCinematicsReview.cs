using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    [InitializeOnLoad]
    public static class MainGameplayCinematicsReview
    {
        private const string Pending = "Marco.MainGameplayReview";
        private static ObjectMemoryPresentation presentation;
        private static double deadline;
        private static int stage, checks;
        private static bool originalLight;
        static MainGameplayCinematicsReview()
        {
            EditorApplication.playModeStateChanged += state => {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
                SessionState.EraseBool(Pending); deadline = EditorApplication.timeSinceStartup + 2;
                EditorApplication.update += Tick;
            };
        }
        public static void Run()
        {
            VerifyAssets();
            EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");
            SessionState.SetBool(Pending, true); EditorApplication.EnterPlaymode();
        }
        private static void VerifyAssets()
        {
            string root = Directory.GetParent(Application.dataPath).FullName;
            var paths = AssetDatabase.GetDependencies(new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Example.unity",
                "Assets/Scenes/SampleScene.unity", "Assets/Marco/Scenes/ObjectCinematicsReview.unity",
                "Assets/Marco/Scenes/PhoneCinematicsReview.unity" }, true)
                .Where(path => path.StartsWith("Assets/") && !AssetDatabase.IsValidFolder(path)).Distinct().OrderBy(path => path).ToArray();
            var errors = new List<string>();
            var pattern = new Regex(@"\bguid:\s*([0-9a-f]{32})", RegexOptions.IgnoreCase);
            foreach (string path in paths)
            {
                string file = Path.Combine(root,path);
                if (!File.Exists(file) || !File.Exists(file + ".meta")) { errors.Add("Archivo o meta: " + path); continue; }
                string extension = Path.GetExtension(path);
                if (!new[] { ".unity", ".asset", ".mat", ".prefab", ".playable" }.Contains(extension)) continue;
                using (var reader = new StreamReader(file))
                    if (!(reader.ReadLine() ?? "").StartsWith("%YAML")) continue;
                foreach (Match match in pattern.Matches(File.ReadAllText(file)))
                {
                    string guid = match.Groups[1].Value;
                    if (!guid.StartsWith("0000000000000000") && string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid)))
                        errors.Add("GUID sin resolver " + guid + " en " + path);
                }
            }
            if (errors.Count > 0) throw new InvalidOperationException(string.Join("; ",errors.Distinct().Take(12)));
            string output = Path.Combine(root,"Builds/Verification"); Directory.CreateDirectory(output);
            File.WriteAllLines(Path.Combine(output,"delivery-dependencies.txt"), paths);
            Debug.Log("DELIVERY_ASSETS_PASS " + paths.Length + " dependencias con metadatos y GUID comprobados.");
        }
        private static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            checks++; Debug.Log("MAIN_GAMEPLAY_PASS " + name);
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
                        Check(presentation && presentation.playerFlashlight && presentation.GetComponent<FirstFlashlightCinematic>(), "Juego integrado con disparador de primera linterna");
                        Check(!presentation.previewKeys, "Sin teclas de laboratorio en Example");
                        originalLight = presentation.playerFlashlight.enabled;
                        presentation.playerFlashlight.enabled = true;
                        deadline = EditorApplication.timeSinceStartup + .35;
                        break;
                    case 1:
                        Check(presentation.IsPlaying && presentation.CurrentShot == 0, "Primera activación inicia la cinemática");
                        Check(!presentation.controls[0].enabled, "Movimiento bloqueado durante la presentación");
                        presentation.StopPresentation();
                        Check(presentation.controls[0].enabled && presentation.playerFlashlight.enabled, "Se restauran control y linterna encendida");
                        presentation.playerFlashlight.enabled = false;
                        deadline = EditorApplication.timeSinceStartup + .2;
                        break;
                    case 2:
                        presentation.playerFlashlight.enabled = true;
                        deadline = EditorApplication.timeSinceStartup + .35;
                        break;
                    case 3:
                        Check(!presentation.IsPlaying, "Los siguientes encendidos no repiten la cinemática");
                        for (int index = 2; index <= 3; index++)
                        {
                            var prop = new GameObject("Prueba de contrato de interacción").AddComponent<CinematicPropTrigger>();
                            prop.presentation = presentation; prop.shotIndex = index;
                            prop.SendMessage("Interactuar", SendMessageOptions.RequireReceiver);
                            Check(presentation.IsPlaying && presentation.CurrentShot == index, "Contrato Interactuar inicia objeto " + index);
                            presentation.StopPresentation(); Object.Destroy(prop.gameObject);
                        }
                        presentation.playerFlashlight.enabled = originalLight;
                        string path = Path.GetFullPath("Builds/Verification/main-gameplay-result.txt");
                        Directory.CreateDirectory(Path.GetDirectoryName(path));
                        File.WriteAllText(path, "PASS\nUnity " + Application.unityVersion + "\nComprobaciones: " + checks + "\n");
                        Finish(0);
                        break;
                }
            }
            catch (Exception error) { Debug.LogException(error); Finish(1); }
        }
        private static void Finish(int code)
        {
            EditorApplication.update -= Tick;
            if (presentation) presentation.StopPresentation();
            EditorApplication.Exit(code);
        }
    }
}
