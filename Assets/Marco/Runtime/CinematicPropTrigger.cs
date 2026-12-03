using UnityEngine;

namespace LoQueCallaste
{
    public sealed class CinematicPropTrigger : MonoBehaviour
    {
        public ObjectMemoryPresentation presentation;
        [Range(0,3)] public int shotIndex = 2;
        private void Interactuar()
        {
            if (presentation && !presentation.IsPlaying) presentation.Play(shotIndex);
        }
    }
}
