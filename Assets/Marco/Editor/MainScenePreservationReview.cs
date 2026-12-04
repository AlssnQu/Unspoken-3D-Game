using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    public static class MainScenePreservationReview
    {
        private sealed class Snapshot
        {
            public string name;
            public bool active, isUi, creature;
            public Vector3 position, scale;
            public Quaternion rotation;
            public Mesh mesh;
        }
        private static string Key(GameObject obj)
        {
            var id = GlobalObjectId.GetGlobalObjectIdSlow(obj);
            return id.targetPrefabId + ":" + id.targetObjectId;
        }
        private static IEnumerable<Transform> Transforms()
        {
            return UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true));
        }
        public static void Run()
        {
            Compare(false);
        }
        public static void RunTeamContent()
        {
            Compare(true);
        }
        public static void RunEncounterContent(){Compare(true,true);}
        private static void Compare(bool excludePresentation,bool allowCreaturePlacement=false)
        {
            const string baseline = "Assets/Marco/Scenes/TeamBaselineValidation.unity";
            AssetDatabase.ImportAsset(baseline, ImportAssetOptions.ForceSynchronousImport);
            EditorSceneManager.OpenScene(baseline);
            var snapshots = new Dictionary<string, Snapshot>();
            foreach (var item in Transforms())
            {
                if (excludePresentation && item.GetComponentInParent<ObjectMemoryPresentation>()) continue;
                snapshots.Add(Key(item.gameObject), new Snapshot { name = item.name, active = item.gameObject.activeSelf,
                    isUi = item is RectTransform, creature=item.GetComponentInParent<CriaturaIA>(), position = item.position, scale = item.lossyScale, rotation = item.rotation,
                    mesh = item.GetComponent<MeshFilter>() ? item.GetComponent<MeshFilter>().sharedMesh : null });
            }
            EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");
            var current = Transforms().ToDictionary(item => Key(item.gameObject));
            var errors = new List<string>();
            foreach (var pair in snapshots)
            {
                if (!current.TryGetValue(pair.Key, out var item)) { errors.Add("Falta " + pair.Value.name); continue; }
                var old = pair.Value;
                if (item.name != old.name || item.gameObject.activeSelf != old.active) errors.Add("Nombre/estado " + old.name);
                if (!old.isUi && !(allowCreaturePlacement && old.creature) && ((item.position - old.position).sqrMagnitude > .00001f
                    || (item.lossyScale - old.scale).sqrMagnitude > .00001f || Quaternion.Angle(item.rotation,old.rotation) > .02f))
                    errors.Add("Transformación " + old.name);
                if (old.mesh && (!item.GetComponent<MeshFilter>() || item.GetComponent<MeshFilter>().sharedMesh != old.mesh))
                    errors.Add("Malla " + old.name);
            }
            if (errors.Count > 0) throw new InvalidOperationException(string.Join("; ",errors.Take(15)));
            Debug.Log("TEAM_SCENE_PRESERVED " + snapshots.Count + " objetos originales conservados; "
                + (current.Count - snapshots.Count) + " objetos añadidos para cinemáticas.");
        }
    }
}
