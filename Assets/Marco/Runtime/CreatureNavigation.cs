using UnityEngine;
using UnityEngine.AI;
namespace LoQueCallaste
{
    [ExecuteAlways]
    public sealed class CreatureNavigation : MonoBehaviour
    {
        public NavMeshData data;
        private NavMeshDataInstance instance;
        private void OnEnable(){Reload();}
        public void Reload(){if(instance.valid)instance.Remove();if(data)instance=NavMesh.AddNavMeshData(data);}
        private void OnDisable(){if(instance.valid)instance.Remove();}
    }
}
