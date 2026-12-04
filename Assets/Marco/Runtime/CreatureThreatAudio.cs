using UnityEngine;

namespace LoQueCallaste
{
    public sealed class CreatureThreatAudio : MonoBehaviour
    {
        public CriaturaIA creature;
        public AudioSource warningSource, footSource;
        public AudioClip warning;
        public AudioClip[] steps;
        public SpatialSoundEmitter[] emitters;
        private CriaturaIA.BehaviourState previous;
        private float stepClock;
        private Vector3 lastPosition;
        private bool paused;
        private bool warningWasPlaying, footWasPlaying;
        private Vector2[] originalIntervals;
        private bool[] emitterWasPlaying;
        private void OnEnable()
        {
            lastPosition=transform.position;
            originalIntervals=new Vector2[emitters==null?0:emitters.Length];
            emitterWasPlaying=new bool[originalIntervals.Length];
            for(int i=0;i<originalIntervals.Length;i++)if(emitters[i])originalIntervals[i]=emitters[i].interval;
        }
        private void Update()
        {
            if(!creature)return;
            bool freeze=Time.timeScale<=0;
            if(freeze!=paused)
            {
                paused=freeze;
                if(freeze){warningWasPlaying=warningSource&&warningSource.isPlaying;footWasPlaying=footSource&&footSource.isPlaying;if(warningWasPlaying)warningSource.Pause();if(footWasPlaying)footSource.Pause();}
                else {if(warningWasPlaying&&warningSource)warningSource.UnPause();if(footWasPlaying&&footSource)footSource.UnPause();}
                for(int i=0;i<emitterWasPlaying.Length;i++)if(emitters[i])
                {
                    var source=emitters[i].GetComponent<AudioSource>();
                    if(freeze){emitterWasPlaying[i]=source&&source.isPlaying;if(emitterWasPlaying[i])source.Pause();}
                    else if(source&&emitterWasPlaying[i])source.UnPause();
                }
            }
            Vector3 position=transform.position;float delta=Vector3.Distance(position,lastPosition);lastPosition=position;
            if(freeze)return;
            if(creature.playerState && creature.playerState.EncounterSuspended)
            {if(warningSource)warningSource.Stop();if(footSource)footSource.Stop();stepClock=0;return;}
            if(creature.State!=previous)
            {
                previous=creature.State;
                if(previous==CriaturaIA.BehaviourState.AttackWarning && warningSource && warning)warningSource.PlayOneShot(warning,.85f);
            }
            bool pursuit=creature.State==CriaturaIA.BehaviourState.Chasing;
            for(int i=0;i<originalIntervals.Length;i++)if(emitters[i])
                emitters[i].interval=originalIntervals[i]/Mathf.Max(1,1+creature.Guilt*.18f+(pursuit?.65f:0));
            if(delta>2){stepClock=0;return;}
            if(delta<.002f||creature.State==CriaturaIA.BehaviourState.AttackWarning)return;
            stepClock+=delta;
            if(stepClock<.55f || !footSource || steps==null || steps.Length==0)return;
            stepClock%=.55f;
            var clip=steps[Random.Range(0,steps.Length)];
            if(clip){footSource.pitch=Random.Range(.89f,.99f);footSource.PlayOneShot(clip,.75f);}
        }
        private void LateUpdate()
        {
            // Follow the live AI root even when Unspoken_Effigy and its visual
            // animation component are disabled in favour of MonsterPSX.
            if(emitters==null)return;
            foreach(var emitter in emitters)if(emitter)emitter.transform.position=transform.position+Vector3.up*.5f;
        }
        private void OnDisable()
        {
            if(warningSource)warningSource.Stop();if(footSource)footSource.Stop();
            for(int i=0;originalIntervals!=null&&i<originalIntervals.Length;i++)if(emitters[i])emitters[i].interval=originalIntervals[i];
        }
    }
}
