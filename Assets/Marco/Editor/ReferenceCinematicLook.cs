using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LoQueCallaste.Editor
{
    public static class ReferenceCinematicLook
    {
        public static void Apply(Camera view, Vector3 centre)
        {
            var root = new GameObject("Atmósfera de referencia · revisión").transform;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.12f, .15f, .19f);
            RenderSettings.ambientEquatorColor = new Color(.06f, .075f, .09f);
            RenderSettings.ambientGroundColor = new Color(.025f, .025f, .03f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.025f, .03f, .04f);
            RenderSettings.fogDensity = .017f;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = RenderSettings.fogColor;
            view.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            for (int i = -1; i <= 1; i++)
            {
                var light = Light(root, "Luz fría del corredor", centre + new Vector3(0, 2.8f, i * 6),
                    new Color(.46f, .63f, .82f), 1.4f, 9);
                light.shadows = LightShadows.Soft;
            }
            Light(root, "Acento rojo al fondo", centre + new Vector3(1.4f, 1.4f, -12),
                new Color(1, .06f, .025f), 3.8f, 9);
            var beam = Light(view.transform, "Haz cálido de recorrido", Vector3.zero,
                new Color(1, .88f, .74f), 2.8f, 28);
            beam.transform.localPosition = new Vector3(.12f, -.12f, .05f);
            beam.transform.localRotation = Quaternion.identity;
            beam.type = LightType.Spot;
            beam.spotAngle = 60;
            beam.innerSpotAngle = 36;
            beam.shadows = LightShadows.Soft;
            var volume = root.gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 30;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(.27f);
            vignette.smoothness.Override(.65f);
            var color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(-22);
            color.contrast.Override(12);
            var grain = profile.Add<FilmGrain>(true);
            grain.intensity.Override(.13f);
            string path = "Assets/Marco/Cinematics/ReferenceLook.asset";
            var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing)
            {
                Object.DestroyImmediate(profile);
                profile = existing;
            }
            else UnityEditor.AssetDatabase.CreateAsset(profile, path);
            volume.sharedProfile = profile;
        }

        private static Light Light(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = position;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            return light;
        }
    }
}
