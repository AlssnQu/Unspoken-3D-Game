using UnityEngine;
using UnityEngine.UI;

namespace LoQueCallaste
{
    public sealed class CreatureEncounterUI : MonoBehaviour
    {
        public CreaturePlayerState player;
        public CanvasGroup healthGroup, staminaGroup, ending;
        public Image healthFill, staminaFill, hurtShade;
        public Text hint, endingTitle, endingCaption;
        public Button retry, menu;
        private float hurt;
        private void OnEnable()
        {
            if(player){player.Damaged+=OnDamage;player.OutcomeChanged+=ShowEnding;}
            if(retry)retry.onClick.AddListener(Retry);if(menu)menu.onClick.AddListener(Menu);
            ShowEnding();
        }
        private void OnDisable()
        {
            if(player){player.Damaged-=OnDamage;player.OutcomeChanged-=ShowEnding;}
            if(retry)retry.onClick.RemoveListener(Retry);if(menu)menu.onClick.RemoveListener(Menu);
        }
        private void Update()
        {
            if(!player)return;
            bool live=player.Outcome==CreaturePlayerState.RunOutcome.Playing;
            bool inspecting=player.presentation && player.presentation.IsPlaying;
            bool cinema=inspecting || (player.memory && player.memory.IsPresenting);
            if(healthFill)healthFill.fillAmount=player.Health/Mathf.Max(1,player.maximumHealth);
            if(healthGroup)healthGroup.alpha=live&&!cinema&&player.Health<player.maximumHealth?1:0;
            if(staminaFill && player.movement)staminaFill.fillAmount=player.movement.Stamina01;
            if(staminaGroup)staminaGroup.alpha=live&&!cinema&&player.movement&&player.movement.Stamina01<.99f?1:0;
            hurt=Mathf.Max(0,hurt-Time.deltaTime);
            if(hurtShade){var color=hurtShade.color;color.a=live?hurt*.3f:0;hurtShade.color=color;}
            if(!hint)return;
            hint.text="";
            if(!live||cinema||Time.timeScale<=0)return;
            if(player.IsHiding)
            {hint.text=player.HidingCompromised?"Te vio entrar. E para salir y buscar cobertura":"Oculto. E para salir";return;}
            var view=player.creature?player.creature.playerView:null;
            if(view && Physics.Raycast(view.transform.position,view.transform.forward,out var hit,2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))
            {var spot=hit.collider.GetComponent<CreatureHidingSpot>();if(spot)hint.text="E para ocultarte junto a los casilleros";}
        }
        private void OnDamage(){hurt=.65f;}
        private void ShowEnding()
        {
            if(!player||!ending)return;
            bool show=player.Outcome!=CreaturePlayerState.RunOutcome.Playing;
            ending.alpha=show?1:0;ending.interactable=show;ending.blocksRaycasts=show;
            if(!show)return;
            bool escaped=player.Outcome==CreaturePlayerState.RunOutcome.Escaped;
            if(endingTitle)endingTitle.text=escaped?"Llegaste a la salida":"El silencio te alcanzó";
            if(endingCaption)endingCaption.text=escaped?"Esta vez seguiste adelante.":"Rompe su línea de visión. Busca dónde ocultarte.";
        }
        private void Retry(){if(player)player.Retry();}
        private void Menu(){if(player)player.ReturnToMenu();}
    }
}
