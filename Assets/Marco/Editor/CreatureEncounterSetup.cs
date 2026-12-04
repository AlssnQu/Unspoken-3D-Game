using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    public static class CreatureEncounterSetup
    {
        public const string Folder="Assets/Marco/Creature/Navigation";
        [MenuItem("Marco/Criatura/Integrar comportamiento en el colegio")]
        public static void Integrate()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");
            var ai=Object.FindFirstObjectByType<CriaturaIA>();
            var movement=Object.FindFirstObjectByType<JugadorMovimiento>();
            if(!ai||!movement)throw new InvalidOperationException("Faltan criatura o jugador del equipo");
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Marco/Creature","Navigation");
            var presentation=Object.FindFirstObjectByType<ObjectMemoryPresentation>();
            var memory=Object.FindFirstObjectByType<FlashbackTelefono>().directorRecuerdo.GetComponent<MemoryAudioLink>();
            var player=movement.GetComponent<CreaturePlayerState>();if(!player)player=movement.gameObject.AddComponent<CreaturePlayerState>();
            // Keep the navigation root at unit scale, preserving every visual child's
            // world size when the team scales an imported creature on that root.
            Vector3 actorScale=ai.transform.localScale;
            if((actorScale-Vector3.one).sqrMagnitude>.00001f)
            {
                foreach(Transform child in ai.transform)
                {child.localPosition=Vector3.Scale(child.localPosition,actorScale);child.localScale=Vector3.Scale(child.localScale,actorScale);}
                ai.transform.localScale=Vector3.one;
            }
            player.movement=movement;player.interaction=movement.GetComponentInChildren<Interaccion>();
            player.flashlight=movement.GetComponentInChildren<Linterna>();
            player.flashlightLight=player.flashlight.GetComponent<Light>();player.creature=ai;
            player.presentation=presentation;player.memory=memory;
            ai.playerState=player;ai.jugador=movement.transform;ai.playerView=movement.GetComponentInChildren<Camera>();
            var oldRoute=GameObject.Find("Criatura · ruta y escondites");if(oldRoute)Object.DestroyImmediate(oldRoute);

            var nav=Object.FindFirstObjectByType<CreatureNavigation>();
            if(!nav)nav=new GameObject("Criatura · navegación del colegio").AddComponent<CreatureNavigation>();
            nav.enabled=false;
            var markups=new List<NavMeshBuildMarkup>{
                new NavMeshBuildMarkup{root=movement.transform,ignoreFromBuild=true},
                new NavMeshBuildMarkup{root=ai.transform,ignoreFromBuild=true},
                new NavMeshBuildMarkup{root=presentation.transform,ignoreFromBuild=true}};
            var sources=new List<NavMeshBuildSource>();
            var bounds=new Bounds(new Vector3(-7,1,-19),new Vector3(68,18,70));
            NavMeshBuilder.CollectSources(bounds,Physics.DefaultRaycastLayers & ~(1<<31),NavMeshCollectGeometry.PhysicsColliders,0,markups,sources);
            var settings=NavMesh.GetSettingsByIndex(0);
            settings.agentRadius=.32f;settings.agentHeight=2.05f;settings.agentClimb=.6f;settings.agentSlope=45;
            settings.overrideVoxelSize=true;settings.voxelSize=.08f;settings.minRegionArea=1;
            var baked=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);
            if(!baked)throw new InvalidOperationException("No se pudo hornear la navegación con los colisionadores del equipo");
            string dataPath=Folder+"/SchoolCreatureNav.asset";
            var data=AssetDatabase.LoadAssetAtPath<NavMeshData>(dataPath);
            if(data){EditorUtility.CopySerialized(baked,data);Object.DestroyImmediate(baked);EditorUtility.SetDirty(data);}
            else{data=baked;AssetDatabase.CreateAsset(data,dataPath);}
            nav.data=data;nav.enabled=true;nav.Reload();
            if(NavMesh.CalculateTriangulation().vertices.Length<30)throw new InvalidOperationException("La navegación del colegio quedó vacía");
            var route=new GameObject("Criatura · ruta y escondites").transform;
            Transform Point(string name,Vector3 wanted)
            {
                if(!NavMesh.SamplePosition(wanted,out var hit,2,NavMesh.AllAreas))throw new InvalidOperationException("Punto sin navegación: "+name+" "+wanted);
                var t=new GameObject(name).transform;t.SetParent(route);t.position=hit.position;return t;
            }
            // The old waypoints were outside the school after the team's map placement.
            // Preserve those objects, and bind the actor to two walkable corridor anchors.
            ai.puntosRecorrido=new[]{Point("Patrulla · corredor norte",new Vector3(-9.7f,-.5f,-35)),Point("Patrulla · corredor sur",new Vector3(-9.7f,-.5f,-8))};
            ai.blindSpawnPoints=new[]{ai.puntosRecorrido[0],ai.puntosRecorrido[1],Point("Aparición · aula",new Vector3(-15.5f,-.5f,-22)),Point("Aparición · corredor central",new Vector3(-9.7f,-.5f,-22))};
            var spawn=Point("Inicio de acecho",new Vector3(-9.7f,-.5f,-27));
            bool active=ai.gameObject.activeSelf;ai.gameObject.SetActive(false);
            ai.transform.position=spawn.position+Vector3.up;
            ai.transform.rotation=Quaternion.identity;
            var agent=ai.GetComponent<NavMeshAgent>();if(!agent)agent=ai.gameObject.AddComponent<NavMeshAgent>();
            agent.agentTypeID=settings.agentTypeID;agent.radius=.32f;agent.height=2.05f;agent.baseOffset=1;
            agent.speed=ai.velocidad;agent.angularSpeed=180;agent.acceleration=10;agent.stoppingDistance=.2f;
            agent.obstacleAvoidanceType=ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            ai.GetComponent<CapsuleCollider>().radius=.32f;
            ai.gameObject.SetActive(active);
            ConfigureAudio(ai,presentation.mix);
            CreateUI(player);
            AddHidingSpots(route);
            var finalGate=new GameObject("Persecución final · conectar ruta de azotea #38").AddComponent<CreatureFinalChaseGate>();
            finalGate.transform.SetParent(route);finalGate.creature=ai;finalGate.requiredGuilt=3;
            finalGate.requireTrigger=true; // No fake rooftop or unwinnable final chase before #38 exists.
            finalGate.GetComponent<BoxCollider>().isTrigger=true;finalGate.GetComponent<BoxCollider>().enabled=false;
            EditorUtility.SetDirty(ai);EditorUtility.SetDirty(player);EditorUtility.SetDirty(nav);
            EditorSceneManager.MarkSceneDirty(ai.gameObject.scene);EditorSceneManager.SaveOpenScenes();AssetDatabase.SaveAssets();
            Directory.CreateDirectory("../output/Creature-AI");
            File.WriteAllText("../output/Creature-AI/integration.txt","Nav sources="+sources.Count+" vertices="+NavMesh.CalculateTriangulation().vertices.Length+"\nPlayer="+movement.transform.position+" Actor="+ai.transform.position+"\n");
            Debug.Log("CREATURE_ENCOUNTER_INTEGRATED sources="+sources.Count+" vertices="+NavMesh.CalculateTriangulation().vertices.Length);
        }
        private static void AddHidingSpots(Transform parent)
        {
            // Use actual collider bounds, not missing renderer bounds or a new map layout.
            var allLockers=Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                .Where(c=>!c.isTrigger && c.name.ToLowerInvariant().Contains("locker")).ToArray();
            Directory.CreateDirectory("../output/Creature-AI");
            File.WriteAllLines("../output/Creature-AI/locker-colliders.txt",allLockers.Select(c=>c.name+" pos="+c.transform.position+" bounds="+c.bounds+" type="+c.GetType().Name));
            var lockers=allLockers.Where(c=>c.bounds.size.y>.7f && c.bounds.center.x>2 && c.bounds.center.z<1.5f)
                .GroupBy(c=>Mathf.RoundToInt((c.bounds.center.z+9.97f)/3.75f))
                .Select(row=>row.OrderBy(c=>c.bounds.center.z).First()).OrderBy(c=>c.bounds.center.z).ToArray();
            int count=0;
            foreach(var locker in lockers)
            {
                var b=locker.bounds;
                Vector3 center=b.center;
                // Hall-side interaction surface: choose the side nearest the adjacent corridor.
                Vector3 position=new Vector3(center.x,1,center.z-b.extents.z-.16f);
                var spot=new GameObject("Casilleros · ocultarse "+(++count));spot.transform.SetParent(parent);spot.transform.position=position;
                spot.tag="Interactable";
                var box=spot.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(1.5f,2.4f,.18f);
                spot.AddComponent<CreatureHidingSpot>();
                if(count>=4)break;
            }
            Debug.Log("CREATURE_HIDING_SPOTS "+count);
        }
        private static void ConfigureAudio(CriaturaIA ai,SchoolAudioDirector mix)
        {
            var threat=ai.GetComponent<CreatureThreatAudio>();if(!threat)threat=ai.gameObject.AddComponent<CreatureThreatAudio>();
            threat.creature=ai;
            // Audio belongs to the encounter, not to a particular visible model.
            // Keep existing sources when the old visual rig is disabled/replaced.
            var existing=threat.emitters??Array.Empty<SpatialSoundEmitter>();
            threat.emitters=existing.Where(e=>e).Distinct().ToArray();
            if(threat.emitters.Length==0)
                threat.emitters=Object.FindObjectsByType<SpatialSoundEmitter>(FindObjectsInactive.Include,FindObjectsSortMode.None)
                    .Where(e=>e.clips!=null && e.clips.Any(c=>c && c.name.StartsWith("creature_",StringComparison.Ordinal))).ToArray();
            AudioSource Source(string name,float volume)
            {
                var t=ai.transform.Find(name);if(!t){t=new GameObject(name).transform;t.SetParent(ai.transform,false);}
                var source=t.GetComponent<AudioSource>();if(!source)source=t.gameObject.AddComponent<AudioSource>();
                source.playOnAwake=false;source.spatialBlend=1;source.dopplerLevel=0;source.minDistance=1.2f;source.maxDistance=16;
                source.volume=volume;return source;
            }
            threat.warningSource=Source("Aviso de ataque",.45f);threat.footSource=Source("Pasos de la criatura",.28f);
            threat.warning=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Marco/Audio/Original/creature_cloth_drag.wav");
            threat.steps=Enumerable.Range(0,4).Select(i=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Marco/Audio/Curated/kenney_footstep_wood_"+i.ToString("000")+".wav")).ToArray();
            if(mix)
            {
                var channels=mix.channels.Where(c=>c!=null && c.source && c.source!=threat.warningSource && c.source!=threat.footSource).ToList();
                channels.Add(new SchoolAudioDirector.Channel{source=threat.warningSource,authoredVolume=.45f,bus=SchoolAudioDirector.Bus.Effects,foregroundInCinematics=true});
                channels.Add(new SchoolAudioDirector.Channel{source=threat.footSource,authoredVolume=.28f,bus=SchoolAudioDirector.Bus.Effects});
                mix.channels=channels.ToArray();PrefabUtility.RecordPrefabInstancePropertyModifications(mix);EditorUtility.SetDirty(mix);
            }
        }
        private static RectTransform Rect(Transform parent,string name,Vector2 anchor,Vector2 position,Vector2 size)
        {
            var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rt.SetParent(parent,false);
            rt.anchorMin=rt.anchorMax=anchor;rt.pivot=Vector2.zero;rt.anchoredPosition=position;rt.sizeDelta=size;return rt;
        }
        private static RectTransform Full(Transform parent,string name)
        {
            var rt=Rect(parent,name,Vector2.zero,Vector2.zero,Vector2.zero);rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;return rt;
        }
        private static Text Label(Transform parent,string name,string value,Vector2 anchor,Vector2 position,Vector2 size,int fontSize)
        {
            var text=Rect(parent,name,anchor,position,size).gameObject.AddComponent<Text>();
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=fontSize;text.color=new Color(.86f,.87f,.82f);
            text.alignment=TextAnchor.MiddleCenter;text.text=value;text.raycastTarget=false;return text;
        }
        private static Image Bar(Transform parent,string name,Vector2 anchor,Vector2 position)
        {
            var bg=Rect(parent,name,anchor,position,new Vector2(240,9)).gameObject.AddComponent<Image>();bg.color=new Color(.08f,.1f,.11f,.9f);bg.raycastTarget=false;
            var fill=Full(bg.transform,"Carga").gameObject.AddComponent<Image>();fill.color=new Color(.56f,.61f,.57f);fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.raycastTarget=false;return fill;
        }
        private static void CreateUI(CreaturePlayerState player)
        {
            foreach(var old in Object.FindObjectsByType<CreatureEncounterUI>(FindObjectsInactive.Include,FindObjectsSortMode.None))Object.DestroyImmediate(old.gameObject);
            var root=new GameObject("Criatura · encuentro y derrota",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=250;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
            var ui=root.AddComponent<CreatureEncounterUI>();ui.player=player;
            ui.healthGroup=Full(root.transform,"Salud").gameObject.AddComponent<CanvasGroup>();ui.healthGroup.blocksRaycasts=false;
            ui.healthFill=Bar(ui.healthGroup.transform,"Barra salud",Vector2.zero,new Vector2(40,40));
            Label(ui.healthGroup.transform,"Etiqueta","SALUD",Vector2.zero,new Vector2(40,52),new Vector2(240,24),16);
            ui.staminaGroup=Full(root.transform,"Resistencia").gameObject.AddComponent<CanvasGroup>();ui.staminaGroup.blocksRaycasts=false;
            ui.staminaFill=Bar(ui.staminaGroup.transform,"Barra resistencia",new Vector2(1,0),new Vector2(-280,40));
            Label(ui.staminaGroup.transform,"Etiqueta","RESISTENCIA",new Vector2(1,0),new Vector2(-280,52),new Vector2(240,24),16);
            ui.hurtShade=Full(root.transform,"Impacto suave").gameObject.AddComponent<Image>();ui.hurtShade.color=new Color(.14f,.16f,.17f,0);ui.hurtShade.raycastTarget=false;
            ui.hint=Label(root.transform,"Interacción","",new Vector2(.5f,0),new Vector2(-450,85),new Vector2(900,48),22);
            ui.ending=Full(root.transform,"Fin del encuentro").gameObject.AddComponent<CanvasGroup>();
            var bg=ui.ending.gameObject.AddComponent<Image>();bg.color=new Color(.015f,.019f,.023f,.96f);
            ui.endingTitle=Label(ui.ending.transform,"Título","",new Vector2(.5f,.5f),new Vector2(-520,80),new Vector2(1040,90),44);
            ui.endingCaption=Label(ui.ending.transform,"Mensaje","",new Vector2(.5f,.5f),new Vector2(-500,0),new Vector2(1000,65),23);
            Button Button(string name,string text,Vector2 position)
            {
                var rect=Rect(ui.ending.transform,name,new Vector2(.5f,.5f),position,new Vector2(250,60));
                var image=rect.gameObject.AddComponent<Image>();image.color=new Color(.13f,.17f,.18f);
                var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;
                Label(rect,"Texto",text,Vector2.zero,Vector2.zero,new Vector2(250,60),22);return button;
            }
            ui.retry=Button("Reintentar","Reintentar",new Vector2(-270,-100));ui.menu=Button("Menú","Volver al menú",new Vector2(20,-100));
            ui.ending.alpha=0;ui.ending.interactable=false;ui.ending.blocksRaycasts=false;
            if(!Object.FindFirstObjectByType<EventSystem>())new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        }
    }
}
