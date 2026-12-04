using UnityEngine;
using UnityEngine.UI;

namespace LoQueCallaste
{
    [DefaultExecutionOrder(200)]
    public sealed class TextRevealAudio : MonoBehaviour
    {
        public Text label;
        public CanvasGroup visibility;
        public AudioSource output;
        public AudioClip cue;
        public int PlayCount { get; private set; }
        private string lastText = "";

        private void Update()
        {
            if (Time.timeScale <= 0) return;
            if (!label || !visibility || visibility.alpha < .03f || string.IsNullOrWhiteSpace(label.text))
            {
                lastText = "";
                return;
            }
            if (label.color.a < .03f || label.text == lastText) return;
            lastText = label.text;
            if (!output || !cue) return;
            output.PlayOneShot(cue);
            PlayCount++;
        }

        private void OnDisable()
        {
            lastText = "";
            if (output) output.Stop();
        }
    }
}
