using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using LoQueCallaste.Hud;

namespace LoQueCallaste
{
    public sealed class ObjectMemoryPresentation : MonoBehaviour
    {
        [Serializable]
        public sealed class Shot
        {
            public string title;
            [TextArea] public string caption;
            [TextArea] public string secondCaption;
            public Transform model;
            public Transform detail;
            public Vector3 detailRotation;
            public Light practical;
            public AudioClip arrival, reveal;
            public AudioClip release;
            [Range(0, 1)] public float motionWeight = .5f;
            public AudioClip firstVoice, secondVoice;
            public CinematicHandPose[] hands;
            public float duration = 8;
            public Vector3 framing = new Vector3(.03f, 0, .85f);
            public Vector3 restingRotation = new Vector3(-4, 5, -3);
            public Vector3 revealRotation;
            public float revealAt = 2;
            public float zoom = 5;
            public float beamIntensity = 2.2f;
        }

        public Camera view;
        public Light inspectionLight;
        public Shot[] shots;
        public Behaviour[] controls;
        public FlashlightHud hud;
        public SchoolAudioDirector mix;
        public AudioSource foley;
        public AudioSource voice;
        public CanvasGroup overlay;
        public Image topBar, bottomBar;
        public Text title, caption;
        public PlayableDirector teamPhoneDirector;
        public PlayableAsset originalPhoneTimeline;
        public bool previewKeys = true;
        [Tooltip("Activa las voces sintéticas de referencia. Desactivadas en la presentación artística.")]
        public bool reviewVoicesEnabled;
        public AudioSource phoneDialogue;
        public AudioSource textAudio;
        public TextRevealAudio titleCue, captionCue;
        public Light walkthroughBeam;
        public Light playerFlashlight;
        public bool IsPlaying => current >= 0;
        public int CurrentShot => current;
        public float ElapsedSeconds => elapsed;
        private int current = -1;
        private float elapsed, originalFov;
        private bool[] previousControls;
        private bool previousHud, previousFocus;
        private bool previousWalkthroughBeam;
        private bool previousPlayerFlashlight;
        private Vector3 detailAngles;
        private bool revealed, firstSpoken, secondSpoken;
        private bool released, audioPaused;
        private readonly bool[] pausedSources = new bool[3];
        private readonly float[] previousEnvelopes = new float[3];

        private void OnEnable()
        {
            if (!teamPhoneDirector) return;
            teamPhoneDirector.played += PhoneStarted;

        }

        private void OnDisable()
        {
            if (teamPhoneDirector)
            {
                teamPhoneDirector.played -= PhoneStarted;

            }
            StopPresentation();
        }

        private void PhoneStarted(PlayableDirector director)
        {
            if (IsPlaying) StopPresentation();
        }

        public void PlayFlashlight() { Play(0); }
        public void PlayPhone() { Play(1); }
        public void PlayNotes() { Play(2); }
        public void PlayBackpack() { Play(3); }
        public void Play(int index) { StartPresentation(index); }

        private void StartPresentation(int index)
        {
            if (IsPlaying || Time.timeScale <= 0 || !isActiveAndEnabled || !view || !foley || index < 0 || index >= shots.Length || !shots[index].model)
                return;
            if (teamPhoneDirector)
            {
                var phoneMemory = teamPhoneDirector.GetComponent<MemoryAudioLink>();
                if (teamPhoneDirector.state == PlayState.Playing || (phoneMemory && phoneMemory.IsPresenting)) return;
            }
            current = index;
            for(int i=0;i<previousEnvelopes.Length;i++)
            {
                var source=PresentationSource(i);
                previousEnvelopes[i]=mix?mix.GetSourceEnvelope(source):source?source.volume:1;
            }
            if (inspectionLight) inspectionLight.enabled = true;
            elapsed = 0;
            revealed = false;
            firstSpoken = false;
            secondSpoken = false;
            released = false;

            originalFov = view.fieldOfView;
            previousControls = new bool[controls.Length];
            for (int i = 0; i < controls.Length; i++)
            {
                if (!controls[i]) continue;
                previousControls[i] = controls[i].enabled;

                controls[i].enabled = false;
            }
            previousHud = hud && hud.IsVisible;
            if (hud) hud.SetVisible(false);
            previousFocus = mix && mix.CinematicFocus;
            if (mix) mix.BeginCinematic();
            var shot = shots[current];
            previousWalkthroughBeam = walkthroughBeam && walkthroughBeam.enabled;
            previousPlayerFlashlight = playerFlashlight && playerFlashlight.enabled;
            if (shot.practical && walkthroughBeam) walkthroughBeam.enabled = false;
            if (shot.practical && playerFlashlight) playerFlashlight.enabled = false;
            shot.model.gameObject.SetActive(true);
            if (shot.detail) detailAngles = shot.detail.localEulerAngles;
            if (title) title.text = shot.title;
            if (caption) caption.text = "";
            PlayCue(shot.arrival);
            ApplyPose();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (previewKeys && keyboard != null && keyboard.vKey.wasPressedThisFrame)
                SetReviewVoices(!reviewVoicesEnabled);
            if (voice) voice.mute = !reviewVoicesEnabled;
            if (phoneDialogue) phoneDialogue.mute = !reviewVoicesEnabled;
            if (IsPlaying)
            {
                SetAudioPaused(Time.timeScale <= 0);
                if (audioPaused) return;
                elapsed += Time.deltaTime;
                ApplyPose();
                if (elapsed >= shots[current].duration || (keyboard != null && keyboard.backspaceKey.wasPressedThisFrame))
                    StopPresentation();
                return;
            }
            if (!previewKeys || keyboard == null || Time.timeScale <= 0) return;
            if (keyboard.pKey.wasPressedThisFrame)
            {
                string scene = SceneManager.GetActiveScene().name == "PhoneCinematicsReview"
                    ? "ObjectCinematicsReview" : "PhoneCinematicsReview";
                if (Application.CanStreamedLevelBeLoaded(scene)) SceneManager.LoadScene(scene);
            }
            if (keyboard.digit6Key.wasPressedThisFrame) Play(0);
            if (keyboard.digit7Key.wasPressedThisFrame) Play(1);
            if (keyboard.digit8Key.wasPressedThisFrame) Play(2);
            if (keyboard.digit9Key.wasPressedThisFrame) Play(3);
        }

        public void SetReviewVoices(bool enabled)
        {
            reviewVoicesEnabled = enabled;
            if (voice) voice.mute = !enabled;
            if (phoneDialogue) phoneDialogue.mute = !enabled;
        }

        private void ApplyPose()
        {
            var shot = shots[current];
            float duration = Mathf.Max(3, shot.duration);
            float weight = Mathf.Clamp01(shot.motionWeight);
            float enter = EaseMotion(elapsed / Mathf.Lerp(1.15f, 1.8f, weight));
            float leave = EaseMotion((elapsed - duration + 1.3f) / 1.3f);
            float hold = enter * (1 - leave);
            // Two gentle rhythms avoid a mechanically repeating inspection loop.
            float breathe = (Mathf.Sin(elapsed * 1.17f)+.28f*Mathf.Sin(elapsed*2.03f+.8f))
                * Mathf.Lerp(.0024f, .0013f, weight);
            float revealBlend = Mathf.SmoothStep(0, 1, (elapsed - shot.revealAt) / 1.6f);
            Vector3 framing = shot.framing + Vector3.up * breathe;
            shot.model.localPosition = Vector3.Lerp(new Vector3(.25f, -.85f, .9f),
                framing, hold);
            Vector3 angles = Vector3.Lerp(new Vector3(25, -28, 12),
                shot.restingRotation + shot.revealRotation * revealBlend, hold);
            angles.y += Mathf.Sin(elapsed * .6f) * Mathf.Lerp(.7f, .3f, weight) * hold;
            angles.z += Mathf.Sin(elapsed*.83f+.5f)*.16f*hold;
            shot.model.localRotation = Quaternion.Euler(angles);
            if (shot.detail)
                shot.detail.localRotation = Quaternion.Euler(detailAngles + shot.detailRotation * EaseMotion((elapsed - shot.revealAt) / 1.7f) * (1 - leave));
            if (shot.practical) shot.practical.intensity = shot.beamIntensity
                * Mathf.SmoothStep(0, 1, (elapsed - shot.revealAt) / .28f) * hold;
            foreach (var hand in shot.hands)
                if (hand) hand.SetGrip(Mathf.SmoothStep(0, 1, (elapsed - hand.gripDelay) / 1.1f) * (1 - leave));
            view.fieldOfView = Mathf.Lerp(originalFov, originalFov - shot.zoom, hold);
            if (overlay) overlay.alpha = hold;
            float envelope=Mathf.SmoothStep(0,1,elapsed/.06f)
                * Mathf.SmoothStep(0,1,(duration-elapsed)/.28f);
            for(int i=0;i<previousEnvelopes.Length;i++)SetEnvelope(i,previousEnvelopes[i]*envelope);
            if (caption)
            {
                float firstAt = shot.revealAt + .6f;
                float secondAt = shot.firstVoice ? firstAt + shot.firstVoice.length + .35f : Mathf.Max(firstAt + 2, shot.duration - 2.8f);
                bool second = !string.IsNullOrEmpty(shot.secondCaption) && elapsed >= secondAt;
                caption.text = elapsed < firstAt ? "" : second ? shot.secondCaption : shot.caption;
                Color color = caption.color;
                color.a = Mathf.SmoothStep(0, 1, (elapsed - (second ? secondAt : firstAt)) / .4f);
                if(!second && !string.IsNullOrEmpty(shot.secondCaption))
                    color.a*=Mathf.SmoothStep(0,1,(secondAt-elapsed)/.22f);
                caption.color = color;
                if (elapsed >= firstAt && !firstSpoken)
                {
                    firstSpoken = true;
                    PlayVoice(shot.firstVoice);
                }
                if (second && !secondSpoken)
                {
                    secondSpoken = true;
                    PlayVoice(shot.secondVoice);
                }
            }
            if (elapsed >= shot.revealAt && !revealed)
            {
                revealed = true;
                PlayCue(shot.reveal);
            }
            if (elapsed >= duration - 1.3f && !released)
            {
                released = true;
                if (shot.release) foley.PlayOneShot(shot.release, .6f);
            }
        }

        private static float EaseMotion(float value)
        {
            float t = Mathf.Clamp01(value);
            return t * t * t * (t * (t * 6 - 15) + 10);
        }

        private AudioSource PresentationSource(int index) => index == 0 ? foley : index == 1 ? voice : textAudio;

        private void SetAudioPaused(bool paused)
        {
            if (audioPaused == paused) return;
            audioPaused = paused;
            for (int i = 0; i < pausedSources.Length; i++)
            {
                var source = PresentationSource(i);
                if (paused)
                {
                    pausedSources[i] = source && source.isPlaying;
                    if (pausedSources[i]) source.Pause();
                }
                else
                {
                    if (source && pausedSources[i]) source.UnPause();
                    pausedSources[i] = false;
                }
            }
        }

        private void PlayVoice(AudioClip clip)
        {
            if (!voice || !clip) return;
            voice.clip = clip;
            voice.Play();
        }

        private void PlayCue(AudioClip clip)
        {
            if (!clip) return;
            // Keep the previous handling sound's tail underneath the next detail.
            foley.PlayOneShot(clip);
        }

        private void SetEnvelope(int index,float gain)
        {
            var source=PresentationSource(index);if(!source)return;
            if(mix)mix.SetSourceEnvelope(source,gain);else source.volume=gain;
        }

        public void StopPresentation()
        {
            if (!IsPlaying) return;
            var shot = shots[current];
            if (shot.detail) shot.detail.localRotation = Quaternion.Euler(detailAngles);
            if (shot.model) shot.model.gameObject.SetActive(false);
            if (foley) foley.Stop();
            if (voice) voice.Stop();
            if (textAudio) textAudio.Stop();
            for(int i=0;i<previousEnvelopes.Length;i++)SetEnvelope(i,previousEnvelopes[i]);
            audioPaused = false;
            Array.Clear(pausedSources, 0, pausedSources.Length);
            if (shot.practical) shot.practical.intensity = 0;
            if (walkthroughBeam) walkthroughBeam.enabled = previousWalkthroughBeam;
            if (playerFlashlight) playerFlashlight.enabled = previousPlayerFlashlight;
            if (view) view.fieldOfView = originalFov;
            if (hud) hud.SetVisible(previousHud);
            if (mix) mix.SetCinematicFocus(previousFocus);
                for (int i = 0; i < controls.Length && i < previousControls.Length; i++)
                    if (controls[i]) controls[i].enabled = previousControls[i];
            if (overlay) overlay.alpha = 0;
            if (inspectionLight) inspectionLight.enabled = false;
            current = -1;

        }

        private void OnGUI()
        {
            if (!previewKeys || IsPlaying || Application.isBatchMode) return;
            GUI.Label(new Rect(20, 48, 1000, 26), "6 Linterna · 7 Teléfono · 8 Notas · 9 Mochila · Retroceso omite · P cambia escena · V voz sintética de referencia: " + (reviewVoicesEnabled ? "sí" : "no"));
        }
    }
}
