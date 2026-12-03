using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LoQueCallaste.Editor
{
    // Dimensions are metres. Meshes are saved as project assets for player builds.
    public static class HeroPropGeometry
    {
        public static Transform RoundedBox(Transform parent, string name, Vector3 position, Vector3 size,
            float radius, Material material)
        {
            var vertices = new List<Vector3>(); var normals = new List<Vector3>();
            var uv = new List<Vector2>(); var triangles = new List<int>();
            Vector3 half = size * .5f;
            radius = Mathf.Min(radius, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * .95f);
            Vector3 inner = half - Vector3.one * radius;
            Vector3[] faces = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            const int divisions = 12;
            foreach (var normal in faces)
            {
                Vector3 tangent = Vector3.Cross(normal, Mathf.Abs(normal.y) > .5f ? Vector3.forward : Vector3.up);
                Vector3 bitangent = Vector3.Cross(normal, tangent);
                int offset = vertices.Count;
                for (int y = 0; y <= divisions; y++)
                    for (int x = 0; x <= divisions; x++)
                    {
                        Vector3 cube = normal + tangent * (x * 2f / divisions - 1) + bitangent * (y * 2f / divisions - 1);
                        Vector3 point = Vector3.Scale(cube, half);
                        Vector3 nearest = new Vector3(Mathf.Clamp(point.x, -inner.x, inner.x),
                            Mathf.Clamp(point.y, -inner.y, inner.y), Mathf.Clamp(point.z, -inner.z, inner.z));
                        Vector3 direction = (point - nearest).normalized;
                        vertices.Add(nearest + direction * radius);
                        normals.Add(direction); uv.Add(new Vector2(x / (float)divisions, y / (float)divisions));
                        if (x == divisions || y == divisions) continue;
                        int a = offset + y * (divisions + 1) + x, b = a + divisions + 1;
                        triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                    }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            return Object(parent, name, position, Save(mesh, name), material);
        }

        public static Transform Lathe(Transform parent, string name, Vector3 position, Vector2[] profile, Material material)
        {
            const int sides = 48;
            var vertices = new List<Vector3>(); var uv = new List<Vector2>(); var triangles = new List<int>();
            for (int ring = 0; ring < profile.Length; ring++)
                for (int i = 0; i <= sides; i++)
                {
                    float angle = i * Mathf.PI * 2 / sides;
                    vertices.Add(new Vector3(Mathf.Cos(angle) * profile[ring].y, Mathf.Sin(angle) * profile[ring].y, profile[ring].x));
                    uv.Add(new Vector2(i / (float)sides, ring / (float)(profile.Length - 1)));
                    if (ring == profile.Length - 1 || i == sides) continue;
                    int a = ring * (sides + 1) + i, b = a + sides + 1;
                    triangles.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals();
            return Object(parent, name, position, Save(mesh, name), material);
        }

        public static void Seam(Transform parent, string name, Vector3[] points, float width, Material material, bool loop = false)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(parent, false); line.useWorldSpace = false;
            line.sharedMaterial = material; line.widthMultiplier = width; line.numCornerVertices = 4;
            line.numCapVertices = 3; line.loop = loop; line.positionCount = points.Length; line.SetPositions(points);
        }

        public static Vector3[] Outline(float width, float height, float radius, float z, Vector2 centre)
        {
            var points = new List<Vector3>();
            for (int corner = 0; corner < 4; corner++)
                for (int point = 0; point <= 8; point++)
                {
                    float angle = (corner * 90 + point * 90f / 8) * Mathf.Deg2Rad;
                    float sx = corner == 0 || corner == 3 ? 1 : -1;
                    float sy = corner < 2 ? 1 : -1;
                    points.Add(new Vector3(centre.x + sx * (width * .5f - radius) + Mathf.Cos(angle) * radius,
                        centre.y + sy * (height * .5f - radius) + Mathf.Sin(angle) * radius, z));
                }
            return points.ToArray();
        }

        private static Mesh Save(Mesh mesh, string name)
        {
            string path = "Assets/Marco/Cinematics/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) { EditorUtility.CopySerialized(mesh, existing); UnityEngine.Object.DestroyImmediate(mesh); return existing; }
            AssetDatabase.CreateAsset(mesh, path); return mesh;
        }

        private static Transform Object(Transform parent, string name, Vector3 position, Mesh mesh, Material material)
        {
            var obj = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false); obj.transform.localPosition = position;
            obj.GetComponent<MeshFilter>().sharedMesh = mesh; obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            return obj.transform;
        }
    }
}
