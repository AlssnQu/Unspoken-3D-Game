using UnityEngine;

namespace LoQueCallaste
{
    [DefaultExecutionOrder(10000)]
    public sealed class CinematicViewRig : MonoBehaviour
    {
        public Camera target;
        public void RefreshPose()
        {
            if (target) transform.SetPositionAndRotation(target.transform.position, target.transform.rotation);
        }
        private void LateUpdate() { RefreshPose(); }
    }
}
