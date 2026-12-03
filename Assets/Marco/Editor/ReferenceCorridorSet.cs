using UnityEditor;
using UnityEngine;

namespace LoQueCallaste.Editor
{
    public static class ReferenceCorridorSet
    {
        public static Vector3 Build(Camera camera, JugadorMovimiento player, TelefonoTrigger phone)
        {
            Vector3 origin = new Vector3(0, 200, 0);
            var root = new GameObject("Corredor de revisión inspirado en referencias").transform;
            root.position = origin;
            var plaster = Surface("Pared envejecida", new Color(.32f, .34f, .32f), false);
            var green = Surface("Pintura verde gastada", new Color(.12f, .18f, .14f), false);
            var floor = Surface("Baldosa húmeda", new Color(.24f, .22f, .18f), true);
            var wood = Surface("Puerta escolar oscura", new Color(.13f, .1f, .075f), false);
            var trim = Surface("Metal del corredor", new Color(.13f, .15f, .15f), false);
            floor.mainTextureScale = new Vector2(2, 1);
            EditorUtility.SetDirty(floor);
            for (int section = 0; section < 12; section++)
                Box(root, "Piso " + section, new Vector3(0, -.1f, 3 - section * 2), new Vector3(4, .2f, 2), floor);
            Box(root, "Techo", new Vector3(0, 3.2f, -8), new Vector3(4, .16f, 24), plaster);
            Box(root, "Fondo", new Vector3(0, 1.5f, -20), new Vector3(4, 3, .15f), plaster);
            Box(root, "Entrada", new Vector3(0, 1.5f, 4), new Vector3(4, 3, .15f), plaster);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(root, "Pared baja", new Vector3(side * 2, .55f, -8), new Vector3(.14f, 1.1f, 24), green);
                Box(root, "Pared alta", new Vector3(side * 2, 2.1f, -8), new Vector3(.14f, 2, 24), plaster);
                for (int door = 0; door < 4; door++)
                {
                    float z = 1 - door * 5;
                    Box(root, "Puerta de aula", new Vector3(side * 1.90f, 1.1f, z), new Vector3(.06f, 2.2f, 1.1f), wood);
                    Box(root, "Marco superior", new Vector3(side * 1.84f, 2.24f, z), new Vector3(.1f, .07f, 1.22f), trim);
                    for (int edge = -1; edge <= 1; edge += 2)
                        Box(root, "Jamba", new Vector3(side * 1.84f, 1.1f, z + edge * .59f), new Vector3(.1f, 2.2f, .07f), trim);
                    Box(root, "Manija", new Vector3(side * 1.79f, 1.05f, z + .34f), new Vector3(.12f, .035f, .17f), trim);
                }
            }
            for (int locker = 0; locker < 5; locker++)
            {
                float z = -5 - locker * .46f;
                Box(root, "Casillero", new Vector3(1.64f, .9f, z), new Vector3(.5f, 1.8f, .43f), green);
                Box(root, "Tirador de casillero", new Vector3(1.37f, 1, z + .12f), new Vector3(.025f, .18f, .025f), trim);
                for (int vent = 0; vent < 3; vent++)
                    Box(root, "Rejilla", new Vector3(1.375f, 1.5f - vent * .05f, z), new Vector3(.02f, .012f, .29f), trim);
            }
            for (int lamp = 0; lamp < 4; lamp++)
                Box(root, "Tubo de techo", new Vector3(0, 3.08f, -lamp * 5), new Vector3(.12f, .05f, 1.3f), trim);
            for (int sheet = 0; sheet < 8; sheet++)
            {
                var item = Box(root, "Hoja abandonada", new Vector3(Mathf.Sin(sheet * 2) * 1.2f, .012f, -2 - sheet * 1.7f),
                    new Vector3(.2f, .004f, .28f), plaster);
                item.localRotation = Quaternion.Euler(0, sheet * 37, 0);
            }
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.localScale = Vector3.one;
            player.transform.position = origin + Vector3.up * (controller.height * .5f - controller.center.y + .08f);
            player.transform.rotation = Quaternion.Euler(0, 180, 0);
            camera.transform.localPosition = new Vector3(0, .6f, 0);
            camera.transform.localRotation = Quaternion.identity;
            camera.fieldOfView = 62;
            camera.nearClipPlane = .05f;
            controller.enabled = true;
            if (phone)
            {
                Box(root, "Pupitre del teléfono", new Vector3(.7f, .74f, -1.4f), new Vector3(.8f, .08f, .55f), wood);
                phone.transform.position = origin + new Vector3(.7f, .83f, -1.4f);
                phone.transform.localScale = new Vector3(.145f, .04f, .275f);
                var phoneRenderer = phone.GetComponent<Renderer>();
                if (phoneRenderer) phoneRenderer.sharedMaterial = trim;
            }
            return origin;
        }

        private static Transform Box(Transform root, string name, Vector3 position, Vector3 scale, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(root, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj.transform;
        }

        private static Material Surface(string name, Color color, bool tiles)
        {
            string path = "Assets/Marco/Cinematics/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = !material;
            if (isNew) material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var texture = new Texture2D(256, 256, TextureFormat.RGB24, true);
            var random = new System.Random(name.Length * 89);
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float value = .88f + (float)random.NextDouble() * .08f;
                    if (tiles)
                    {
                        if ((x / 64 + y / 64) % 2 == 0) value *= .53f;
                        if (x % 64 < 2 || y % 64 < 2) value *= .3f;
                    }
                    else
                    {
                        float patches = Mathf.PerlinNoise(x * .024f, y * .018f);
                        value *= .77f + patches * .23f;
                        float damp = Mathf.Clamp01((48 - y) / 48f);
                        value *= 1 - damp * .16f * patches;
                        if (y % 127 == 0) value *= .93f;
                    }
                    texture.SetPixel(x, y, new Color(value, value, value));
                }
            texture.Apply();
            string texturePath = "Assets/Marco/Cinematics/" + name + ".asset";
            var oldTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (oldTexture) { EditorUtility.CopySerialized(texture, oldTexture); Object.DestroyImmediate(texture); texture = oldTexture; }
            else AssetDatabase.CreateAsset(texture, texturePath);
            material.color = color;
            material.SetTexture("_BaseMap", texture);
            material.mainTextureScale = tiles ? new Vector2(2, 12) : new Vector2(12, 1.5f);
            material.SetFloat("_Smoothness", tiles ? .62f : .13f);
            if (isNew) AssetDatabase.CreateAsset(material, path);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
