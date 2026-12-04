using UnityEngine;

namespace LoQueCallaste
{
    /// <summary>Visual only: the team's CriaturaIA remains the authority for movement and guilt.</summary>
    [DefaultExecutionOrder(150)]
    public sealed class CreatureVisualMotion : MonoBehaviour
    {
        public Transform movementRoot;
        public Animator animator;
        public Transform[] spatialAnchors = new Transform[0];
        [Min(.1f)] public float authoredWalkSpeed = 1f;
        [Min(.1f)] public float teleportDistance = 2f;
        public bool IsWalking { get; private set; }
        public float MeasuredSpeed { get; private set; }
        private Vector3 previous;
        private bool sampled;
        private static readonly int Walking = Animator.StringToHash("Walking");
        private static readonly int Rate = Animator.StringToHash("PlaybackRate");

        private void OnEnable() { sampled = false; }
        private void LateUpdate()
        {
            if (!movementRoot || !animator) return;
            Vector3 current = movementRoot.position;
            // Reuse the existing mix and suppression channels, rather than duplicating emitters.
            foreach (var anchor in spatialAnchors)
                if (anchor) anchor.position = transform.TransformPoint(0, 1.5f, 0);
            if (!sampled || Time.deltaTime <= 0 || Time.timeScale <= 0)
            {
                previous = current; sampled = true;
                MeasuredSpeed = 0; IsWalking = false;
                animator.SetBool(Walking, false);
                return;
            }
            Vector3 delta = current - previous; previous = current; delta.y = 0;
            bool teleported = delta.magnitude > teleportDistance;
            MeasuredSpeed = teleported ? 0 : delta.magnitude / Time.deltaTime;
            IsWalking = MeasuredSpeed > (IsWalking ? .025f : .06f);
            animator.SetBool(Walking, IsWalking);
            animator.SetFloat(Rate, Mathf.Clamp(MeasuredSpeed / authoredWalkSpeed, .4f, 2.8f), .12f, Time.deltaTime);
        }
    }
}
