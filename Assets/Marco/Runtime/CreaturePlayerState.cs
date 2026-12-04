using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LoQueCallaste
{
    public sealed class CreaturePlayerState : MonoBehaviour
    {
        public enum RunOutcome { Playing, Defeated, Escaped }
        public CriaturaIA creature;
        public JugadorMovimiento movement;
        public Interaccion interaction;
        public Linterna flashlight;
        public Light flashlightLight;
        public ObjectMemoryPresentation presentation;
        public MemoryAudioLink memory;
        [Min(1)] public float maximumHealth = 100;
        [Min(.1f)] public float hurtImmunitySeconds = 1.5f;
        public float Health { get; private set; }
        public RunOutcome Outcome { get; private set; }
        public bool IsHiding => hidingSpot;
        public bool IsHidingAt(CreatureHidingSpot spot) => hidingSpot==spot;
        public bool HidingCompromised { get; private set; }
        public bool IsCrouched => movement && movement.IsCrouched;
        public bool IsSprinting => movement && movement.IsSprinting;
        public float MovementSpeed => controller ? new Vector2(controller.velocity.x,controller.velocity.z).magnitude : 0;
        public bool FlashlightVisible => flashlightLight && flashlightLight.enabled;
        public bool IsConcealed => IsHiding && !HidingCompromised;
        public bool EncounterSuspended => Outcome != RunOutcome.Playing || (memory && memory.IsPresenting)
            || (presentation && presentation.IsPlaying && presentation.CurrentShot <= 1);
        public bool CanHide => Outcome == RunOutcome.Playing && Time.timeScale > 0 && !EncounterSuspended
            && (!presentation || !presentation.IsPlaying);
        public event Action Damaged;
        public event Action OutcomeChanged;
        private CharacterController controller;
        private CreatureHidingSpot hidingSpot;
        private float immuneUntil;
        private int enteredFrame;
        private bool previousCrouch, previousMovement, previousInteraction, previousFlashlight, previousLight;
        private bool loading;

        private void Awake()
        {
            if (!movement) movement=GetComponent<JugadorMovimiento>();
            if (!interaction) interaction=GetComponentInChildren<Interaccion>();
            if (!flashlight) flashlight=GetComponentInChildren<Linterna>();
            if (!flashlightLight && flashlight) flashlightLight=flashlight.GetComponent<Light>();
            controller=GetComponent<CharacterController>();Health=Mathf.Max(1,maximumHealth);
        }
        private void Update()
        {
            if (IsHiding && Time.frameCount>enteredFrame && Time.timeScale>0 && Keyboard.current!=null && Keyboard.current.eKey.wasPressedThisFrame)
                LeaveHiding();
        }
        public bool TakeDamage(float amount)
        {
            if (EncounterSuspended || Time.timeScale<=0 || Time.time<immuneUntil || amount<=0 || float.IsNaN(amount) || float.IsInfinity(amount)) return false;
            Health=Mathf.Max(0,Health-amount);immuneUntil=Time.time+Mathf.Max(.1f,hurtImmunitySeconds);
            Damaged?.Invoke();
            if (Health<=0) Finish(RunOutcome.Defeated);
            return true;
        }
        public bool EnterHiding(CreatureHidingSpot spot)
        {
            if (!spot || IsHiding || !CanHide || !movement) return false;
            HidingCompromised=creature && (creature.FinalChaseActive || creature.Guilt>=creature.guiltToChase) && creature.EvaluateVisibility();
            previousCrouch=movement.IsCrouched;previousMovement=movement.enabled;
            previousInteraction=interaction && interaction.enabled;
            previousFlashlight=flashlight && flashlight.enabled;previousLight=FlashlightVisible;
            if (!movement.TrySetCrouched(true)) return false;
            hidingSpot=spot;enteredFrame=Time.frameCount;
            movement.enabled=false;if(interaction)interaction.enabled=false;
            if(flashlight)flashlight.enabled=false;if(flashlightLight)flashlightLight.enabled=false;
            return true;
        }
        public void LeaveHiding()
        {
            if (!hidingSpot) return;
            hidingSpot=null;HidingCompromised=false;
            if(movement){movement.TrySetCrouched(previousCrouch);movement.enabled=previousMovement;}
            if(interaction)interaction.enabled=previousInteraction;
            if(flashlight)flashlight.enabled=previousFlashlight;
            if(flashlightLight)flashlightLight.enabled=previousLight && flashlight && flashlight.bateria>0;
        }
        public void Escape()
        { if(Outcome==RunOutcome.Playing && creature && creature.FinalChaseActive)Finish(RunOutcome.Escaped); }
        private void Finish(RunOutcome outcome)
        {
            if(Outcome!=RunOutcome.Playing)return;
            LeaveHiding();
            if(presentation && presentation.IsPlaying)presentation.StopPresentation();
            Outcome=outcome;
            if(movement)movement.enabled=false;if(interaction)interaction.enabled=false;if(flashlight)flashlight.enabled=false;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;OutcomeChanged?.Invoke();
        }
        public void Retry() { LoadScene(SceneManager.GetActiveScene().name); }
        public void ReturnToMenu() { LoadScene("MainMenu"); }
        private void LoadScene(string scene)
        {
            if(loading || !Application.CanStreamedLevelBeLoaded(scene))return;
            loading=true;Time.timeScale=1;SceneManager.LoadSceneAsync(scene);
        }
        private void OnDisable() { LeaveHiding(); }
    }
}
