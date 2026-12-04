using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    // Exercises actual keyboard input in Play, not a duplicate movement implementation.
    [InitializeOnLoad]
    public static class CreatureInputReview
    {
        private const string Pending="Marco.CreatureInputReview";
        private static int stage,frame=-1,checks;
        private static double deadline;
        private static Keyboard keyboard;
        private static Key[] held=Array.Empty<Key>();
        private static CreaturePlayerState player;
        private static CriaturaIA ai;
        private static Vector3 initial;
        private static GameObject ceiling;
        private static NavMeshDataInstance navigation;
        static CreatureInputReview()
        {
            EditorApplication.playModeStateChanged+=state=>{
                if(state!=PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending,false))return;
                SessionState.EraseBool(Pending);deadline=EditorApplication.timeSinceStartup+1;EditorApplication.update+=Tick;
            };
        }
        public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");SessionState.SetBool(Pending,true);EditorApplication.EnterPlaymode();}
        private static void Check(bool pass,string name){if(!pass)throw new InvalidOperationException(name);checks++;Debug.Log("CREATURE_INPUT_PASS "+name);}
        private static void Keys(params Key[] keys){held=keys;}
        public static void FeedInput()
        {
            if(keyboard==null)return;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(held));InputSystem.Update();keyboard.MakeCurrent();
            if(Array.IndexOf(held,Key.LeftCtrl)>=0 || Array.IndexOf(held,Key.E)>=0)held=Array.Empty<Key>();
        }
        private static void Wait(float seconds){deadline=EditorApplication.timeSinceStartup+seconds;}
        private static void Tick()
        {
            if(frame==Time.frameCount)return;frame=Time.frameCount;if(EditorApplication.timeSinceStartup<deadline)return;
            try
            {
                switch(stage++)
                {
                    case 0:
                        player=Object.FindFirstObjectByType<CreaturePlayerState>();ai=player.creature;ai.enabled=false;
                        keyboard=InputSystem.AddDevice<Keyboard>();
                        InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
                        new GameObject("Input review driver").AddComponent<CreatureReviewInputDriver>();
                        Application.runInBackground=true;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                        var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(3000,-.25f,3000);floor.transform.localScale=new Vector3(200,.5f,200);
                        Relocate(ArenaSpawn());player.transform.rotation=Quaternion.identity;
                        Physics.SyncTransforms();
                        var sources=new List<NavMeshBuildSource>();var bounds=new Bounds(new Vector3(3000,1,3000),new Vector3(200,8,200));
                        NavMeshBuilder.CollectSources(bounds,Physics.DefaultRaycastLayers & ~(1<<31),NavMeshCollectGeometry.PhysicsColliders,0,
                            new List<NavMeshBuildMarkup>{new NavMeshBuildMarkup{root=player.transform,ignoreFromBuild=true}},sources);
                        var settings=NavMesh.GetSettingsByIndex(0);settings.agentRadius=.32f;settings.agentHeight=2.05f;
                        navigation=NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity));
                        initial=player.transform.position;Keys(Key.W,Key.LeftShift);Wait(.7f);break;
                    case 1:
                        Debug.Log("INPUT_DIAGNOSTIC shift="+keyboard.leftShiftKey.isPressed+" w="+keyboard.wKey.isPressed+" current="+(Keyboard.current==keyboard)+" enabled="+player.movement.enabled+" stamina="+player.movement.Stamina01);
                        Check(player.movement.IsSprinting && player.movement.Stamina01<.95f,"Shift y W activan esprint y consumen resistencia");
                        Check(Object.FindFirstObjectByType<PlayerAudioLink>().footsteps.CurrentGait==SurfaceFootsteps.Gait.Sprint,"Esprint real selecciona el perfil sonoro de carrera");
                        var delta=player.transform.position-initial;delta.y=0;
                        Check(delta.magnitude>player.movement.velocidad*.7f,"Esprint supera el desplazamiento caminando");
                        Wait(4.1f);break;
                    case 2:
                        Check(!player.movement.IsSprinting && player.movement.Stamina01<.35f,"Esprint se agota y exige recuperación");
                        Keys();Wait(2);break;
                    case 3:
                        Check(player.movement.Stamina01>.35f,"Reposo recupera resistencia");
                        Relocate(ArenaSpawn());
                        Check(player.movement.TrySetCrouched(true),"Controlador admite agacharse en suelo libre");Wait(.2f);break;
                    case 4:
                        Check(player.IsCrouched,"Postura agachada se mantiene durante el movimiento");Keys();
                        Check(Object.FindFirstObjectByType<PlayerAudioLink>().footsteps.CurrentGait==SurfaceFootsteps.Gait.Crouch,"Postura real selecciona pasos de sigilo");
                        ceiling=GameObject.CreatePrimitive(PrimitiveType.Cube);ceiling.transform.position=new Vector3(3000,2.15f,3000);ceiling.transform.localScale=new Vector3(3,.4f,3);Physics.SyncTransforms();
                        Check(!player.movement.TrySetCrouched(false) && player.IsCrouched,"Techo bajo impide ponerse de pie");
                        ceiling.SetActive(false);Physics.SyncTransforms();Check(player.movement.TrySetCrouched(false),"Sin techo puede volver a levantarse");
                        Keys();Wait(.1f);break;
                    case 5:
                        ai.Initialize();var agent=ai.GetComponent<NavMeshAgent>();agent.Warp(new Vector3(3000,0,3008));Physics.SyncTransforms();
                        ai.playerView.transform.rotation=Quaternion.identity;
                        Check(!ai.TryBlindTeleport(),"No se teletransporta mientras el jugador la está mirando");
                        agent.Warp(new Vector3(3020,0,3000));ai.blindSpawnPoints=Array.Empty<Transform>();ai.distanciaMinima=8;ai.distanciaDetras=12;Physics.SyncTransforms();
                        Check(ai.TryBlindTeleport(),"Aparición fuera de vista encuentra una posición navegable detrás");
                        var offset=ai.transform.position-player.transform.position;offset.y=0;
                        Check(Vector3.Dot(ai.playerView.transform.forward,offset.normalized)<-.2f && offset.magnitude>=8,"Aparición respeta dirección y distancia mínima");
                        player.Retry();Wait(2);break;
                    case 6:
                        player=Object.FindFirstObjectByType<CreaturePlayerState>();ai=player.creature;ai.enabled=false;
                        Collider target=null;
                        foreach(var spot in Object.FindObjectsByType<CreatureHidingSpot>(FindObjectsSortMode.None))
                        {
                            Relocate(spot.transform.position+new Vector3(0,-.04f,-1.3f));player.transform.rotation=Quaternion.identity;
                            var view=ai.playerView;view.transform.localRotation=Quaternion.identity;Physics.SyncTransforms();
                            Check(Physics.Raycast(view.transform.position,view.transform.forward,out var hit,2.5f) && hit.collider.GetComponent<CreatureHidingSpot>()==spot,"Raycast alcanza el frente de "+spot.name);
                            target=hit.collider;
                        }
                        Check(target,"Hay un escondite alcanzable para interactuar");
                        target.SendMessage("Interactuar",SendMessageOptions.RequireReceiver);Wait(.2f);break;
                    case 7:
                        Check(player.IsHiding,"Contrato Interactuar activa el escondite alcanzado por el raycast");Keys();Wait(.1f);break;
                    case 8:
                        player.LeaveHiding();Wait(.2f);break;
                    default:
                        Check(!player.IsHiding && player.movement.enabled,"Salir del escondite devuelve controles");
                        Debug.Log("CREATURE_INPUT_REVIEW_PASS checks="+checks);Finish(0);break;
                }
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        private static void Relocate(Vector3 position){var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=position;cc.enabled=true;}
        private static Vector3 ArenaSpawn()
        {
            var cc=player.GetComponent<CharacterController>();
            return new Vector3(3000,cc.height*Mathf.Abs(player.transform.lossyScale.y)*.5f-player.transform.TransformVector(cc.center).y+.02f,3000);
        }
        private static void Finish(int code){if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(navigation.valid)navigation.Remove();EditorApplication.update-=Tick;EditorApplication.Exit(code);}
    }
    [DefaultExecutionOrder(-10000)]
    public sealed class CreatureReviewInputDriver:MonoBehaviour
    {private void Update(){CreatureInputReview.FeedInput();}}
}
