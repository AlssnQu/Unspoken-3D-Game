using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine.Events;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Object = UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    public static class ObjectCinematicsSetup
    {
        public const string ScenePath = "Assets/Marco/Scenes/ObjectCinematicsReview.unity";
        private static Material dark, metal, paper, fabric, screen, glove;

        [MenuItem("Marco/Cinemáticas/Preparar cuatro recuerdos")]
        public static void Build() { BuildScene("Assets/Scenes/Example.unity", ScenePath); }
        public static void BuildPhoneReview() { BuildScene("Assets/Scenes/Example.unity", "Assets/Marco/Scenes/PhoneCinematicsReview.unity"); }
        [MenuItem("Marco/Cinemáticas/Integrar en Example")]
        public static void IntegrateMain() { BuildScene("Assets/Scenes/Example.unity", "Assets/Scenes/Example.unity", false); }
        private static void BuildScene(string sourcePath, string destinationPath, bool review = true)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(sourcePath);
            var previous = Object.FindFirstObjectByType<ObjectMemoryPresentation>();
            if (previous)
            {
                var bridge = previous.GetComponent<PhoneCinematicBridge>();
                var trigger = Object.FindFirstObjectByType<TelefonoTrigger>();
                if (bridge && trigger && Enumerable.Range(0, trigger.alMarcar.GetPersistentEventCount())
                    .Any(index => trigger.alMarcar.GetPersistentTarget(index) == bridge))
                    trigger.alMarcar = bridge.originalDialEvent;
                var director = previous.teamPhoneDirector;
                string previousPath = director && director.playableAsset ? AssetDatabase.GetAssetPath(director.playableAsset) : "";
                bool ownTimeline = previousPath.StartsWith("Assets/Marco/Cinematics/IntegratedPhoneMemory-")
                    || previousPath == "Assets/Marco/Cinematics/VoicedPhoneMemory.playable";
                if (director && previous.originalPhoneTimeline && ownTimeline)
                {
                    if (director.playableAsset && director.playableAsset != previous.originalPhoneTimeline)
                        foreach (var output in director.playableAsset.outputs)
                            if (output.sourceObject) director.ClearGenericBinding(output.sourceObject);
                    director.playableAsset = previous.originalPhoneTimeline;
                }
                Object.DestroyImmediate(previous.gameObject);
            }
            dark = Material("Objeto oscuro", new Color(.025f, .035f, .04f));
            metal = Material("Metal gastado", new Color(.25f, .29f, .28f));
            paper = Material("Papel envejecido", new Color(.71f, .66f, .48f));
            fabric = Material("Tela mochila", new Color(.12f, .19f, .17f));
            screen = Material("Pantalla recuerdo", new Color(.06f, .36f, .32f));
            screen.EnableKeyword("_EMISSION");
            screen.SetColor("_EmissionColor", new Color(.035f, .22f, .18f));
            glove = Material("Guantes de inspección", new Color(.19f, .16f, .13f));
            var sleeve = Material("Manga de algodón", new Color(.027f, .032f, .035f));
            sleeve.SetFloat("_Smoothness", .04f);
            var player = Object.FindFirstObjectByType<JugadorMovimiento>();
            var view = player.GetComponentInChildren<Camera>();
            var teamPhone = Object.FindFirstObjectByType<TelefonoTrigger>();
            if (review)
            {
                Vector3 referenceOrigin = ReferenceCorridorSet.Build(view, player, teamPhone);
                ReferenceCinematicLook.Apply(view, referenceOrigin);
            }
            const int viewModelMask = 1 << 31;
            if (review)
                foreach (var sceneLight in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    sceneLight.cullingMask &= ~viewModelMask;
            var root = new GameObject("Presentaciones de recuerdos · Marco");
            var rig = new GameObject("Anclaje de objetos en primera persona").AddComponent<CinematicViewRig>();
            rig.transform.SetParent(root.transform, false);
            rig.target = view; rig.RefreshPose();
            var fill = new GameObject("Luz suave de inspección").AddComponent<Light>();
            fill.transform.SetParent(rig.transform, false);
            fill.transform.localPosition = new Vector3(-.3f, .2f, .15f);
            fill.type = LightType.Point;
            fill.range = 1.8f;
            fill.intensity = .35f;
            fill.color = new Color(.92f, .88f, .8f);
            fill.cullingMask = viewModelMask;
            fill.shadows = LightShadows.None;
            var presentation = root.AddComponent<ObjectMemoryPresentation>();
            presentation.previewKeys = review;
            presentation.view = view;
            presentation.inspectionLight = fill;
            presentation.walkthroughBeam = view.transform.Find("Haz cálido de recorrido")?.GetComponent<Light>();
            var playerTorch = player.GetComponentInChildren<Linterna>();
            presentation.playerFlashlight = playerTorch ? playerTorch.GetComponent<Light>() : null;
            if (presentation.playerFlashlight)
            {
                presentation.playerFlashlight.intensity = 400;
                presentation.playerFlashlight.range = 28;
                presentation.playerFlashlight.spotAngle = 38;
                presentation.playerFlashlight.innerSpotAngle = 22;
                presentation.playerFlashlight.color = new Color(1, .92f, .77f);
                presentation.playerFlashlight.cookie = null;
            }
            fill.enabled = false;
            presentation.hud = Object.FindFirstObjectByType<LoQueCallaste.Hud.FlashlightHud>();
            presentation.mix = Object.FindFirstObjectByType<SchoolAudioDirector>();
            if (presentation.mix)
                presentation.mix.channels = presentation.mix.channels
                    .Where(channel => channel != null && channel.source).ToArray();
            presentation.controls = new Behaviour[] { player, view.GetComponent<Interaccion>(),
                player.GetComponentInChildren<Linterna>(), player.GetComponent<PlayerAudioLink>() };
            if (!review)
            {
                var firstLight = root.AddComponent<FirstFlashlightCinematic>();
                firstLight.presentation = presentation; firstLight.flashlight = presentation.playerFlashlight;
                firstLight.movement = player;
            }
            var phone = Object.FindFirstObjectByType<FlashbackTelefono>();
            if (phone)
            {
                presentation.teamPhoneDirector = phone.directorRecuerdo;
                presentation.originalPhoneTimeline = phone.directorRecuerdo.playableAsset;
                var bridge = root.AddComponent<PhoneCinematicBridge>();
                bridge.presentation = presentation;
                bridge.player = player;
                bridge.originalDialEvent = phone.telefono.alMarcar;
                phone.telefono.alMarcar = new UnityEvent();
                UnityEventTools.AddPersistentListener(phone.telefono.alMarcar, bridge.BeginCall);
            }
            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0;
            audio.volume = .22f;
            presentation.foley = audio;
            var voiceObject = new GameObject("Voz interior · sintética de revisión");
            voiceObject.transform.SetParent(root.transform, false);
            var voice = voiceObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0;
            voice.volume = .48f;
            presentation.voice = voice;
            if (presentation.mix)
                presentation.mix.channels = presentation.mix.channels.Append(new SchoolAudioDirector.Channel
                { source = audio, bus = SchoolAudioDirector.Bus.Effects, authoredVolume = .22f, foregroundInCinematics = true })
                    .Append(new SchoolAudioDirector.Channel { source = voice, bus = SchoolAudioDirector.Bus.Dialogue, authoredVolume = .48f }).ToArray();
            CreateFoley("paper_unfold_soft", false);
            CreateFoley("bag_zipper_soft", true);
            if (phone) BuildVoicedPhone(phone.directorRecuerdo, root.transform, presentation.mix, !review);
            presentation.phoneDialogue = GameObject.Find("Voces de la llamada · revisión")?.GetComponent<AudioSource>();
            presentation.SetReviewVoices(false);
            presentation.shots = new ObjectMemoryPresentation.Shot[4];
            presentation.shots[0] = Flashlight(rig.transform);
            presentation.shots[1] = Phone(rig.transform);
            presentation.shots[2] = Notes(rig.transform);
            presentation.shots[3] = Backpack(rig.transform);
            presentation.shots[2].reveal = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Marco/Cinematics/paper_unfold_soft.wav");
            presentation.shots[3].reveal = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Marco/Cinematics/bag_zipper_soft.wav");
            presentation.shots[2].release = presentation.shots[2].reveal;
            presentation.shots[3].release = presentation.shots[3].reveal;
            presentation.shots[0].motionWeight = .4f;
            presentation.shots[1].motionWeight = .5f;
            presentation.shots[2].motionWeight = .2f;
            presentation.shots[3].motionWeight = 1;
            string[] voiceNames = { "flashlight", "phone", "notes", "backpack" };
            for (int i = 0; i < presentation.shots.Length; i++)
            {
                var item = presentation.shots[i];
                item.firstVoice = Voice(voiceNames[i] + "_first");
                item.secondVoice = Voice(voiceNames[i] + "_second");
                float width = i == 0 ? .055f : i == 1 ? .075f : .15f;
                var left = ReferenceHandsBuilder.Create(item.model, "Mano izquierda", new Vector3(-width, -.14f, .025f), -1, sleeve);
                var right = ReferenceHandsBuilder.Create(item.model, "Mano derecha", new Vector3(width, -.14f, .025f), 1, sleeve);
                item.hands = new[] { left, right };
            }
            presentation.shots[0].hands[0].gameObject.SetActive(false);
            var torchHand = presentation.shots[0].hands[1];
            torchHand.transform.localPosition = new Vector3(.025f, -.050f, -.045f);
            torchHand.transform.localRotation = Quaternion.Euler(12, -50, 15);
            ReferenceHandsBuilder.AuthorGrip(torchHand, 1, new[] {
                new Vector3(-.006f, .013f, .02f), new Vector3(-.008f, .014f, -.005f),
                new Vector3(-.008f, .013f, -.03f), new Vector3(-.006f, .012f, -.05f), new Vector3(.014f, .018f, .028f) });
            var phoneLeft = presentation.shots[1].hands[0];
            var phoneRight = presentation.shots[1].hands[1];
            phoneLeft.transform.localPosition = new Vector3(-.050f, -.110f, .072f);
            phoneLeft.transform.localRotation = Quaternion.Euler(0, 90, -15);
            phoneRight.transform.localPosition = new Vector3(.050f, -.130f, .075f);
            phoneRight.transform.localRotation = Quaternion.Euler(0, -85, 20);
            ReferenceHandsBuilder.AuthorPhoneWrap(phoneLeft, -1);
            ReferenceHandsBuilder.AuthorPhoneWrap(phoneRight, 1);
            phoneRight.gripDelay = .14f;
            var bagLeft = presentation.shots[3].hands[0];
            var bagRight = presentation.shots[3].hands[1];
            bagLeft.transform.localPosition = new Vector3(-.164f, -.19f, -.065f);
            bagLeft.transform.localRotation = Quaternion.Euler(-5, 25, -12);
            bagRight.transform.localPosition = new Vector3(.169f, -.177f, -.065f);
            bagRight.transform.localRotation = Quaternion.Euler(-5, -30, 12);
            ReferenceHandsBuilder.AuthorSupportHold(bagLeft, -1);
            ReferenceHandsBuilder.AuthorSupportHold(bagRight, 1);
            bagRight.gripDelay = .20f;
            presentation.shots[1].caption = "Otra llamada sin respuesta.";
            presentation.shots[0].secondCaption = "Esta vez, voy a mirar.";
            presentation.shots[1].secondCaption = "Debí contestar.";
            presentation.shots[2].secondCaption = "Sus palabras siguen aquí.";
            presentation.shots[3].secondCaption = "Todavía llevaba sus cosas dentro.";
            presentation.shots[0].duration = 7;
            presentation.shots[0].framing = new Vector3(.18f, -.07f, .60f);
            presentation.shots[0].restingRotation = new Vector3(4, 0, 0);
            presentation.shots[0].revealRotation = new Vector3(-2, 3, 1);
            presentation.shots[0].revealAt = 1.8f;
            presentation.shots[1].duration = 6.5f;
            presentation.shots[1].framing = new Vector3(-.015f, -.035f, .42f);
            presentation.shots[1].restingRotation = new Vector3(-4, -12, 5);
            presentation.shots[1].revealRotation = new Vector3(2, 8, -2);
            presentation.shots[2].duration = 10;
            presentation.shots[2].framing = new Vector3(-.02f, -.025f, .88f);
            presentation.shots[2].restingRotation = new Vector3(1, -6, -4);
            presentation.shots[2].revealRotation = new Vector3(-2, 4, 2);
            presentation.shots[2].revealAt = 2.5f;
            presentation.shots[3].duration = 9;
            presentation.shots[3].framing = new Vector3(.015f, -.035f, .88f);
            presentation.shots[3].restingRotation = new Vector3(-8, -18, -2);
            presentation.shots[3].revealRotation = new Vector3(9, 18, 0);
            presentation.shots[3].revealAt = 2.8f;
            foreach (var item in presentation.shots)
            {
                float dialogueEnd = item.revealAt + .6f + item.firstVoice.length + .25f + item.secondVoice.length + 1.4f;
                item.duration = Mathf.Max(item.duration, dialogueEnd);
            }
            Overlay(presentation, root.transform);
            foreach (var shot in presentation.shots)
            {
                foreach (var child in shot.model.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 31;
                if (shot.practical) shot.practical.gameObject.layer = 0;
                shot.model.gameObject.SetActive(false);
            }
            if (presentation.mix)
            {
                EditorUtility.SetDirty(presentation.mix);
                if (PrefabUtility.IsPartOfPrefabInstance(presentation.mix))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(presentation.mix);
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, destinationPath, review);
            EditorSceneManager.OpenScene(destinationPath);
            Debug.Log("MARCO_FOUR_CINEMATICS_READY");
        }

        [MenuItem("Marco/Cinemáticas/Compilar demo local")]
        public static void BuildWindows()
        {
            string output = Path.GetFullPath("Builds/RevisionCinematicas/Unspoken-Cinematicas.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath, "Assets/Marco/Scenes/PhoneCinematicsReview.unity" },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new InvalidOperationException("Falló la compilación de cinemáticas.");
            Debug.Log("FOUR_CINEMATICS_BUILD_PASS " + output);
        }

        public static void PrepareAndBuildWindows()
        {
            BuildPhoneReview();
            Build();
            BuildWindows();
        }

        private static void BuildVoicedPhone(PlayableDirector director, Transform parent, SchoolAudioDirector mix, bool preserveOriginal)
        {
            var victim = Voice("victim_help");
            var teacher = Voice("teacher_reply");
            var original = director.playableAsset as TimelineAsset;
            string originalPath = original ? AssetDatabase.GetAssetPath(original) : "";
            double originalDuration = original ? original.duration : 0;
            string path = preserveOriginal
                ? "Assets/Marco/Cinematics/IntegratedPhoneMemory-" + AssetDatabase.GetAssetDependencyHash(originalPath).ToString().Substring(0,8) + ".playable"
                : "Assets/Marco/Cinematics/VoicedPhoneMemory.playable";
            var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(path);
            if (!timeline)
            {
                if (preserveOriginal && original)
                {
                    if (!AssetDatabase.CopyAsset(originalPath, path)) throw new InvalidOperationException("No se pudo copiar el Timeline del equipo.");
                    timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(path);
                }
                else
                {
                    timeline = ScriptableObject.CreateInstance<TimelineAsset>();
                    AssetDatabase.CreateAsset(timeline, path);
                }
            }
            if (preserveOriginal && original)
            {
                var originalTracks = original.GetOutputTracks().ToArray();
                var copiedTracks = timeline.GetOutputTracks().ToArray();
                for (int i = 0; i < originalTracks.Length; i++)
                {
                    var binding = director.GetGenericBinding(originalTracks[i]);
                    if (binding) director.SetGenericBinding(copiedTracks[i], binding);
                }
            }
            var track = timeline.GetOutputTracks().OfType<AudioTrack>().FirstOrDefault(item => item.name == "Diálogo sintético de revisión");
            if (!track) track = timeline.CreateTrack<AudioTrack>(null, "Diálogo sintético de revisión");
            foreach (var oldClip in track.GetClips().ToArray()) track.DeleteClip(oldClip);
            var first = track.CreateClip(victim);
            first.start = 1.1;
            first.duration = victim.length;
            var second = track.CreateClip(teacher);
            second.start = first.end + .8;
            second.duration = teacher.length;
            timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
            timeline.fixedDuration = Math.Max(originalDuration, second.end + 1.2);
            EditorUtility.SetDirty(timeline);
            var source = new GameObject("Voces de la llamada · revisión").AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.volume = .5f;
            var filter = source.gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = 3300;
            source.gameObject.AddComponent<AudioHighPassFilter>().cutoffFrequency = 280;
            director.playableAsset = timeline;
            director.extrapolationMode = DirectorWrapMode.None;
            director.SetGenericBinding(track, source);
            if (mix) mix.channels = mix.channels.Append(new SchoolAudioDirector.Channel
                { source = source, bus = SchoolAudioDirector.Bus.Dialogue, authoredVolume = .5f }).ToArray();
            var ui = new GameObject("Subtítulos de la llamada", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            ui.transform.SetParent(parent, false);
            ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            ui.GetComponent<Canvas>().sortingOrder = 200;
            var scaler = ui.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            var subtitles = ui.AddComponent<PhoneDialogueSubtitles>();
            subtitles.director = director;
            subtitles.group = ui.GetComponent<CanvasGroup>();
            subtitles.group.alpha = 0;
            subtitles.group.blocksRaycasts = false;
            subtitles.subtitle = UIText(ui.transform, new Vector2(.1f, .03f), new Vector2(.9f, .19f), 28, TextAnchor.MiddleCenter);
            TextCue(subtitles.subtitle, subtitles.group, TextSource("Señal del diálogo", ui.transform, mix), false);
            subtitles.victimAt = (float)first.start;
            subtitles.victimUntil = (float)first.end;
            subtitles.teacherAt = (float)second.start;
            subtitles.teacherUntil = (float)second.end;
        }

        private static AudioClip Voice(string name)
        {
            string path = "Assets/Marco/Cinematics/Voices/" + name + ".wav";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.sampleRateSetting = AudioSampleRateSetting.OverrideSampleRate;
            settings.sampleRateOverride = 48000;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
            importer.SaveAndReimport();
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (!clip) throw new InvalidOperationException("Falta la voz de revisión " + name);
            return clip;
        }

        private static CinematicHandPose Hand(Transform parent, string name, Vector3 position, int side)
        {
            return ReferenceHandsBuilder.Create(parent, name, position, side, dark);
        }

        private static Transform Model(string name, Transform camera)
        {
            var root = new GameObject(name).transform;
            root.SetParent(camera, false);
            return root;
        }

        private static Transform Shape(Transform parent, string name, Vector3 position, Vector3 scale, Material material,
            PrimitiveType primitive = PrimitiveType.Cube)
        {
            var obj = GameObject.CreatePrimitive(primitive);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj.transform;
        }

        private static ObjectMemoryPresentation.Shot Flashlight(Transform camera)
        {
            var root = Model("Linterna · inspección", camera);
            var rubber = Material("Caucho mate linterna", new Color(.018f, .021f, .023f));
            rubber.SetFloat("_Smoothness", .08f); rubber.SetFloat("_SpecularHighlights", 0);
            var anodized = Material("Aluminio anodizado", new Color(.055f, .063f, .069f));
            anodized.SetFloat("_Metallic", .72f); anodized.SetFloat("_Smoothness", .3f);
            HeroPropGeometry.Lathe(root, "Linterna cuerpo torneado", Vector3.zero, new[] {
                new Vector2(-.085f, 0), new Vector2(-.085f, .015f), new Vector2(-.079f, .018f),
                new Vector2(.035f, .018f), new Vector2(.048f, .022f), new Vector2(.086f, .031f),
                new Vector2(.106f, .031f), new Vector2(.112f, .028f), new Vector2(.112f, 0) }, anodized);
            for (int ring = 0; ring < 9; ring++)
            {
                float z = -.067f + ring * .010f;
                HeroPropGeometry.Lathe(root, "Linterna estria " + ring, Vector3.zero, new[] {
                    new Vector2(z, .018f), new Vector2(z + .001f, .0192f),
                    new Vector2(z + .004f, .0192f), new Vector2(z + .005f, .018f) }, rubber);
            }
            HeroPropGeometry.Lathe(root, "Linterna tapa posterior", Vector3.zero, new[] {
                new Vector2(-.088f, 0), new Vector2(-.088f, .014f), new Vector2(-.085f, .017f) }, rubber);
            HeroPropGeometry.RoundedBox(root, "Pulsador de caucho", new Vector3(0, .019f, .023f),
                new Vector3(.014f, .006f, .024f), .0025f, rubber);
            HeroPropGeometry.Lathe(root, "Reflector del foco", Vector3.zero, new[] {
                new Vector2(.113f, .027f), new Vector2(.115f, .025f), new Vector2(.109f, .009f), new Vector2(.109f, 0) }, metal);
            var light = new GameObject("Haz progresivo").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = new Vector3(0, 0, .117f);
            light.type = LightType.Spot;
            light.range = 28;
            light.spotAngle = 38;
            light.innerSpotAngle = 22;
            light.transform.localRotation = Quaternion.Euler(18, -5, 0);
            light.cookie = null;
            light.cullingMask = ~0;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            light.color = new Color(1, .92f, .77f);
            light.intensity = 0;
            var shot = Shot("01 · LA LUZ QUE QUEDÓ", "La encendí demasiado tarde.", root,
                "laleksic_switch_off", "laleksic_switch_on", light: light);
            shot.beamIntensity = 600;
            return shot;
        }

        private static ObjectMemoryPresentation.Shot Phone(Transform camera)
        {
            var root = Model("Teléfono · inspección", camera);
            var casing = Material("Telefono grafito", new Color(.017f, .021f, .025f));
            casing.SetFloat("_Metallic", .55f); casing.SetFloat("_Smoothness", .34f);
            casing.shader = Shader.Find("Unspoken/FirstPersonSurface");
            casing.SetFloat("_Sheen", .025f);
            var glass = Material("Cristal oscuro telefono", new Color(.008f, .012f, .014f));
            glass.SetFloat("_Smoothness", .36f);
            glass.shader = Shader.Find("Unspoken/FirstPersonSurface");
            glass.SetFloat("_Sheen", .035f);
            HeroPropGeometry.RoundedBox(root, "Marco biselado del telefono", Vector3.zero,
                new Vector3(.078f, .159f, .009f), .004f, casing);
            HeroPropGeometry.RoundedBox(root, "Cristal frontal", new Vector3(0, 0, -.005f),
                new Vector3(.071f, .147f, .0015f), .00065f, glass);
            ReferencePhoneScreen.Photo(root);
            HeroPropGeometry.RoundedBox(root, "Rejilla de llamada", new Vector3(0, .071f, -.0062f),
                new Vector3(.015f, .0015f, .001f), .00045f, dark);
            HeroPropGeometry.RoundedBox(root, "Boton lateral", new Vector3(.039f, .026f, 0),
                new Vector3(.002f, .019f, .003f), .0008f, metal);
            HeroPropGeometry.RoundedBox(root, "Volumen lateral", new Vector3(-.039f, .025f, 0),
                new Vector3(.002f, .027f, .003f), .0008f, metal);
            Label(root, "LLAMADA PERDIDA", new Vector3(0, -.057f, -.0068f), .0012f, new Color(.62f, .67f, .66f), .052f);
            ReferencePhoneScreen.Cracks(root);
            var shot = Shot("02 · LA LLAMADA", "El teléfono sonó. Yo también elegí callar.", root,
                "laleksic_switch_on", null);
            shot.reveal = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Marco/Audio/Original/phone_unanswered.wav");
            return shot;
        }

        private static ObjectMemoryPresentation.Shot Notes(Transform camera)
        {
            var root = Model("Notas · inspección", camera);
            for (int i = 0; i < 3; i++)
            {
                var sheet = Shape(root, "Hoja " + i, new Vector3(i * .008f, i * .004f, i * .005f), new Vector3(.29f, .38f, .002f), paper);
                sheet.localRotation = Quaternion.Euler(0, 0, i * 5);
            }
            Label(root, "¿ALGUIEN ME ESCUCHA?\n\nNo era una broma.\n\nNecesitaba que alguien\nse quedara a mi lado.", new Vector3(0, 0, -.007f), .0016f, new Color(.08f, .10f, .10f));
            var shot = Shot("03 · LO QUE ESCRIBISTE", "Reconozco la letra. Recuerdo haber apartado la mirada.", root,
                null, null);
            var cover = new GameObject("Hoja que descubre la nota").transform;
            cover.SetParent(root, false);
            cover.localPosition = new Vector3(-.145f, 0, -.014f);
            Shape(cover, "Reverso de papel", new Vector3(.145f, 0, 0), new Vector3(.29f, .38f, .002f), paper);
            shot.detail = cover;
            shot.detailRotation = new Vector3(0, -155, 0);
            return shot;
        }

        private static ObjectMemoryPresentation.Shot Backpack(Transform camera)
        {
            var root = Model("Mochila · inspección", camera);
            var canvas = Material("Lona mochila oliva", new Color(.24f, .27f, .20f));
            canvas.SetFloat("_Smoothness", .045f); canvas.SetFloat("_SpecularHighlights", 0);
            var webbing = Material("Correas de nylon", new Color(.037f, .042f, .035f));
            webbing.SetFloat("_Smoothness", .06f);
            var thread = Material("Hilo de costura", new Color(.24f, .23f, .175f));
            HeroPropGeometry.RoundedBox(root, "Mochila cuerpo de lona", Vector3.zero,
                new Vector3(.305f, .385f, .15f), .055f, canvas);
            HeroPropGeometry.RoundedBox(root, "Bolsillo frontal cosido", new Vector3(0, -.075f, -.078f),
                new Vector3(.235f, .155f, .055f), .025f, canvas);
            HeroPropGeometry.Seam(root, "Ribete del panel frontal", HeroPropGeometry.Outline(.267f, .337f, .045f, -.073f, Vector2.zero), .002f, webbing, true);
            HeroPropGeometry.Seam(root, "Pespunte del bolsillo", HeroPropGeometry.Outline(.207f, .129f, .019f, -.107f, new Vector2(0, -.075f)), .0007f, thread, true);
            HeroPropGeometry.Seam(root, "Cremallera frontal", new[] { new Vector3(-.09f, -.018f, -.108f), new Vector3(.09f, -.018f, -.108f) }, .0028f, webbing);
            for (int tooth = 0; tooth < 35; tooth++)
                Shape(root, "Diente de cremallera", new Vector3(-.086f + tooth * .005f, -.018f, -.109f),
                    new Vector3(.002f, .0023f, .0015f), metal);
            HeroPropGeometry.RoundedBox(root, "Tirador metalico frontal", new Vector3(.07f, -.027f, -.111f), new Vector3(.008f, .022f, .002f), .0009f, metal);
            for (int side = -1; side <= 1; side += 2)
            {
                HeroPropGeometry.RoundedBox(root, "Bolsillo lateral " + side, new Vector3(side * .14f, -.075f, 0),
                    new Vector3(.032f, .14f, .10f), .014f, canvas);
                HeroPropGeometry.Seam(root, "Correa acolchada " + side, new[] {
                    new Vector3(side * .075f, .15f, .06f), new Vector3(side * .11f, .055f, .13f),
                    new Vector3(side * .11f, -.10f, .13f), new Vector3(side * .09f, -.17f, .055f) }, .027f, webbing);
            }
            HeroPropGeometry.Seam(root, "Asa superior flexible", new[] {
                new Vector3(-.045f, .175f, .015f), new Vector3(-.038f, .225f, .025f),
                new Vector3(.038f, .225f, .025f), new Vector3(.045f, .175f, .015f) }, .014f, webbing);
            var flap = new GameObject("Solapa animada").transform;
            flap.SetParent(root, false);
            flap.localPosition = new Vector3(0, .175f, -.035f);
            HeroPropGeometry.RoundedBox(flap, "Solapa de lona", new Vector3(0, -.041f, -.036f),
                new Vector3(.253f, .105f, .019f), .008f, canvas);
            HeroPropGeometry.Seam(flap, "Costura de solapa", HeroPropGeometry.Outline(.232f, .088f, .012f, -.0465f, new Vector2(0, -.041f)), .0007f, thread, true);
            HeroPropGeometry.RoundedBox(root, "Interior abierto de mochila", new Vector3(0, .13f, -.077f),
                new Vector3(.23f, .075f, .004f), .0015f, webbing);
            HeroPropGeometry.RoundedBox(root, "Cuaderno dentro de mochila", new Vector3(0, .145f, -.083f),
                new Vector3(.17f, .045f, .005f), .002f, paper);
            HeroPropGeometry.RoundedBox(root, "Etiqueta de tela", new Vector3(0, -.089f, -.107f), new Vector3(.076f, .025f, .002f), .0008f, webbing);
            HeroPropGeometry.RoundedBox(root, "Refuerzo inferior de lona", new Vector3(0, -.168f, -.066f),
                new Vector3(.26f, .032f, .018f), .007f, webbing);
            Label(root, "NO ESTÁS SOLO", new Vector3(0, -.089f, -.1085f), .001f, new Color(.61f, .6f, .49f), .064f);
            var shot = Shot("04 · EL PESO DEL SILENCIO", "La mochila seguía allí. Nadie había vuelto por ella.", root,
                null, null);
            shot.reveal = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Marco/Audio/Original/creature_cloth_drag.wav");
            shot.detail = flap;
            shot.detailRotation = new Vector3(-72, 0, 0);
            return shot;
        }

        private static ObjectMemoryPresentation.Shot Shot(string title, string caption, Transform root,
            string arrival, string reveal, Light light = null)
        {
            return new ObjectMemoryPresentation.Shot { title = title, caption = caption, model = root, practical = light,
                arrival = arrival == null ? null : DemoSceneBuilder.CuratedClip(arrival),
                reveal = reveal == null ? null : DemoSceneBuilder.CuratedClip(reveal), duration = 8 };
        }

        private static void Label(Transform parent, string text, Vector3 position, float size, Color color, float targetWidth = .22f)
        {
            var obj = new GameObject("Texto del objeto");
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = Vector3.one * size;

            var label = obj.AddComponent<TextMesh>();
            label.text = text;
            label.fontSize = 40;
            label.characterSize = 1;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = color;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            obj.GetComponent<Renderer>().sharedMaterial = label.font.material;
            float width = obj.GetComponent<Renderer>().localBounds.size.x;
            if (width > .00001f) obj.transform.localScale = Vector3.one * (targetWidth / width);
        }

        private static void CreateFoley(string name, bool zipper)
        {
            string path = "Assets/Marco/Cinematics/" + name + ".wav";
            if (File.Exists(path)) return;
            const int rate = 48000;
            int count = (int)(rate * (zipper ? .85f : 1.25f));
            var random = new System.Random(zipper ? 502 : 501);
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + count * 2);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16); writer.Write((short)1); writer.Write((short)1);
                writer.Write(rate); writer.Write(rate * 2); writer.Write((short)2); writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(count * 2);
                double low = 0, smooth = 0;
                for (int i = 0; i < count; i++)
                {
                    double progress = (double)i / (count - 1);
                    double noise = random.NextDouble() * 2 - 1;
                    low += .035 * (noise - low);
                    smooth += .24 * (noise - smooth);
                    double envelope = Math.Pow(Math.Sin(Math.PI * progress), 1.6);
                    double irregular = Math.Sin(i * .00013 + Math.Sin(i * .000047) * 2.7);
                    double pulse = zipper ? .28 + .72 * Math.Pow(Math.Abs(Math.Sin(i * .0041 + irregular)), 4)
                        : .08 + .92 * Math.Pow(Math.Max(0, irregular), 2);
                    writer.Write((short)((smooth - low) * envelope * pulse * (zipper ? 5200 : 7400)));
                }
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        private static Material Material(string name, Color color)
        {
            string path = "Assets/Marco/Cinematics/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.color = color;
            string texturePath = "Assets/Marco/Cinematics/" + name + " textura.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (!texture)
            {
                texture = new Texture2D(256, 256, TextureFormat.RGB24, false);
                texture.name = name + " detalle";
                var random = new System.Random(name.Length * 173);
                bool isPaper = name == "Papel envejecido";
                bool isFabric = name == "Tela mochila" || name.Contains("mochila") || name.Contains("nylon") || name.Contains("algodón");
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 256; x++)
                    {
                        float noise = (float)random.NextDouble();
                        float detail = .83f + noise * .17f;
                        if (isPaper)
                        {
                            float edge = Mathf.Min(x, y, 255 - x, 255 - y) / 30f;
                            detail *= Mathf.Lerp(.62f, 1, Mathf.Clamp01(edge));
                            if (y % 23 == 0 && x > 20 && x < 240) detail *= .91f;
                        }
                        else if (isFabric)
                            detail *= (x % 3 == 0 || y % 3 == 0) ? .78f : 1;
                        else if ((x + y * 7) % 71 == 0)
                            detail = 1;
                        texture.SetPixel(x, y, new Color(detail, detail, isPaper ? detail * .92f : detail));
                    }
                texture.Apply();
                AssetDatabase.CreateAsset(texture, texturePath);
            }
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Smoothness", .28f);
            if (isMatte(name))
            {
                material.shader = Shader.Find("Unspoken/FirstPersonSurface");
                material.SetFloat("_Sheen", .002f);
                material.SetFloat("_EnvironmentReflections", 0);
                material.SetFloat("_SpecularHighlights", 0);
                material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            }
            return material;
        }

        private static bool isMatte(string name) => name.Contains("mochila") || name.Contains("nylon")
            || name.Contains("algodón") || name.Contains("Papel") || name.Contains("costura");

        private static void Overlay(ObjectMemoryPresentation presentation, Transform parent)
        {
            var root = new GameObject("Marco cinematográfico", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            root.transform.SetParent(parent);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().sortingOrder = 80;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            presentation.overlay = root.GetComponent<CanvasGroup>();
            presentation.overlay.alpha = 0;
            presentation.overlay.blocksRaycasts = false;
            Bar(root.transform, "Banda superior", new Vector2(0, .9f), Vector2.one);
            Bar(root.transform, "Banda inferior", Vector2.zero, new Vector2(1, .12f));
            presentation.title = UIText(root.transform, new Vector2(.07f, .91f), new Vector2(.93f, .98f), 26, TextAnchor.MiddleLeft);
            presentation.caption = UIText(root.transform, new Vector2(.1f, .025f), new Vector2(.9f, .10f), 27, TextAnchor.MiddleCenter);
            presentation.textAudio = TextSource("Señales de texto", parent, presentation.mix);
            presentation.titleCue = TextCue(presentation.title, presentation.overlay, presentation.textAudio, true);
            presentation.captionCue = TextCue(presentation.caption, presentation.overlay, presentation.textAudio, false);
        }

        private static AudioSource TextSource(string name, Transform parent, SchoolAudioDirector mix)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(parent, false); source.playOnAwake = false;
            source.spatialBlend = 0; source.volume = .35f;
            if (mix) mix.channels = mix.channels.Append(new SchoolAudioDirector.Channel
                { source = source, bus = SchoolAudioDirector.Bus.Effects, authoredVolume = .35f, foregroundInCinematics = true }).ToArray();
            return source;
        }

        private static TextRevealAudio TextCue(Text text, CanvasGroup group, AudioSource source, bool heading)
        {
            var cue = text.gameObject.AddComponent<TextRevealAudio>();
            cue.label = text; cue.visibility = group; cue.output = source;
            cue.cue = CinematicCueAssets.TextCue(heading);
            return cue;
        }

        private static void Bar(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            obj.GetComponent<Image>().color = Color.black;
            obj.GetComponent<Image>().raycastTarget = false;
        }

        private static Text UIText(Transform parent, Vector2 min, Vector2 max, int size, TextAnchor alignment)
        {
            var obj = new GameObject("Texto cinematográfico", typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = obj.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size; text.alignment = alignment; text.color = new Color(.85f, .88f, .82f);
            text.raycastTarget = false;
            return text;
        }
    }
}
