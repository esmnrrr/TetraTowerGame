using UnityEngine;

namespace Game.Domain.Boards
{
    [CreateAssetMenu(menuName = "Game/Board Catalog", fileName = "BoardCatalog")]
    public class BoardCatalog : ScriptableObject
    {
        [SerializeField] private BoardDefinition[] boards;

        public int Count => boards != null ? boards.Length : 0;

        public BoardDefinition Get(int index)
        {
            if (Count == 0) return null;
            return boards[Mathf.Clamp(index, 0, Count - 1)];
        }
    }
}