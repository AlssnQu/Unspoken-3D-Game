using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    [InitializeOnLoad]
    public static class SpatialPresentationPolishReview
    {
        private const string Pending="Marco.SpatialPresentationPolish";
        private static int stage,checks,frame=-1,count;
        private static double deadline;
        private static SurfaceFootsteps feet;
        private static AudioSource source;
        private static SimpleAudioOcclusion occlusion;
        private static AudioLowPassFilter filter;
        private static GameObject wall;
        private static ObjectMemoryPresentation presentation;
        private static float secondAt;
        private static float pausedCutoff;
        static SpatialPresentationPolishReview()
        {
            EditorApplication.playModeStateChanged+=state=>{
                if(state!=PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending,false))return;
                SessionState.EraseBool(Pending);Wait(1);EditorApplication.update+=Tick;
            };
        }
        public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");SessionState.SetBool(Pending,true);EditorApplication.EnterPlaymode();}
        private static void Check(bool pass,string name){if(!pass)throw new InvalidOperationException(name);checks++;Debug.Log("SPATIAL_POLISH_PASS "+name);}
        private static void Wait(float seconds){deadline=EditorApplication.timeSinceStartup+seconds;}
        private static void Tick()
        {
            if(frame==Time.frameCount)return;frame=Time.frameCount;if(EditorApplication.timeSinceStartup<deadline)return;
            try
            {
                switch(stage++)
                {
                    case 0:
                        var real=Object.FindFirstObjectByType<SurfaceFootsteps>();
                        var surfaces=Object.FindObjectsByType<FootstepSurface>(FindObjectsSortMode.None);
                        Check(surfaces.Any(s=>s.surface==SchoolSurface.Tile) && surfaces.Any(s=>s.surface==SchoolSurface.Wood),"Colegio tiene marcadores reales de baldosa y madera");
                        var wood=surfaces.First(s=>s.surface==SchoolSurface.Wood).GetComponent<Collider>();
                        Check(wood && Physics.Raycast(wood.bounds.center+Vector3.up*(wood.bounds.extents.y+.15f),Vector3.down,out var floor,.4f,Physics.DefaultRaycastLayers & ~(1<<31),QueryTriggerInteraction.Ignore)
                            && floor.collider.GetComponentInParent<FootstepSurface>().surface==SchoolSurface.Wood,"Raycast de suelo identifica la madera colocada");
                        feet=new GameObject("Review footsteps").AddComponent<SurfaceFootsteps>();source=feet.GetComponent<AudioSource>();source.volume=.02f;
                        feet.tileClips=real.tileClips;feet.woodClips=real.woodClips;
                        feet.SetLocomotion(false,false);Check(feet.PlayStep(SchoolSurface.Tile),"Paso de caminar usa grabación incluida");float walk=feet.LastStepGain;
                        feet.SetLocomotion(true,true);Check(feet.CurrentGait==SurfaceFootsteps.Gait.Crouch && feet.PlayStep(SchoolSurface.Wood),"Agachado tiene prioridad y cambia a madera");
                        Check(feet.LastStepGain<walk*.5f,"Agachado reduce claramente la intensidad del paso");
                        feet.SetLocomotion(false,true);Check(feet.PlayStep(SchoolSurface.Wood) && feet.LastStepGain>walk,"Esprint aumenta la presencia frente a caminar");
                        Check(Mathf.Approximately(source.volume,.02f),"Ganancia del paso no sobrescribe el volumen de categoría");
                        count=feet.StepCount;for(int i=0;i<12;i++)feet.Advance(.5f,true,SchoolSurface.Tile);
                        Check(feet.StepCount==count,"Cadencia impide una ráfaga de pasos en un mismo instante");
                        Wait(.4f);break;
                    case 1:
                        Check(feet.Advance(.5f,true,SchoolSurface.Tile),"Cadencia permite el siguiente paso tras su intervalo");
                        Check(!feet.Advance(0,true,SchoolSurface.Tile) && !feet.Advance(.5f,false,SchoolSurface.Tile),"No suena parado ni en el aire");
                        Time.timeScale=0;Wait(.15f);break;
                    case 2:
                        Check(!source.isPlaying && !feet.PlayStep(SchoolSurface.Wood),"Pausa detiene las colas y bloquea pasos nuevos");Time.timeScale=1;
                        BuildOcclusion();occlusion.RefreshOcclusion();Check(occlusion.OcclusionAmount==1,"Pared completa bloquea las tres trayectorias");Wait(.5f);break;
                    case 3:
                        Check(filter.cutoffFrequency<2000,"Sonido tras pared llega al filtrado grave");
                        wall.transform.localScale=new Vector3(.08f,4,.2f);Physics.SyncTransforms();occlusion.RefreshOcclusion();
                        Check(occlusion.OcclusionAmount>0 && occlusion.OcclusionAmount<1,"Borde estrecho produce oclusión parcial");Wait(.4f);break;
                    case 4:
                        Check(filter.cutoffFrequency>2000 && filter.cutoffFrequency<21000,"Oclusión parcial mantiene un timbre intermedio");
                        wall.GetComponent<Collider>().isTrigger=true;occlusion.RefreshOcclusion();Check(occlusion.OcclusionAmount==0,"Triggers y propia luminaria no amortiguan el sonido");Wait(.5f);break;
                    case 5:
                        Check(filter.cutoffFrequency>21000,"Sin pared recupera el timbre abierto");
                        wall.GetComponent<Collider>().isTrigger=false;wall.layer=31;occlusion.RefreshOcclusion();Check(occlusion.OcclusionAmount==0,"Capa de utilería cinematográfica queda fuera de la oclusión");
                        wall.layer=0;occlusion.RefreshOcclusion();Time.timeScale=0;pausedCutoff=filter.cutoffFrequency;Wait(.3f);break;
                    case 6:
                        Check(Mathf.Abs(filter.cutoffFrequency-pausedCutoff)<.1f,"Filtrado no avanza durante la pausa");Time.timeScale=1;occlusion.enabled=false;
                        Check(Mathf.Abs(filter.cutoffFrequency-22000)<5,"Desactivar restaura el filtro original");
                        presentation=Object.FindFirstObjectByType<ObjectMemoryPresentation>();presentation.PlayNotes();
                        var shot=presentation.shots[2];secondAt=shot.revealAt+.6f+shot.firstVoice.length+.35f;Wait(.1f);break;
                    case 7:
                        if(presentation.ElapsedSeconds<secondAt-.12f){stage=7;Wait(.01f);break;}
                        Check(presentation.caption.text==presentation.shots[2].caption && presentation.caption.color.a<.7f,"Primera frase se desvanece antes del cambio");Wait(.25f);break;
                    case 8:
                        Check(presentation.caption.text==presentation.shots[2].secondCaption && presentation.caption.color.a<1,"Segunda frase entra gradualmente");Wait(.5f);break;
                    default:
                        Check(presentation.caption.color.a>.95f,"Frase completa recupera legibilidad");
                        Debug.Log("SPATIAL_PRESENTATION_REVIEW_PASS checks="+checks);Finish(0);break;
                }
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        private static void BuildOcclusion()
        {
            var fixture=GameObject.CreatePrimitive(PrimitiveType.Cube);fixture.transform.position=new Vector3(4000,2,4000.2f);fixture.transform.localScale=new Vector3(.2f,.2f,.1f);
            var emitter=new GameObject("Review occlusion");emitter.transform.SetParent(fixture.transform);emitter.transform.position=new Vector3(4000,2,4000);
            emitter.AddComponent<AudioSource>();filter=emitter.AddComponent<AudioLowPassFilter>();filter.cutoffFrequency=22000;occlusion=emitter.AddComponent<SimpleAudioOcclusion>();
            var listener=GameObject.CreatePrimitive(PrimitiveType.Sphere);listener.transform.position=new Vector3(4000,2,4006);occlusion.listener=listener.transform;
            occlusion.obstacles=Physics.DefaultRaycastLayers & ~(1<<31);
            wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=new Vector3(4000,2,4003);wall.transform.localScale=new Vector3(4,4,.2f);Physics.SyncTransforms();
        }
        private static void Finish(int code){Time.timeScale=1;if(presentation)presentation.StopPresentation();EditorApplication.update-=Tick;EditorApplication.Exit(code);}
    }
}
