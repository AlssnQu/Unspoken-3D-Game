using UnityEditor;
using UnityEngine;

namespace LoQueCallaste.Editor
{
    public static class ReferencePhoneScreen
    {
        public static Material Create()
        {
            const string texturePath = "Assets/Marco/Cinematics/FotoRecuerdo.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (!texture)
            {
                texture = new Texture2D(256, 256, TextureFormat.RGB24, false);
                var random = new System.Random(6103);
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 256; x++)
                    {
                        float value = .23f + y / 256f * .25f + (float)random.NextDouble() * .10f;
                        if (x % 46 < 3 || y < 30) value *= .5f;
                        for (int person = 0; person < 3; person++)
                        {
                            float cx = 75 + person * 48;
                            float head = Mathf.Pow((x - cx) / 12, 2) + Mathf.Pow((y - 170) / 17f, 2);
                            bool torso = Mathf.Abs(x - cx) < 17 && y > 87 && y < 158;
                            bool legs = y > 40 && y <= 87 && Mathf.Abs(x - cx) < 15 && Mathf.Abs(x - cx) > 3;
                            if (head < 1 || torso || legs) value *= .26f;
                        }
                        texture.SetPixel(x, y, new Color(value, value, value));
                    }
                texture.Apply();
                AssetDatabase.CreateAsset(texture, texturePath);
            }
            const string materialPath = "Assets/Marco/Cinematics/Pantalla fotografica.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            var photo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Marco/Cinematics/RecuerdoEscolar-v2.png");
            material.SetTexture("_BaseMap", photo ? photo : texture);
            material.mainTextureScale = Vector2.one;
            material.mainTextureOffset = Vector2.zero;
            material.color = new Color(.65f, .70f, .69f);
            return material;
        }

        public static void Photo(Transform parent)
        {
            var mesh = new Mesh { name = "Pantalla de recuerdo" };
            mesh.vertices = new[] { new Vector3(-.032f,-.048f,0), new Vector3(.032f,-.048f,0),
                new Vector3(.032f,.048f,0), new Vector3(-.032f,.048f,0) };
            mesh.uv = new[] { new Vector2(0,0), new Vector2(1,0), new Vector2(1,1), new Vector2(0,1) };
            mesh.triangles = new[] { 0,2,1,0,3,2 }; mesh.RecalculateNormals();
            const string path = "Assets/Marco/Cinematics/PantallaRecuerdoQuad.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); mesh = existing; }
            else AssetDatabase.CreateAsset(mesh, path);
            var obj = new GameObject("Fotografia del recuerdo", typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false); obj.transform.localPosition = new Vector3(0,.004f,-.0064f);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh; obj.GetComponent<MeshRenderer>().sharedMaterial = Create();
        }

        public static void Cracks(Transform parent)
        {
            const string path = "Assets/Marco/Cinematics/Cristal roto.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                material.color = new Color(.27f, .31f, .3f);
                AssetDatabase.CreateAsset(material, path);
            }
            var random = new System.Random(6104);
            Vector3 origin = new Vector3(.021f, .038f, -.0069f);
            for (int branch = 0; branch < 9; branch++)
            {
                var line = new GameObject("Fractura del cristal").AddComponent<LineRenderer>();
                line.transform.SetParent(parent, false);
                line.useWorldSpace = false;
                line.sharedMaterial = material;
                line.startWidth = .00024f;
                line.endWidth = .00008f;
                line.positionCount = 5;
                Vector3 end = new Vector3((float)random.NextDouble() * .064f - .032f,
                    (float)random.NextDouble() * .136f - .068f, -.0069f);
                for (int point = 0; point < 5; point++)
                {
                    Vector3 position = Vector3.Lerp(origin, end, point / 4f);
                    if (point > 0 && point < 4) position.x += ((float)random.NextDouble() - .5f) * .005f;
                    line.SetPosition(point, position);
                }
            }
        }
    }
}
