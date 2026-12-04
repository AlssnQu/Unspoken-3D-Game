using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    public static class CreatureDelivery
    {
        public const string Folder = "Assets/Marco/Creature";
        public const string PrefabPath = Folder + "/Unspoken_Effigy.prefab";
        public const string ScenePath = "Assets/Scenes/Example.unity";

        public static void IntegrateAndReview() { Integrate(); CreaturePlayReview.Run(); }

        [MenuItem("Marco/Criatura/Integrar figura de piedra")]
        public static void Integrate()
        {
            AssetDatabase.Refresh();
            string modelPath = Folder + "/Unspoken_Effigy.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            if (importer == null) throw new InvalidOperationException("Falta Unspoken_Effigy.fbx");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importCameras = false; importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.optimizeGameObjects = false;
            importer.SaveAndReimport();
            var settings = importer.defaultClipAnimations;
            foreach (var clip in settings)
            {
                clip.loopTime = true; clip.loopPose = true;
                clip.lockRootRotation = true; clip.lockRootHeightY = true; clip.lockRootPositionXZ = true;
                Debug.Log("EFFIGY_TAKE " + clip.name + " " + clip.firstFrame + ".." + clip.lastFrame);
            }
            importer.clipAnimations = settings; importer.SaveAndReimport();
            var clips = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).ToArray();
            var idle = clips.FirstOrDefault(c => c.name.Contains("Idle"));
            var walk = clips.FirstOrDefault(c => c.name.Contains("Walk"));
            foreach (var clip in clips)
            {
                var bindings = AnimationUtility.GetCurveBindings(clip);
                Debug.Log("EFFIGY_CURVES " + clip.name + " count=" + bindings.Length + " paths=" + string.Join(";", bindings.Take(12).Select(b => b.path + ":" + b.propertyName)));
            }
            Check(idle && walk, "FBX contiene reposo y marcha");
            string normalPath = Folder + "/Effigy_Normal.png";
            var ti = (TextureImporter)AssetImporter.GetAtPath(normalPath);
            ti.textureType = TextureImporterType.NormalMap; ti.maxTextureSize = 2048; ti.SaveAndReimport();
            var albedoImporter = (TextureImporter)AssetImporter.GetAtPath(Folder + "/Effigy_Albedo.png");
            albedoImporter.maxTextureSize = 2048; albedoImporter.sRGBTexture = true; albedoImporter.SaveAndReimport();
            string materialPath = Folder + "/WeatheredLimestone.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, materialPath); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Effigy_Albedo.png"));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            mat.SetFloat("_BumpScale", .85f); mat.SetFloat("_Smoothness", .12f); mat.SetFloat("_Metallic", 0);
            mat.EnableKeyword("_NORMALMAP"); EditorUtility.SetDirty(mat);
            string controllerPath = Folder + "/EffigyMotion.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (!controller)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                controller.AddParameter("Walking", AnimatorControllerParameterType.Bool);
                controller.AddParameter("PlaybackRate", AnimatorControllerParameterType.Float);
                var machine = controller.layers[0].stateMachine;
                var rest = machine.AddState("Reposo"); rest.motion = idle;
                var move = machine.AddState("Marcha"); move.motion = walk;
                move.speedParameter = "PlaybackRate"; move.speedParameterActive = true;
                machine.defaultState = rest;
                var go = rest.AddTransition(move); go.hasExitTime = false; go.duration = .16f;
                go.AddCondition(AnimatorConditionMode.If, 0, "Walking");
                var stop = move.AddTransition(rest); stop.hasExitTime = false; stop.duration = .22f;
                stop.AddCondition(AnimatorConditionMode.IfNot, 0, "Walking");
            }
            var holder = new GameObject("Criatura de piedra · visual");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
            model.transform.SetParent(holder.transform, false);
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = mat;
            var animator = model.GetComponent<Animator>();
            if (!animator) animator = model.AddComponent<Animator>();
            animator.avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
            animator.runtimeAnimatorController = controller; animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            Check(skin && skin.sharedMesh && skin.bones.Length >= 10, "Malla deformable y esqueleto completo");
            Check(skin.bounds.size.y > 1.9f && skin.bounds.size.y < 2.3f, "Altura real en metros: " + skin.bounds.size.y);
            skin.updateWhenOffscreen = true;
            var motion = holder.AddComponent<CreatureVisualMotion>(); motion.animator = animator;
            PrefabUtility.SaveAsPrefabAsset(holder, PrefabPath); Object.DestroyImmediate(holder);
            EditorSceneManager.OpenScene(ScenePath);
            var ai = Object.FindFirstObjectByType<CriaturaIA>();
            Check(ai && ai.GetComponent<CapsuleCollider>(), "IA del equipo y colisión conservadas");
            // Idempotent: only replace our own visual child. Team IDs and patrol nodes stay intact.
            foreach (var old in ai.GetComponentsInChildren<CreatureVisualMotion>(true)) Object.DestroyImmediate(old.gameObject);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), ai.transform);
            var capsule = ai.GetComponent<CapsuleCollider>();
            visual.transform.localPosition = new Vector3(0, capsule.center.y - capsule.height * .5f, 0);
            var integratedMotion = visual.GetComponent<CreatureVisualMotion>();
            integratedMotion.movementRoot = ai.transform;
            integratedMotion.spatialAnchors = Object.FindObjectsByType<SpatialSoundEmitter>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(e => e.clips != null && e.clips.Any(c => c && c.name.StartsWith("creature_"))).Select(e => e.transform).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(integratedMotion);
            var placeholder = ai.GetComponent<MeshRenderer>(); if (placeholder) placeholder.enabled = false;
            EditorSceneManager.MarkSceneDirty(ai.gameObject.scene);
            EditorSceneManager.SaveOpenScenes(); AssetDatabase.SaveAssets();
            Verify();
        }

        public static void Verify()
        {
            var ai = Object.FindFirstObjectByType<CriaturaIA>();
            Check(ai && ai.puntosRecorrido.Length == 2 && ai.puntosRecorrido.All(t => t), "Dos puntos de patrulla originales");
            var guilt = Object.FindFirstObjectByType<NivelCulpa>();
            Check(guilt && guilt.criatura == ai && guilt.sonidoTormento, "Culpa y tormento siguen vinculados al mismo actor");
            var visuals = ai.GetComponentsInChildren<CreatureVisualMotion>(true);
            Check(visuals.Length == 1 && visuals[0].movementRoot == ai.transform, "Un solo visual vinculado a la IA");
            Check(!ai.GetComponent<MeshRenderer>().enabled && ai.GetComponent<CapsuleCollider>().enabled, "Cápsula oculta conserva colisión");
            var skin = visuals[0].GetComponentInChildren<SkinnedMeshRenderer>();
            Check(skin.sharedMesh.uv.Length == skin.sharedMesh.vertexCount, "UV de toda la malla");
            Check(skin.sharedMaterial.shader.name == "Universal Render Pipeline/Lit" && skin.sharedMaterial.GetTexture("_BumpMap"), "Material URP con mapa normal portátil");
            Check(!visuals[0].animator.applyRootMotion, "Animación no mueve ni reemplaza la IA");
            Check(visuals[0].spatialAnchors.Length == 2 && visuals[0].spatialAnchors.All(t => t), "Respiración y roce existentes siguen a la criatura");
            int missing = ai.GetComponentsInChildren<Transform>(true).Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            Check(missing == 0, "Criatura sin scripts ausentes");
            string[] dependencies = AssetDatabase.GetDependencies(PrefabPath, true);
            Check(!dependencies.Any(p => p.EndsWith(".blend")), "Compañeros no necesitan Blender");
            Debug.Log("EFFIGY_INTEGRATION_PASS " + skin.sharedMesh.vertexCount + " vertices, " + (skin.sharedMesh.triangles.Length / 3) + " triangles");
        }

        private static void Check(bool ok, string message)
        { if (!ok) throw new InvalidOperationException(message); Debug.Log("EFFIGY_PASS " + message); }
    }
}
