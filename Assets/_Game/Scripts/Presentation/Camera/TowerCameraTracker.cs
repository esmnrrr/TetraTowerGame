using UnityEngine;
using Unity.Netcode;

namespace Game.Presentation.Camera
{
    public class TowerCameraTracker : MonoBehaviour
    {
        [Header("Tracking Settings")]
        [Tooltip("Kamera harekete geçmeden önce kule Y ekseninde hangi yüksekliğe ulaşmalı?")]
        public float heightThreshold = 5f;
        
        [Tooltip("Kameranın yukarı doğru takip etme yumuşaklığı (Düşük = Daha sinematik/yavaş)")]
        public float smoothSpeed = 3f;

        private float initialY;
        private GameObject[] cachedPieces = System.Array.Empty<GameObject>();
        private float nextRefresh;

        private void Start()
        {
            // Kameranın başlangıçtaki dikey (Y) yüksekliğini kaydediyoruz
            initialY = transform.position.y;
        }

        private void LateUpdate()
        {
            if (Time.time >= nextRefresh)
            {
                cachedPieces = GameObject.FindGameObjectsWithTag("Piece");
                nextRefresh = Time.time + 0.25f;
            }
            GameObject[] pieces = cachedPieces;
            
            if (pieces.Length == 0) return;

            float highestY = initialY; 
            bool foundPlacedPiece = false;

            foreach (GameObject piece in pieces)
            {
                if (piece == null) continue;
                // BUG FIX: Eğer bu obje farenin ucunda gezen hayalet (Ghost) parçaysa VEYA 
                // henüz bırakılmamış/isKinematic olan bir parçaysa bunu kamera takibine ALMA!
                Rigidbody rb = piece.GetComponentInParent<Rigidbody>();

                // Ağda doğmuş gerçek parça mı? (Client'ta bunlar kinematik görünür ama gerçektir)
                NetworkObject netObj = piece.GetComponentInParent<NetworkObject>();
                bool isNetworkedPiece = netObj != null && netObj.IsSpawned;

                if (rb != null && rb.isKinematic && !isNetworkedPiece)
                {
                    continue; // Hayalet veya taşınma aşamasındaki objeyi atla!
                }

                // Objeye ait Renderer üzerinden en üst tepe noktasını (bounds.max.y) al
                Renderer r = piece.GetComponentInChildren<Renderer>();
                float pieceTopY = (r != null) ? r.bounds.max.y : piece.transform.position.y;

                if (pieceTopY > highestY)
                {
                    highestY = pieceTopY;
                    foundPlacedPiece = true;
                }
            }

            // Hedef Y pozisyonunu hesapla
            float targetY = initialY;

            // Eğer platformda gerçekten bırakılmış bir parça varsa ve eşiği geçtiyse
            if (foundPlacedPiece && highestY > heightThreshold)
            {
                targetY = initialY + (highestY - heightThreshold);
            }

            // Kamerayı sadece Z ve X'i koruyup Y ekseninde yumuşakça kaydır
            Vector3 targetPosition = new Vector3(transform.position.x, targetY, transform.position.z);
            transform.position = Vector3.Lerp(transform.position, targetPosition, smoothSpeed * Time.deltaTime);
        }
    }
}