using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    public static class ReferenceHandsBuilder
    {
        public static CinematicHandPose Create(Transform parent, string name, Vector3 position, int side, Material sleeve)
        {
            var host = new GameObject(name).transform;
            host.SetParent(parent, false);
            host.localPosition = position;
            host.localRotation = Quaternion.Euler(-8, -side * 62, -side * 12);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Marco/Cinematics/Hands/FPS ARMS RIG 1.fbx");
            var rig = Object.Instantiate(asset, host);
            rig.name = "Brazos articulados CC0";
            var animator = rig.GetComponent<Animator>();
            if (animator) Object.DestroyImmediate(animator);
            string suffix = side < 0 ? ".L" : ".R";
            var bones = rig.GetComponentsInChildren<Transform>(true);
            var wrist = bones.Single(bone => bone.name == "hand" + suffix);
            var tip = bones.Single(bone => bone.name == "f_middle.03" + suffix + "_end");
            var index = bones.Single(bone => bone.name == "f_index.01" + suffix);
            var pinky = bones.Single(bone => bone.name == "f_pinky.01" + suffix);
            float scale = .17f / Vector3.Distance(wrist.position, tip.position);
            rig.transform.localScale *= scale;
            Vector3 up = (tip.position - wrist.position).normalized;
            Vector3 across = (index.position - pinky.position).normalized;
            Vector3 normal = Vector3.Cross(across, up).normalized;
            rig.transform.rotation = host.rotation * Quaternion.LookRotation(side < 0 ? Vector3.forward : Vector3.back, Vector3.up)
                * Quaternion.Inverse(Quaternion.LookRotation(normal, up)) * rig.transform.rotation;
            rig.transform.position += host.position - wrist.position;
            var skin = AssetDatabase.LoadAssetAtPath<Material>("Assets/Marco/Cinematics/Hands/Piel.mat");
            if (!skin)
            {
                skin = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                skin.color = Color.white;
                skin.SetFloat("_Smoothness", .28f);
                skin.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Marco/Cinematics/Hands/new_diff.png"));
                AssetDatabase.CreateAsset(skin, "Assets/Marco/Cinematics/Hands/Piel.mat");
            }
            skin.color = new Color(.9f, .83f, .76f);
            skin.shader = Shader.Find("Unspoken/FirstPersonSurface");
            skin.SetFloat("_Sheen", .012f);
            skin.SetFloat("_Smoothness", .12f);
            skin.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            skin.SetFloat("_EnvironmentReflections", 0);
            EditorUtility.SetDirty(skin);
            foreach (var renderer in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                string meshPath = "Assets/Marco/Cinematics/Hands/Mano" + (side < 0 ? "Izquierda" : "Derecha") + ".asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                var previousMesh = mesh;
                {
                    mesh = Object.Instantiate(renderer.sharedMesh);
                    var weights = mesh.boneWeights;
                    bool[] keep = weights.Select(weight =>
                    {
                        string bone = renderer.bones[weight.boneIndex0].name;
                        return bone.EndsWith(suffix) && (bone.StartsWith("hand") || bone.StartsWith("palm")
                            || bone.StartsWith("f_") || bone.StartsWith("thumb"));
                    }).ToArray();
                    var triangles = new List<int>();
                    int[] original = mesh.triangles;
                    for (int i = 0; i < original.Length; i += 3)
                        if (keep[original[i]] && keep[original[i + 1]] && keep[original[i + 2]])
                            triangles.AddRange(new[] { original[i], original[i + 1], original[i + 2] });
                    mesh.triangles = triangles.ToArray();
                    if (triangles.Count < 300) throw new InvalidOperationException("La malla de mano no contiene geometría suficiente: " + suffix);
                    if (previousMesh)
                    {
                        EditorUtility.CopySerialized(mesh, previousMesh);
                        Object.DestroyImmediate(mesh);
                        mesh = previousMesh;
                    }
                    else AssetDatabase.CreateAsset(mesh, meshPath);
                }
                renderer.sharedMesh = mesh;
                renderer.sharedMaterial = skin;
                renderer.updateWhenOffscreen = true;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            CreateSleeve(host, sleeve);
            var pose = host.gameObject.AddComponent<CinematicHandPose>();
            pose.fingerJoints = bones.Where(bone => bone.name.StartsWith("f_") && bone.name.EndsWith(suffix)
                && (bone.name.Contains(".01.") || bone.name.Contains(".02."))).ToArray();
            pose.preserveRestPose = true;
            Vector3 palmDirection = host.TransformDirection(Vector3.forward);
            pose.curlAxes = pose.fingerJoints.Select(joint => joint.InverseTransformDirection(
                Vector3.Cross(joint.up, palmDirection).normalized)).ToArray();
            pose.openAngle = 4;
            pose.closedAngle = 46;
            return pose;
        }

        private static void CreateSleeve(Transform host, Material material)
        {
            const int sides = 20;
            float[] heights = { .026f, .002f, -.025f, -.055f, -.10f, -.18f, -.35f, -.70f };
            float[] radii = { .035f, .036f, .034f, .039f, .038f, .046f, .049f, .06f };
            var vertices = new Vector3[sides * heights.Length];
            var uv = new Vector2[vertices.Length];
            var indices = new List<int>();
            for (int ring = 0; ring < heights.Length; ring++)
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * Mathf.PI * 2 / sides;
                    float radius = radii[ring] * (1 + .025f * Mathf.Sin(i * 3 + ring * 2));
                    int vertex = ring * sides + i;
                    vertices[vertex] = new Vector3(Mathf.Cos(angle) * radius,
                        heights[ring], Mathf.Sin(angle) * radius * .85f + .01f + heights[ring] * .12f);
                    uv[vertex] = new Vector2(i / (float)sides, ring * .6f);
                    if (ring == heights.Length - 1) continue;
                    int next = ring * sides + (i + 1) % sides;
                    indices.AddRange(new[] { vertex, next, vertex + sides, next, next + sides, vertex + sides });
                }
            var mesh = new Mesh { name = "Manga cónica" };
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = indices.ToArray(); mesh.RecalculateNormals();
            string path = "Assets/Marco/Cinematics/Hands/Manga.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); mesh = existing; }
            else AssetDatabase.CreateAsset(mesh, path);
            var sleeveObject = new GameObject("Manga de tela", typeof(MeshFilter), typeof(MeshRenderer));
            sleeveObject.transform.SetParent(host, false);
            sleeveObject.GetComponent<MeshFilter>().sharedMesh = mesh;
            sleeveObject.GetComponent<Renderer>().sharedMaterial = material;
            sleeveObject.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public static void AuthorGrip(CinematicHandPose pose, int side, Vector3[] targets)
        {
            string suffix = side < 0 ? ".L" : ".R";
            var bones = pose.GetComponentsInChildren<Transform>(true);
            string[] fingers = { "f_index", "f_middle", "f_ring", "f_pinky", "thumb" };
            var joints = new List<Transform>();
            var originals = new Dictionary<Transform, Quaternion>();
            foreach (string finger in fingers)
                for (int part = 1; part <= 3; part++)
                {
                    var joint = bones.Single(bone => bone.name == finger + ".0" + part + suffix);
                    joints.Add(joint); originals[joint] = joint.localRotation;
                }
            pose.SetGrip(1);
            // Solve and bake an object-specific rest-to-contact pose in the editor.
            // The player interpolates these authored rotations; no runtime solver is required.
            for (int digit = 0; digit < fingers.Length; digit++)
            {
                var tip = bones.Single(bone => bone.name == fingers[digit] + ".03" + suffix + "_end");
                Vector3 target = pose.transform.parent.TransformPoint(targets[digit]);
                for (int iteration = 0; iteration < 22; iteration++)
                    for (int part = 2; part >= 0; part--)
                    {
                        var joint = joints[digit * 3 + part];
                        Vector3 from = tip.position - joint.position, to = target - joint.position;
                        if (from.sqrMagnitude < .0000001f || to.sqrMagnitude < .0000001f) continue;
                        Quaternion correction = Quaternion.FromToRotation(from, to);
                        joint.rotation = Quaternion.RotateTowards(Quaternion.identity, correction, 7) * joint.rotation;
                        joint.localRotation = Quaternion.RotateTowards(originals[joint], joint.localRotation,
                            part == 1 ? 100 : 80);
                    }
            }
            pose.poseJoints = joints.ToArray();
            pose.closedPose = joints.Select(joint => joint.localRotation).ToArray();
            foreach (var joint in joints) joint.localRotation = originals[joint];
        }

        public static void AuthorTouchPose(CinematicHandPose pose)
        {
            var joints = pose.GetComponentsInChildren<Transform>(true).Where(bone =>
                (bone.name.StartsWith("f_") || bone.name.StartsWith("thumb")) && bone.name.EndsWith(".R")
                && (bone.name.Contains(".01.") || bone.name.Contains(".02.") || bone.name.Contains(".03."))).ToArray();
            pose.poseJoints = joints;
            pose.closedPose = joints.Select(joint =>
            {
                bool index = joint.name.StartsWith("f_index");
                bool thumb = joint.name.StartsWith("thumb");
                float angle = thumb ? 12 : index ? 8 : joint.name.Contains(".02.") ? 82 : 52;
                Vector3 axis = joint.InverseTransformDirection(Vector3.Cross(joint.up,
                    pose.transform.TransformDirection(Vector3.forward)).normalized);
                return joint.localRotation * Quaternion.AngleAxis(angle, axis);
            }).ToArray();
        }

        public static void AuthorPhoneHold(CinematicHandPose pose, int side)
        {
            string suffix = side < 0 ? ".L" : ".R";
            var joints = pose.GetComponentsInChildren<Transform>(true).Where(bone =>
                (bone.name.StartsWith("f_") || bone.name.StartsWith("thumb")) && bone.name.EndsWith(suffix)
                && (bone.name.Contains(".01.") || bone.name.Contains(".02.") || bone.name.Contains(".03."))).ToArray();
            pose.poseJoints = joints;
            // Keep the artist's original thumb opposition and flex only the anatomical
            // local X axis of the finger chains. No positional IK or lateral twisting.
            pose.closedPose = joints.Select(joint =>
            {
                float angle = joint.name.StartsWith("thumb") ? 0
                    : joint.name.Contains(".01.") ? 25 : joint.name.Contains(".02.") ? 65 : 25;
                return joint.localRotation * Quaternion.AngleAxis(angle, Vector3.right);
            }).ToArray();
        }

        public static void AuthorPhoneWrap(CinematicHandPose pose, int side)
        {
            AuthorPhoneHold(pose, side);
            var originals = pose.poseJoints.Select(joint => joint.localRotation).ToArray();
            for (int i = 0; i < pose.poseJoints.Length; i++)
            {
                var joint = pose.poseJoints[i];
                float angle = joint.name.StartsWith("thumb") ? 0
                    : joint.name.Contains(".01.") ? 55 : joint.name.Contains(".02.") ? 65 : 20;
                joint.localRotation = originals[i] * Quaternion.AngleAxis(angle, Vector3.right);
            }
            // Route the thumb around the outside edge before its pad crosses the front.
            // Bone lengths and authored twist remain intact; no positional IK is used.
            string suffix = side < 0 ? ".L" : ".R";
            var bones = pose.GetComponentsInChildren<Transform>(true);
            var thumb = new[] {
                bones.Single(bone => bone.name == "thumb.01" + suffix),
                bones.Single(bone => bone.name == "thumb.02" + suffix),
                bones.Single(bone => bone.name == "thumb.03" + suffix),
                bones.Single(bone => bone.name == "thumb.03" + suffix + "_end") };
            float inward = -side;
            var directions = new[] { new Vector3(0, .5f, -1),
                new Vector3(.15f * inward, .5f, -1), new Vector3(.95f * inward, .3f, -.1f) };
            for (int i = 0; i < 3; i++)
            {
                Vector3 from = thumb[i + 1].position - thumb[i].position;
                Vector3 to = pose.transform.parent.TransformDirection(directions[i]);
                thumb[i].rotation = Quaternion.FromToRotation(from, to) * thumb[i].rotation;
            }
            pose.closedPose = pose.poseJoints.Select(joint => joint.localRotation).ToArray();
            for (int i = 0; i < originals.Length; i++) pose.poseJoints[i].localRotation = originals[i];
            pose.minimumGrip = .96f;
        }

        public static void AuthorSupportHold(CinematicHandPose pose, int side)
        {
            AuthorPhoneHold(pose, side);
            pose.closedPose = pose.poseJoints.Select(joint =>
            {
                float angle = joint.name.StartsWith("thumb") ? 0 : joint.name.Contains(".01.") ? 30
                    : joint.name.Contains(".02.") ? 50 : 20;
                return joint.localRotation * Quaternion.AngleAxis(angle, Vector3.right);
            }).ToArray();
        }
    }
}
