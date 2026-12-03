using System.Linq;
using UnityEditor;
using UnityEngine;
namespace LoQueCallaste.Editor
{
    public static class ReferenceAssetInspect
    {
        public static void Run()
        {
            AssetDatabase.Refresh();
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Marco/Cinematics/Hands/FPS ARMS RIG 1.fbx");
            foreach (var bone in asset.GetComponentsInChildren<Transform>(true))
                Debug.Log($"HAND_BONE {bone.name} local={bone.localPosition:F3} rotation={bone.localEulerAngles:F1}");
            foreach (var mesh in asset.GetComponentsInChildren<SkinnedMeshRenderer>())
                Debug.Log($"HAND_MESH {mesh.name} bounds={mesh.localBounds} bones={mesh.bones.Length} materials={mesh.sharedMaterials.Length}");
        }
    }
}
