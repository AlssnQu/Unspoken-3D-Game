using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Timeline;
using Object = UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    public static class MainCinematicsDelivery
    {
        public static void IntegrateAndVerify()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");
            var player = Object.FindFirstObjectByType<JugadorMovimiento>();
            var phone = Object.FindFirstObjectByType<TelefonoTrigger>();
            var camera = player.GetComponentInChildren<Camera>();
            Vector3 position = player.transform.position, scale = player.transform.localScale;
            Quaternion rotation = player.transform.rotation;
            Vector3 phonePosition = phone.transform.position;
            float fov = camera.fieldOfView;
            var old = Object.FindFirstObjectByType<ObjectMemoryPresentation>();
            var director = Object.FindFirstObjectByType<FlashbackTelefono>().directorRecuerdo;
            var original = old && old.originalPhoneTimeline ? old.originalPhoneTimeline : director.playableAsset;
            var originalPath = AssetDatabase.GetAssetPath(original);
            var originalHash = AssetDatabase.GetAssetDependencyHash(originalPath);
            ObjectCinematicsSetup.IntegrateMain();
            ObjectCinematicsSetup.IntegrateMain();
            player = Object.FindFirstObjectByType<JugadorMovimiento>();
            phone = Object.FindFirstObjectByType<TelefonoTrigger>();
            camera = player.GetComponentInChildren<Camera>();
            var presentation = Object.FindFirstObjectByType<ObjectMemoryPresentation>();
            Check(Object.FindObjectsByType<ObjectMemoryPresentation>(FindObjectsSortMode.None).Length == 1, "Integración repetible sin duplicados");
            Check(!GameObject.Find("Corredor de revisión inspirado en referencias"), "Example conserva el mapa del equipo");
            Check(player.transform.position == position && player.transform.localScale == scale
                && Quaternion.Angle(player.transform.rotation, rotation) < .01f && camera.fieldOfView == fov,
                "Posición, escala, rotación y FOV originales conservados");
            Check(phone.transform.position == phonePosition, "Teléfono del equipo permanece en su ubicación");
            Check(presentation.originalPhoneTimeline == original && AssetDatabase.GetAssetDependencyHash(originalPath) == originalHash,
                "Timeline original sin modificaciones");
            var integrated = presentation.teamPhoneDirector.playableAsset as TimelineAsset;
            Check(integrated && integrated != original && integrated.GetOutputTracks().Count()
                == ((TimelineAsset)original).GetOutputTracks().Count() + 1, "Copia del Timeline conserva pistas y añade diálogo opcional");
            Check(!presentation.previewKeys && presentation.GetComponent<FirstFlashlightCinematic>(), "Sin atajos de laboratorio en el juego; primera F conectada");
            Check(presentation.shots.All(shot => (shot.model.lossyScale - Vector3.one).sqrMagnitude < .0001f),
                "Objetos libres de la escala no uniforme del jugador");
            int missing = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Sum(item => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject));
            Check(missing == 0, "Escena sin scripts faltantes");
            string reportPath = Path.GetFullPath("Builds/Verification/main-cinematics-integration.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllText(reportPath, "Unity " + Application.unityVersion + "\nEscena Example integrada y comprobada.\n");
        }

        private static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            Debug.Log("MAIN_CINEMATICS_PASS " + name);
        }

        [MenuItem("Marco/Cinemáticas/Compilar juego del equipo")]
        public static void BuildGame()
        {
            string output = Path.GetFullPath("Builds/Unspoken-Windows/Unspoken.exe");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                target = BuildTarget.StandaloneWindows64, locationPathName = output, options = BuildOptions.Development });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException("No se pudo compilar el juego integrado.");
            Debug.Log("MAIN_GAME_BUILD_PASS " + output);
        }

        [MenuItem("Marco/Cinemáticas/Probar en Play/Linterna")] public static void Torch() { Preview(0); }
        [MenuItem("Marco/Cinemáticas/Probar en Play/Celular")] public static void Phone() { Preview(1); }
        [MenuItem("Marco/Cinemáticas/Probar en Play/Notas")] public static void Notes() { Preview(2); }
        [MenuItem("Marco/Cinemáticas/Probar en Play/Mochila")] public static void Bag() { Preview(3); }
        private static void Preview(int index)
        {
            if (!Application.isPlaying) { Debug.Log("Activa Play para probar la cinemática."); return; }
            var presentation = Object.FindFirstObjectByType<ObjectMemoryPresentation>();
            if (presentation) presentation.Play(index);
        }
    }
}
