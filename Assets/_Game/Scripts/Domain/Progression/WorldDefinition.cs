using System.Collections.Generic;
using UnityEngine;

namespace Game.Domain.Progression
{
    [CreateAssetMenu(menuName = "Tower Panic/World Definition", fileName = "World_")]
    public class WorldDefinition : ScriptableObject
    {
        public string worldID = "world_kitchen";
        public string displayName = "Kitchen";
        public string sceneName = "Map_Kitchen";

        [Tooltip("Bu dünyayı açmak için tüm dünyalardan toplam kaç yıldız gerekli (0 = baştan açık)")]
        public int starsToUnlock = 0;

        [Tooltip("Bu dünyanın level asset'leri. Her birinin 'Level Index'i 1'den başlayıp sıralı olmalı.")]
        public List<LevelDefinition> levels = new List<LevelDefinition>();

        public int MaxStars => levels.Count * 3;

        public LevelDefinition GetLevel(int levelIndex)
        {
            foreach (LevelDefinition l in levels)
                if (l != null && l.levelIndex == levelIndex) return l;
            return null;
        }
    }
}