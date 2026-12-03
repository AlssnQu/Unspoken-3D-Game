using UnityEngine;

namespace LoQueCallaste
{
    public sealed class FirstFlashlightCinematic : MonoBehaviour
    {
        public ObjectMemoryPresentation presentation;
        public Light flashlight;
        public Behaviour movement;
        private bool previousOn, played;
        private void LateUpdate()
        {
            if (Time.timeScale <= 0) return;
            bool on = flashlight && flashlight.enabled;
            bool rising = on && !previousOn;
            previousOn = on;
            if (played || !rising || !presentation || presentation.IsPlaying || !movement || !movement.enabled) return;
            presentation.PlayFlashlight();
            played = presentation.IsPlaying && presentation.CurrentShot == 0;
        }
    }
}
