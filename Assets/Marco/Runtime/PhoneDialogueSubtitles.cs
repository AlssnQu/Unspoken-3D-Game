using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace LoQueCallaste
{
    [DefaultExecutionOrder(100)]
    public sealed class PhoneDialogueSubtitles : MonoBehaviour
    {
        public PlayableDirector director;
        public Text subtitle;
        public CanvasGroup group;
        public float victimAt, victimUntil, teacherAt, teacherUntil;
        private MemoryAudioLink memory;
        private void Update()
        {
            double time = director ? director.time : -1;
            if(!memory && director)memory=director.GetComponent<MemoryAudioLink>();
            bool playing = director && (director.state == PlayState.Playing || (memory && memory.IsPausedByGame));
            string line = "";
            if (playing && time >= victimAt && time < victimUntil)
                line = "ESTUDIANTE\nProfesor, necesito ayuda. Tengo miedo de volver al aula.";
            if (playing && time >= teacherAt && time < teacherUntil)
                line = "PROFESOR\nAhora no tengo tiempo. Vuelve a clase.";
            subtitle.text = line;
            group.alpha = line.Length > 0 ? 1 : 0;
        }
        private void OnDisable()
        {
            if (group) group.alpha = 0;
            if (subtitle) subtitle.text = "";
        }
    }
}
