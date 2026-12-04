using UnityEngine;

namespace LoQueCallaste
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class SurfaceFootsteps : MonoBehaviour
    {
        public enum Gait { Walk, Crouch, Sprint }
        public AudioClip[] tileClips;
        public AudioClip[] woodClips;
        [Min(.2f)] public float metresPerStep=1.1f;
        public SchoolSurface LastSurface { get; private set; }
        public Gait CurrentGait { get; private set; }
        public float LastStepGain { get; private set; }
        public int StepCount { get; private set; }
        private AudioSource source;
        private float distance;
        private AudioClip previous;
        private float nextStepAt;
        private bool pausedByGame;
        private void Awake() { source=GetComponent<AudioSource>(); }
        private void OnDisable() { distance=0;nextStepAt=0;pausedByGame=false;if(source)source.Stop(); }
        private void Update()
        {
            if(Time.timeScale<=0 && !pausedByGame && source && source.isPlaying){source.Pause();pausedByGame=true;}
            else if(Time.timeScale>0 && pausedByGame){if(source)source.UnPause();pausedByGame=false;}
        }
        public void SetLocomotion(bool crouched,bool sprinting)
        {CurrentGait=crouched?Gait.Crouch:sprinting?Gait.Sprint:Gait.Walk;}
        public bool Advance(float metres,bool grounded,SchoolSurface surface)
        {
            if(Time.timeScale<=0)return false;
            if(!isActiveAndEnabled || !grounded || float.IsNaN(metres) || float.IsInfinity(metres) || metres<=.001f)
            { distance=0;return false; }
            // Teleports must not generate a burst of footsteps.
            float stride=Mathf.Max(.2f,metresPerStep)*(CurrentGait==Gait.Crouch?.85f:CurrentGait==Gait.Sprint?1.25f:1);
            distance+=Mathf.Min(metres,.5f);
            if(distance<stride)return false;
            if(Time.time<nextStepAt){distance=Mathf.Min(distance,stride);return false;}
            distance%=stride;
            return PlayStep(surface);
        }
        // May also be called by the real controller's animation events.
        public bool PlayStep(SchoolSurface surface)
        {
            if(!isActiveAndEnabled || !source || Time.timeScale<=0)return false;
            var clips=surface==SchoolSurface.Wood?woodClips:tileClips;
            if(clips==null || clips.Length==0)clips=tileClips;
            if(clips==null || clips.Length==0)return false;
            int alternatives = 0;
            foreach (var clip in clips)
                if (clip && clip != previous) alternatives++;
            bool repeat = alternatives == 0;
            if (repeat)
                foreach (var clip in clips)
                    if (clip) alternatives++;
            if (alternatives == 0) return false;
            int choice = Random.Range(0, alternatives);
            foreach (var clip in clips)
            {
                if (!clip || (!repeat && clip == previous)) continue;
                if (choice-- != 0) continue;
                previous = clip;
                break;
            }
            LastSurface = surface;
            float level=CurrentGait==Gait.Crouch?.32f:CurrentGait==Gait.Sprint?1:.82f;
            LastStepGain=level*Random.Range(.9f,1);
            source.pitch=CurrentGait==Gait.Sprint?Random.Range(1,1.05f):Random.Range(.97f,1.03f);
            source.clip=previous;source.loop=false;source.PlayOneShot(previous,LastStepGain);
            nextStepAt=Time.time+(CurrentGait==Gait.Crouch?.48f:CurrentGait==Gait.Sprint?.27f:.34f);
            StepCount++;
            return true;
        }
    }
}
