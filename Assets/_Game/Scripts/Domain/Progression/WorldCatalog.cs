using UnityEngine;

namespace Game.Domain.Progression
{
    [CreateAssetMenu(menuName = "Tower Panic/World Catalog", fileName = "WorldCatalog")]
    public class WorldCatalog : ScriptableObject
    {
        [SerializeField] private WorldDefinition[] worlds;

        public int Count => worlds != null ? worlds.Length : 0;

        public WorldDefinition Get(int index)
        {
            if (Count == 0) return null;
            return worlds[Mathf.Clamp(index, 0, Count - 1)];
        }

        public int IndexOf(string worldID)
        {
            for (int i = 0; i < Count; i++)
                if (worlds[i] != null && worlds[i].worldID == worldID) return i;
            return -1;
        }
    }
}