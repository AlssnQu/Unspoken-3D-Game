using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LoQueCallaste.Editor
{
    public static class CinematicCueAssets
    {
        private static AudioClip headingClip, phraseClip;
        public static AudioClip TextCue(bool heading)
        {
            var cached = heading ? headingClip : phraseClip;
            if (cached) return cached;
            string path = "Assets/Marco/Cinematics/" + (heading ? "text_heading_soft" : "text_phrase_soft") + ".wav";
            if (!File.Exists(path))
            {
                const int rate = 48000;
                int count = (int)(rate * (heading ? .30f : .21f));
                var random = new System.Random(heading ? 1621 : 1622);
                using (var writer = new BinaryWriter(File.Create(path)))
                {
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + count * 2);
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
                    writer.Write((short)1); writer.Write((short)1); writer.Write(rate); writer.Write(rate * 2);
                    writer.Write((short)2); writer.Write((short)16);
                    writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(count * 2);
                    double low = 0;
                    for (int i = 0; i < count; i++)
                    {
                        double time = i / (double)rate, progress = i / (double)(count - 1);
                        low += .075 * (random.NextDouble() * 2 - 1 - low);
                        double envelope = Math.Min(1, time / .009) * Math.Exp(-time * (heading ? 17 : 24));
                        envelope *= Math.Pow(Math.Sin(Math.PI * progress), .35);
                        double body = Math.Sin(time * Math.PI * 2 * (heading ? 154 : 192)) * .45
                            + Math.Sin(time * Math.PI * 2 * 271) * .14;
                        double value = (body + low * .6) * envelope * .62;
                        writer.Write((short)(Math.Max(-.8, Math.Min(.8, value)) * 32767));
                    }
                }
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
            settings.sampleRateOverride = 48000;
            importer.defaultSampleSettings = settings; importer.forceToMono = true; importer.SaveAndReimport();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (heading) headingClip = clip; else phraseClip = clip;
            return clip;
        }

        public static Texture2D BeamCookie()
        {
            const string path = "Assets/Marco/Cinematics/HazLinternaCookie.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing) return existing;
            var texture = new Texture2D(128, 128, TextureFormat.RGBA32, false, true);
            texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    float radius = new Vector2((x - 63.5f) / 63.5f, (y - 63.5f) / 63.5f).magnitude;
                    float edge = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.70f, 1, radius));
                    float centre = Mathf.Exp(-radius * radius * 5);
                    float value = edge * (.24f + .76f * centre);
                    texture.SetPixel(x, y, new Color(value, value, value, 1));
                }
            texture.Apply(); AssetDatabase.CreateAsset(texture, path); return texture;
        }
    }
}
