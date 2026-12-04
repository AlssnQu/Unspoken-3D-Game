using UnityEngine;

namespace LoQueCallaste
{
    public sealed class CinematicHandPose : MonoBehaviour
    {
        public Transform[] fingerJoints;
        public Vector3[] curlAxes;
        public bool preserveRestPose;
        private Quaternion[] rest;
        public Transform[] poseJoints;
        public Quaternion[] closedPose;
        private Quaternion[] openPose;
        [Min(0)] public float gripDelay;
        [Range(0, 1)] public float minimumGrip;
        public float closedAngle = 48;
        public float openAngle = 8;
        public void SetGrip(float amount)
        {
            amount = Mathf.Lerp(minimumGrip, 1, Mathf.Clamp01(amount));
            if (poseJoints != null && closedPose != null && poseJoints.Length > 0 && poseJoints.Length == closedPose.Length)
            {
                if (openPose == null)
                {
                    openPose = new Quaternion[poseJoints.Length];
                    for (int i = 0; i < openPose.Length; i++) openPose[i] = poseJoints[i].localRotation;
                }
                for (int i = 0; i < poseJoints.Length; i++)
                    poseJoints[i].localRotation = Quaternion.Slerp(openPose[i], closedPose[i], Mathf.Clamp01(amount));
                return;
            }
            if (preserveRestPose && rest == null)
            {
                rest = new Quaternion[fingerJoints.Length];
                for (int i = 0; i < rest.Length; i++)
                    rest[i] = fingerJoints[i] ? fingerJoints[i].localRotation : Quaternion.identity;
            }
            for (int index = 0; index < fingerJoints.Length; index++)
            {
                var joint = fingerJoints[index];
                if (joint)
                {
                    Vector3 axis = curlAxes != null && index < curlAxes.Length ? curlAxes[index] : Vector3.right;
                    float angle = Mathf.Lerp(openAngle, closedAngle, amount);
                    if (joint.name.Contains(".02.")) angle *= 1.25f;
                    joint.localRotation = (preserveRestPose ? rest[index] : Quaternion.identity) * Quaternion.AngleAxis(angle, axis);
                }
            }
        }
    }
}
