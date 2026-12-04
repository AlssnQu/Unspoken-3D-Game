using UnityEngine;

namespace LoQueCallaste
{
    /// <summary>Optional line-of-sight muffling. Not a simulation of acoustic propagation.</summary>
    [RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter))]
    public sealed class SimpleAudioOcclusion : MonoBehaviour
    {
        public Transform listener;
        public LayerMask obstacles = ~0;
        [Range(200, 12000)] public float blockedCutoff = 1800;
        public bool IsOccluded { get; private set; }
        public float OcclusionAmount { get; private set; }
        public float OcclusionBlend { get; private set; }
        [Min(.02f)] public float smoothingSeconds=.18f;
        private AudioLowPassFilter filter;
        private readonly RaycastHit[] hits = new RaycastHit[32];
        private float nextCheck, originalCutoff;
        private bool originalEnabled;
        private void Awake()
        {
            filter = GetComponent<AudioLowPassFilter>();
            originalCutoff = filter.cutoffFrequency; originalEnabled = filter.enabled;
        }
        private void OnEnable() { if (filter) filter.enabled = true;nextCheck=0; }
        private void OnDisable()
        {
            if (filter) { filter.cutoffFrequency = originalCutoff; filter.enabled = originalEnabled; }
            IsOccluded = false;
            OcclusionAmount=OcclusionBlend=0;
        }
        private void Update()
        {
            if(Time.timeScale<=0)return;
            if (Time.time >= nextCheck) { RefreshOcclusion(); nextCheck = Time.time + .2f; }
            OcclusionBlend=Mathf.MoveTowards(OcclusionBlend,OcclusionAmount,Time.deltaTime/Mathf.Max(.02f,smoothingSeconds));
            if(filter)
            {
                float open=Mathf.Clamp(originalCutoff,10,22000);
                float closed=Mathf.Min(open,Mathf.Clamp(blockedCutoff,200,12000));
                filter.cutoffFrequency=Mathf.Exp(Mathf.Lerp(Mathf.Log(open),Mathf.Log(closed),OcclusionBlend));
            }
        }
        public void RefreshOcclusion()
        {
            IsOccluded = false;
            OcclusionAmount=0;
            if (!listener)
            {
                foreach (var found in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                {
                    if (!found.isActiveAndEnabled) continue;
                    listener = found.transform;
                    break;
                }
            }
            if (!listener) return;
            Vector3 path = listener.position - transform.position;
            if (path.sqrMagnitude < .01f) return;
            // Three nearby paths reduce abrupt switching at door edges. This remains
            // a line-of-sight approximation, not acoustic propagation through rooms.
            Vector3 side=Vector3.Cross(path.normalized,Vector3.up);
            if(side.sqrMagnitude<.01f)side=Vector3.right;else side.Normalize();
            int blocked=0;
            for(int sample=-1;sample<=1;sample++)
                if(PathBlocked(transform.position+side*(sample*.16f),listener.position+side*(sample*.16f)))blocked++;
            OcclusionAmount=blocked/3f;IsOccluded=blocked>0;
        }
        private bool PathBlocked(Vector3 from,Vector3 to)
        {
            Vector3 path=to-from;
            int count=Physics.RaycastNonAlloc(from,path.normalized,hits,path.magnitude,obstacles,QueryTriggerInteraction.Ignore);
            if(count==hits.Length)return true;
            for (int i = 0; i < count; i++)
            {
                var obstacle = hits[i].transform;
                if (obstacle == transform || obstacle.IsChildOf(transform) || listener.IsChildOf(obstacle)) continue;
                // Ignore a close fixture containing the emitter, while keeping
                // distant room walls even if they belong to an ancestor object.
                if(transform.IsChildOf(obstacle) && hits[i].distance<.25f)continue;
                return true;
            }
            return false;
        }
    }
}
