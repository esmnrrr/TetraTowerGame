using UnityEngine;

namespace Game.Domain.Boards
{
    [CreateAssetMenu(menuName = "Game/Board Definition", fileName = "Board_")]
    public class BoardDefinition : ScriptableObject
    {
        public string displayName = "Classic";
        public Sprite icon;
        public bool unlocked = true;

        [Tooltip("Solo ve VsAI'da kullanılan, ağ bileşeni OLMAYAN prefab (örn. platform)")]
        public GameObject soloPrefab;

        [Tooltip("Multiplayer'da kullanılan NetworkObject'li variant (örn. platform_Net). Network Prefabs List'e eklenmeli!")]
        public GameObject networkPrefab;
    }
}