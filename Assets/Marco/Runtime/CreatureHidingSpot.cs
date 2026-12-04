using UnityEngine;

namespace LoQueCallaste
{
    /// <summary>Use the team's existing E/raycast interaction. Does not teleport into solid geometry.</summary>
    public sealed class CreatureHidingSpot : MonoBehaviour
    {
        public string label="Casilleros";
        [Min(.5f)] public float useDistance=2.8f;
        private void Interactuar()
        {
            var player=FindFirstObjectByType<CreaturePlayerState>();
            if(player && Vector3.Distance(player.transform.position,transform.position)<=useDistance)player.EnterHiding(this);
        }
        private void OnDisable()
        {
            var player=FindFirstObjectByType<CreaturePlayerState>();
            if(player && player.IsHidingAt(this))player.LeaveHiding();
        }
    }
}
