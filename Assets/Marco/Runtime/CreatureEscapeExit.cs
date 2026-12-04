using UnityEngine;
namespace LoQueCallaste
{
    public sealed class CreatureEscapeExit : MonoBehaviour
    {
        public CriaturaIA creature;
        private void OnTriggerEnter(Collider other)
        {
            var player=other.GetComponentInParent<CreaturePlayerState>();
            if(player && creature && player.creature==creature && creature.FinalChaseActive)player.Escape();
        }
    }
}
