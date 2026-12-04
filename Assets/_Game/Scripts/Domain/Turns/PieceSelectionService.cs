using System.Collections.Generic;
using UnityEngine;
using Game.Domain.Pieces; // PieceDefinition için 

namespace Game.Domain.Turns
{
    public class PieceSelectionService : MonoBehaviour
    {
        [Header("Piece Pool")]
        [Tooltip("Oyunda çıkabilecek tüm parçaların listesi (Inspector'dan atanacak)")]
        public List<PieceDefinition> availablePieces = new List<PieceDefinition>();

        /// Level'in havuzunu uygular. Boş/null ise varsayılan (Inspector) havuz kalır.
        public void SetPool(List<PieceDefinition> pool)
        {
            if (pool == null || pool.Count == 0) return;
            availablePieces = new List<PieceDefinition>(pool);
        }

        /// <summary>
        /// Havuzdan rastgele 3 parça seçer. 
        /// Tasarım belgesi kuralı: Mümkünse aynı parçanın 3 kopyası gelmesin.
        /// Biz burada oyuncuya daha iyi strateji sunmak için 3 FARKLI parça seçeceğiz.
        /// </summary>
        public List<PieceDefinition> GetThreeRandomPieces()
        {
            List<PieceDefinition> selectedPieces = new List<PieceDefinition>();

            if (availablePieces == null || availablePieces.Count == 0)
            {
                Debug.LogError("PieceSelectionService: Havuz boş!");
                return selectedPieces;
            }

            bool allowDuplicates = availablePieces.Count < 3;
            List<PieceDefinition> tempPool = new List<PieceDefinition>(availablePieces);

            for (int i = 0; i < 3; i++)
            {
                int randomIndex = Random.Range(0, tempPool.Count);
                selectedPieces.Add(tempPool[randomIndex]);
                if (!allowDuplicates) tempPool.RemoveAt(randomIndex);
            }

            return selectedPieces;
        }
    }
}