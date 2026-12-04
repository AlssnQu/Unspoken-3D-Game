using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    [InitializeOnLoad]
    public static class CreatureBehaviourReview
    {
        private const string Pending="Marco.CreatureBehaviourReview";
        private static CriaturaIA ai;
        private static CreaturePlayerState player;
        private static NavMeshAgent agent;
        private static GameObject wall;
        private static CreatureHidingSpot spot;
        private static NavMeshDataInstance arenaNav;
        private static Vector3 initial;
        private static int stage,frame=-1,checks;
        private static double deadline;
        private static bool movingToExit;
        private static readonly List<string> results=new List<string>();
        static CreatureBehaviourReview()
        {
            EditorApplication.playModeStateChanged+=state=>{
                if(state!=PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending,false))return;
                SessionState.EraseBool(Pending);deadline=EditorApplication.timeSinceStartup+1;
                EditorApplication.update+=Tick;
            };
        }
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");
            SessionState.SetBool(Pending,true);EditorApplication.EnterPlaymode();
        }
        private static void Check(bool ok,string name)
        {if(!ok)throw new InvalidOperationException(name);checks++;results.Add(name);Debug.Log("CREATURE_BEHAVIOUR_PASS "+name);}
        private static void Tick()
        {
            if(frame==Time.frameCount)return;frame=Time.frameCount;
            if(movingToExit && player && player.Outcome==CreaturePlayerState.RunOutcome.Playing)
                player.GetComponent<CharacterController>().Move(Vector3.forward*2*Time.deltaTime);
            if(EditorApplication.timeSinceStartup<deadline)return;
            try
            {
                switch(stage++)
                {
                    case 0:
                        ai=Object.FindFirstObjectByType<CriaturaIA>();player=Object.FindFirstObjectByType<CreaturePlayerState>();agent=ai.GetComponent<NavMeshAgent>();
                        Check(ai.NavigationReady,"Agente sobre navegación horneada en Example");
                        Check(ai.jugador==player.transform && ai.playerState==player,"Jugador real vinculado a la IA");
                        Check(player.Health==100 && player.Outcome==CreaturePlayerState.RunOutcome.Playing,"Partida inicia con salud completa");
                        Check(ai.puntosRecorrido.Length==2 && ai.puntosRecorrido.All(p=>p),"Dos anclas de patrulla del colegio");
                        var path=new NavMeshPath();
                        Check(agent.CalculatePath(ai.puntosRecorrido[1].position,path) && path.status==NavMeshPathStatus.PathComplete,"Patrulla con ruta completa");
                        Check(NavMesh.CalculatePath(agent.nextPosition,player.transform.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,"Ruta del colegio conecta criatura y jugador");
                        Check(!Object.FindFirstObjectByType<CreatureFinalChaseGate>().TryBegin(),"Sin salida definida no inicia una persecución final imposible");
                        Check(Object.FindObjectsByType<CreatureHidingSpot>(FindObjectsSortMode.None).Length>=2,"Escondites interactivos colocados en el colegio");
                        var threat=ai.GetComponent<CreatureThreatAudio>();
                        Check(threat && threat.warning && threat.warningSource && threat.footSource && threat.steps.Length>=4 && threat.steps.All(c=>c),"Aviso y pasos tienen recursos de audio incluidos");
                        Check(threat.warningSource.spatialBlend==1 && threat.footSource.spatialBlend==1,"Aviso y pasos se localizan en audio 3D");
                        var model=ai.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="MonsterPSX");
                        var legacy=ai.GetComponentInChildren<CreatureVisualMotion>(true);
                        Check(model && model.gameObject.activeInHierarchy && legacy && !legacy.gameObject.activeSelf,"MonsterPSX activo y figura anterior desactivada");
                        Check(threat.emitters.Length==2 && threat.emitters.All(e=>e && e.gameObject.activeInHierarchy),"Respiración y roce están asignados fuera del modelo desactivado");
                        Check((ai.transform.localScale-Vector3.one).sqrMagnitude<.00001f,"Raíz de navegación a escala unitaria");
                        initial=ai.transform.position;deadline=EditorApplication.timeSinceStartup+.8;break;
                    case 1:
                        Check(ai.State==CriaturaIA.BehaviourState.Stalking,"Con culpa cero conserva el acecho inicial");
                        Check(Vector3.Distance(initial,ai.transform.position)>.1f,"Patrulla se desplaza por la navegación real");
                        Check(ai.GetComponent<CreatureThreatAudio>().emitters.All(e=>Vector3.Distance(e.transform.position,ai.transform.position+Vector3.up*.5f)<.1f),"Audio sigue la criatura nueva sin depender del rig anterior");
                        BuildArena();deadline=EditorApplication.timeSinceStartup+.3;break;
                    case 2:
                        Check(ai.NavigationReady,"Agente se coloca en el recinto de pruebas");
                        FacePlayer();NivelCulpa.instancia.SubirCulpa();ai.Tick(1);
                        Check(!ai.EvaluateVisibility() && ai.State!=CriaturaIA.BehaviourState.Chasing,"Pared bloquea visión y reconocimiento");
                        wall.SetActive(false);Physics.SyncTransforms();ai.transform.rotation=Quaternion.LookRotation(ai.transform.position-player.transform.position);
                        Check(!ai.EvaluateVisibility(),"Jugador detrás queda fuera del cono visual");
                        FacePlayer();Check(ai.EvaluateVisibility(),"Jugador visible dentro del cono");
                        ai.Tick(.8f);Check(ai.State==CriaturaIA.BehaviourState.Chasing,"Reconocimiento inicia persecución con culpa");
                        wall.SetActive(true);Physics.SyncTransforms();ai.Tick(.1f);
                        Check(agent.path.corners.Length>=3,"Ruta rodea el obstáculo en lugar de atravesarlo");
                        initial=ai.transform.position;deadline=EditorApplication.timeSinceStartup+.8;break;
                    case 3:
                        Check(Vector3.Distance(initial,ai.transform.position)>.2f,"Persecución produce movimiento real");
                        Check(!Physics.ComputePenetration(ai.GetComponent<CapsuleCollider>(),ai.transform.position,ai.transform.rotation,
                            wall.GetComponent<Collider>(),wall.transform.position,wall.transform.rotation,out _,out _),"Cuerpo no atraviesa la pared durante el recorrido");
                        WarpNear();FacePlayer();ai.Tick(2);
                        Check(ai.State==CriaturaIA.BehaviourState.AttackWarning && player.Health==100,"Anuncio de ataque concede tiempo para reaccionar");
                        ai.Tick(.2f);Check(player.Health==100,"Aviso no causa daño inmediato");
                        var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="Review attack cover";blocker.transform.position=new Vector3(2004,1.5f,1999.5f);blocker.transform.localScale=new Vector3(1,3,.2f);
                        Physics.SyncTransforms();ai.Tick(1);Check(player.Health==100,"Cobertura cancela el impacto y bloquea daño a través de paredes");
                        blocker.SetActive(false);Physics.SyncTransforms();FacePlayer();ai.Tick(1);ai.Tick(1);
                        Check(player.Health==65,"Impacto confirmado aplica exactamente 35 de daño");
                        ai.Tick(10);Check(player.Health==65,"Inmunidad impide daño acumulado en el mismo instante");
                        agent.ResetPath();agent.Warp(new Vector3(1997,0,2005));deadline=EditorApplication.timeSinceStartup+.2;break;
                    case 4:
                        ai.transform.rotation=Quaternion.LookRotation(ai.transform.position-player.transform.position);
                        spot=new GameObject("Review hiding spot").AddComponent<CreatureHidingSpot>();spot.transform.position=player.transform.position;
                        var cc=player.GetComponent<CharacterController>();float foot=cc.bounds.min.y;
                        Check(player.EnterHiding(spot),"Puede ocultarse sin que la criatura vea la entrada");
                        Check(player.IsConcealed && !player.movement.enabled && !player.FlashlightVisible,"Ocultación inmoviliza y apaga la linterna");
                        Check(Mathf.Abs(cc.bounds.min.y-foot)<.01f,"Agacharse conserva los pies sobre el suelo");
                        FacePlayer();Check(!ai.EvaluateVisibility(),"Escondite no descubierto rompe la detección");
                        player.LeaveHiding();Check(!player.IsHiding && !player.IsCrouched,"Salir restaura la postura anterior");
                        agent.Warp(new Vector3(2004,0,1996));FacePlayer();Physics.SyncTransforms();
                        Check(ai.EvaluateVisibility(),"Línea de visión válida antes de entrar observado");
                        Check(player.EnterHiding(spot) && player.HidingCompromised && !player.IsConcealed,"Si ve la entrada, el escondite queda comprometido");player.LeaveHiding();
                        Time.timeScale=0;initial=ai.transform.position;ai.Tick(1);
                        Check(ai.State==CriaturaIA.BehaviourState.Suspended && ai.transform.position==initial,"Pausa detiene el encuentro");
                        Check(!player.TakeDamage(100),"No recibe daño en pausa");Time.timeScale=1;
                        deadline=EditorApplication.timeSinceStartup+1.7;break;
                    case 5:
                        player.presentation.PlayNotes();Check(!player.EncounterSuspended,"Inspección de notas mantiene la vulnerabilidad del GDD");
                        Check(player.TakeDamage(1),"Puede recibir daño durante una inspección en el mundo");player.presentation.StopPresentation();
                        player.presentation.PlayFlashlight();Check(player.EncounterSuspended && !player.TakeDamage(100),"Presentación inicial protegida sin romper controles");
                        ai.Tick(.1f);Check(ai.State==CriaturaIA.BehaviourState.Suspended,"Presentación inicial suspende también el movimiento enemigo");player.presentation.StopPresentation();
                        var exitObj=new GameObject("Review final exit");exitObj.transform.position=new Vector3(2004,.1f,2002);
                        var exitBox=exitObj.AddComponent<BoxCollider>();exitBox.isTrigger=true;exitBox.size=new Vector3(1,3,1);exitBox.center=Vector3.up;
                        var exit=exitObj.AddComponent<CreatureEscapeExit>();
                        var gate=new GameObject("Review final chase gate").AddComponent<CreatureFinalChaseGate>();gate.creature=ai;gate.exit=exit;
                        Check(!gate.TryBegin(),"Persecución final exige el progreso mínimo");NivelCulpa.instancia.nivelCulpa=3;
                        Check(gate.TryBegin() && ai.FinalChaseActive,"Ruta y progreso válidos activan persecución final");
                        movingToExit=true;deadline=EditorApplication.timeSinceStartup+1.7;break;
                    case 6:
                        movingToExit=false;Check(player.Outcome==CreaturePlayerState.RunOutcome.Escaped,"Cruzar físicamente la salida termina la persecución");
                        var ui=Object.FindFirstObjectByType<CreatureEncounterUI>();Check(ui.ending.alpha==1 && ui.ending.blocksRaycasts,"Salida muestra interfaz terminal operativa");
                        ui.retry.onClick.Invoke();deadline=EditorApplication.timeSinceStartup+2;break;
                    case 7:
                        player=Object.FindFirstObjectByType<CreaturePlayerState>();ai=player.creature;
                        Check(player.Health==100 && player.Outcome==CreaturePlayerState.RunOutcome.Playing && NivelCulpa.instancia.nivelCulpa==0,"Reintentar recarga Example y limpia salud y culpa");
                        Check(ai.NavigationReady,"Navegación continúa válida después de reiniciar");
                        if(arenaNav.valid)arenaNav.Remove();
                        ai.enabled=false;player.hurtImmunitySeconds=.1f;
                        Check(player.TakeDamage(35) && player.Health==65,"Primer golpe de una nueva partida");deadline=EditorApplication.timeSinceStartup+.2;break;
                    case 8:
                        Check(player.TakeDamage(35) && player.Health==30,"Segundo golpe conserva salud positiva");deadline=EditorApplication.timeSinceStartup+.2;break;
                    case 9:
                        player.presentation.PlayNotes();
                        Check(player.TakeDamage(35) && player.Health==0 && player.Outcome==CreaturePlayerState.RunOutcome.Defeated,"Tres golpes producen derrota y salud limitada a cero");
                        Check(!player.presentation.IsPlaying,"Derrota cancela inspección sin devolver controles por error");
                        Check(!player.movement.enabled && !player.interaction.enabled,"Derrota bloquea movimiento e interacción");
                        var ending=Object.FindFirstObjectByType<CreatureEncounterUI>();Check(ending.ending.alpha==1 && ending.retry && ending.menu,"Derrota ofrece reintento y regreso al menú");
                        deadline=EditorApplication.timeSinceStartup+.3;break;
                    case 10:
                        var terminal=Object.FindFirstObjectByType<CreatureEncounterUI>();CaptureEnding(terminal);
                        terminal.retry.onClick.Invoke();deadline=EditorApplication.timeSinceStartup+2;break;
                    default:
                        player=Object.FindFirstObjectByType<CreaturePlayerState>();
                        Check(player.Health==100 && player.movement.enabled && player.Outcome==CreaturePlayerState.RunOutcome.Playing,"Reinicio tras derrota devuelve una partida jugable");
                        Directory.CreateDirectory("../output/Creature-AI");File.WriteAllLines("../output/Creature-AI/behaviour-checks.txt",results);
                        Debug.Log("CREATURE_BEHAVIOUR_REVIEW_PASS checks="+checks);EditorApplication.update-=Tick;EditorApplication.Exit(0);break;
                }
            }
            catch(Exception error){Time.timeScale=1;Debug.LogException(error);EditorApplication.update-=Tick;EditorApplication.Exit(1);}
        }
        private static void BuildArena()
        {
            ai.enabled=false;player.movement.enabled=false;
            var cc=player.GetComponent<CharacterController>();
            float standingY=cc.height*Mathf.Abs(player.transform.lossyScale.y)*.5f-player.transform.TransformVector(cc.center).y+.02f;
            cc.enabled=false;player.transform.position=new Vector3(2004,standingY,2000);cc.enabled=true;
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Review floor";floor.transform.position=new Vector3(2000,-.25f,2000);floor.transform.localScale=new Vector3(30,.5f,30);
            wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Review occlusion wall";wall.transform.position=new Vector3(2000,1.5f,2000);wall.transform.localScale=new Vector3(.5f,3,6);
            Physics.SyncTransforms();
            var settings=NavMesh.GetSettingsByIndex(0);settings.agentRadius=.32f;settings.agentHeight=2.05f;settings.overrideVoxelSize=true;settings.voxelSize=.08f;
            var bounds=new Bounds(new Vector3(2000,1,2000),new Vector3(30,8,30));var sources=new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(bounds,Physics.DefaultRaycastLayers & ~(1<<31),NavMeshCollectGeometry.PhysicsColliders,0,
                new List<NavMeshBuildMarkup>{new NavMeshBuildMarkup{root=player.transform,ignoreFromBuild=true},new NavMeshBuildMarkup{root=ai.transform,ignoreFromBuild=true}},sources);
            Check(sources.Count==2,"Recinto aislado de la geometría y terreno del colegio");
            arenaNav=NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity));
            agent.Warp(new Vector3(1996,0,2000));agent.ResetPath();ai.puntosRecorrido=Array.Empty<Transform>();ai.Initialize();
            ai.sightMemorySeconds=.5f;ai.searchSeconds=.6f;
        }
        private static void FacePlayer(){var d=player.transform.position-ai.transform.position;d.y=0;if(d.sqrMagnitude>.01f)ai.transform.rotation=Quaternion.LookRotation(d);}
        private static void WarpNear(){agent.ResetPath();agent.Warp(new Vector3(2004,0,1998.9f));Physics.SyncTransforms();}
        private static void CaptureEnding(CreatureEncounterUI ui)
        {
            var canvas=ui.GetComponent<Canvas>();var camera=player.creature.playerView;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;Canvas.ForceUpdateCanvases();
            var rt=new RenderTexture(1280,720,24);var old=camera.targetTexture;camera.targetTexture=rt;camera.Render();var active=RenderTexture.active;RenderTexture.active=rt;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();
            Directory.CreateDirectory("../output/Creature-AI");File.WriteAllBytes("../output/Creature-AI/derrota.png",image.EncodeToPNG());
            camera.targetTexture=old;RenderTexture.active=active;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(image);canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        }
    }
}
