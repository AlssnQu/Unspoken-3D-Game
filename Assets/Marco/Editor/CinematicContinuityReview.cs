using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using Object=UnityEngine.Object;

namespace LoQueCallaste.Editor
{
    [InitializeOnLoad]
    public static class CinematicContinuityReview
    {
        private const string Pending="Marco.CinematicContinuityReview";
        private static ObjectMemoryPresentation presentation;
        private static MemoryAudioLink memory;
        private static PhoneDialogueSubtitles subtitles;
        private static SchoolAudioDirector mix;
        private static AudioSource fluorescent;
        private static double deadline,time;
        private static float alpha,focus;
        private static int stage,checks,frame=-1,textCount;
        private static string line;
        static CinematicContinuityReview()
        {
            EditorApplication.playModeStateChanged+=state=>{
                if(state!=PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending,false))return;
                SessionState.EraseBool(Pending);Wait(1);EditorApplication.update+=Tick;
            };
        }
        public static void Run(){EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");SessionState.SetBool(Pending,true);EditorApplication.EnterPlaymode();}
        private static void Wait(float seconds){deadline=EditorApplication.timeSinceStartup+seconds;}
        private static void Check(bool pass,string name){if(!pass)throw new InvalidOperationException(name);checks++;Debug.Log("CONTINUITY_PASS "+name);}
        private static void Tick()
        {
            if(frame==Time.frameCount)return;frame=Time.frameCount;if(EditorApplication.timeSinceStartup<deadline)return;
            try
            {
                switch(stage++)
                {
                    case 0:
                        presentation=Object.FindFirstObjectByType<ObjectMemoryPresentation>();mix=presentation.mix;
                        fluorescent=mix.channels.Single(c=>c!=null && c.source && c.source.clip && c.source.clip.name=="fluorescentstart").source;
                        Check(fluorescent.spatialBlend==1 && fluorescent.maxDistance==12 && fluorescent.GetComponent<SimpleAudioOcclusion>(),"Fluorescente del equipo localizado con oclusión y alcance limitado");
                        float previousAmbience=mix.Ambience;mix.SetAmbience(0);
                        Check(fluorescent.volume==0,"Categoría ambiente regula también el fluorescente nuevo");mix.SetAmbience(previousAmbience);
                        mix.SetSourceEnvelope(presentation.foley,.7f);presentation.PlayNotes();
                        Check(mix.GetSourceEnvelope(presentation.foley)==0,"Entrada de foley comienza sin salto de ganancia");Wait(.4f);break;
                    case 1:
                        Check(fluorescent.volume<.2f*mix.Master*mix.Ambience,"Fluorescente cede presencia durante la inspección");
                        Check(Mathf.Abs(mix.GetSourceEnvelope(presentation.foley)-.7f)<.001f,"Envolvente respeta la ganancia previa del canal");
                        presentation.StopPresentation();Check(Mathf.Abs(mix.GetSourceEnvelope(presentation.foley)-.7f)<.001f,"Cancelar restaura la envolvente externa");
                        mix.SetSourceEnvelope(presentation.foley,1);
                        presentation.PlayFlashlight();Wait(.12f);break;
                    case 2:
                        Time.timeScale=0;Wait(.25f);break;
                    case 3:
                        focus=mix.FocusBlend;Check(!mix.transitionSource.isPlaying,"Motivo de transición se pausa con la imagen");Wait(.35f);break;
                    case 4:
                        Check(Mathf.Approximately(focus,mix.FocusBlend),"Mezcla de ambiente no cambia durante pausa");Time.timeScale=1;
                        presentation.StopPresentation();
                        Check(mix.GetSourceEnvelope(presentation.foley)==1 && mix.GetSourceEnvelope(presentation.voice)==1,"Cancelar libera las ganancias temporales");
                        memory=presentation.teamPhoneDirector.GetComponent<MemoryAudioLink>();subtitles=Object.FindFirstObjectByType<PhoneDialogueSubtitles>();
                        presentation.teamPhoneDirector.Play();Wait(3);break;
                    case 5:
                        Check(memory.IsPresenting && subtitles.group.alpha>0 && subtitles.subtitle.text.Length>0,"Recuerdo inicia con subtítulos originales");
                        Time.timeScale=0;Wait(.25f);break;
                    case 6:
                        Check(memory.IsPausedByGame && presentation.teamPhoneDirector.state==PlayState.Paused,"Timeline se pausa sin completar el recuerdo");
                        time=presentation.teamPhoneDirector.time;alpha=memory.fade.alpha;line=subtitles.subtitle.text;
                        textCount=subtitles.subtitle.GetComponent<TextRevealAudio>().PlayCount;Wait(.5f);break;
                    case 7:
                        Check(Math.Abs(presentation.teamPhoneDirector.time-time)<.001,"Tiempo narrativo permanece detenido");
                        Check(Mathf.Approximately(memory.fade.alpha,alpha),"Fundido no avanza durante pausa");
                        Check(subtitles.subtitle.text==line && subtitles.group.alpha>0,"Subtítulo se conserva al pausar");
                        Check(NivelCulpa.instancia.nivelCulpa==0,"Pausar no dispara la finalización ni aumenta culpa");Time.timeScale=1;Wait(.3f);break;
                    case 8:
                        Check(presentation.teamPhoneDirector.state==PlayState.Playing && presentation.teamPhoneDirector.time>time,"Timeline reanuda desde su posición");
                        Check(subtitles.subtitle.GetComponent<TextRevealAudio>().PlayCount==textCount,"Reanudar no repite el sonido del mismo subtítulo");
                        presentation.teamPhoneDirector.Stop();Wait(.8f);break;
                    case 9:
                        Check(!memory.IsPresenting && memory.fade.alpha==0,"Salida de recuerdo termina el fundido y libera controles");
                        Check(NivelCulpa.instancia.nivelCulpa==1,"El recuerdo incrementa culpa una sola vez al finalizar");
                        presentation.PlayNotes();Wait(presentation.shots[2].duration-.14f);break;
                    case 10:
                        Check(presentation.IsPlaying && mix.GetSourceEnvelope(presentation.foley)<.8f,"Foley se desvanece antes de retirar el objeto");Wait(.4f);break;
                    default:
                        Check(!presentation.IsPlaying && mix.GetSourceEnvelope(presentation.foley)==1,"Salida natural restaura las ganancias del juego");
                        Debug.Log("CONTINUITY_REVIEW_PASS checks="+checks);Finish(0);break;
                }
            }
            catch(Exception error){Debug.LogException(error);Finish(1);}
        }
        private static void Finish(int code){Time.timeScale=1;if(presentation)presentation.StopPresentation();EditorApplication.update-=Tick;EditorApplication.Exit(code);}
    }
}
