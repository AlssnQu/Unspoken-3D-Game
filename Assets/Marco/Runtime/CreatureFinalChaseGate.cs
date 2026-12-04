using UnityEngine;
using UnityEngine.AI;

namespace LoQueCallaste
{
    /// <summary>Link the final route when the team's rooftop task #38 is ready.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class CreatureFinalChaseGate : MonoBehaviour
    {
        public CriaturaIA creature;
        public CreatureEscapeExit exit;
        [Min(0)] public int requiredGuilt=3;
        public bool requireTrigger=true;
        public bool IsReady
        {
            get
            {
                if(!creature || !creature.NavigationReady || !exit || !exit.gameObject.activeInHierarchy)return false;
                var trigger=exit.GetComponent<Collider>();
                if(!trigger || !trigger.enabled || !trigger.isTrigger || !NavMesh.SamplePosition(exit.transform.position,out var target,2,NavMesh.AllAreas))return false;
                if(path==null)path=new NavMeshPath();
                return creature.GetComponent<NavMeshAgent>().CalculatePath(target.position,path) && path.status==NavMeshPathStatus.PathComplete;
            }
        }
        private NavMeshPath path;
        private bool activated;
        private void Awake(){GetComponent<BoxCollider>().isTrigger=true;}
        private void Update(){GetComponent<BoxCollider>().enabled=IsReady;if(!requireTrigger)TryBegin();}
        private void OnTriggerEnter(Collider other){if(other.GetComponentInParent<CreaturePlayerState>())TryBegin();}
        public bool TryBegin()
        {
            if(activated || !IsReady || creature.Guilt<requiredGuilt)return false;
            exit.creature=creature;activated=true;creature.BeginFinalChase();return true;
        }
    }
}
