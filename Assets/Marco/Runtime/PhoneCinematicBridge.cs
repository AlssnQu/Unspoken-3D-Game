using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace LoQueCallaste
{
    /// <summary>Plays an object introduction before invoking the team's original dial event.</summary>
    public sealed class PhoneCinematicBridge : MonoBehaviour
    {
        public ObjectMemoryPresentation presentation;
        public JugadorMovimiento player;
        public UnityEvent originalDialEvent = new UnityEvent();
        private Coroutine introduction;
        private bool originalMovement;

        private void OnEnable()
        {
            originalMovement = player && player.enabled;
        }

        public void BeginCall()
        {
            if (introduction != null) return;
            if (!presentation || presentation.IsPlaying)
            {
                originalDialEvent.Invoke();
                return;
            }
            introduction = StartCoroutine(Introduce());
        }

        private IEnumerator Introduce()
        {
            presentation.PlayPhone();
            yield return null;
            while (presentation && presentation.IsPlaying) yield return null;
            introduction = null;
            originalDialEvent.Invoke();
        }

        private void OnDisable()
        {
            if (introduction == null) return;
            StopCoroutine(introduction);
            introduction = null;
            if (presentation) presentation.StopPresentation();
            if (player) player.enabled = originalMovement;
        }
    }
}
