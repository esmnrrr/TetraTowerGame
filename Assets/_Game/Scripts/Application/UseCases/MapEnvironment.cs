using UnityEngine;

namespace Game.Application.UseCases
{
    /// Bir map sahnesinin "kalıcı karakteri". Sahneye bir tane konur.
    /// Boş bırakılan alan = o özellik yok (mutfak gibi varsayılan davranış).
    public class MapEnvironment : MonoBehaviour
    {
        public static MapEnvironment Current { get; private set; }

        [Header("Yüzey fiziği (kaygan zemin vb.)")]
        [Tooltip("Platformun collider'larına uygulanır. Friction Combine = Minimum olmalı.")]
        [SerializeField] private PhysicsMaterial boardSurface;

        [Tooltip("Tüm parçaların PieceDefinition materyalinin yerine geçer. Boş = parçalar kendi materyalini kullanır.")]
        [SerializeField] private PhysicsMaterial pieceSurface;

        [Header("Her zaman açık map efektleri (opsiyonel)")]
        [SerializeField] private GameObject[] alwaysOnEffects;

        private void Awake()
        {
            Current = this;   // Awake, tüm Start'lardan önce çalışır: LevelManager hazır bulur

            foreach (GameObject fx in alwaysOnEffects)
                if (fx != null) Instantiate(fx);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        public PhysicsMaterial ResolvePieceMaterial(PhysicsMaterial original)
            => pieceSurface != null ? pieceSurface : original;

        public void ApplyToBoard(GameObject board)
        {
            if (boardSurface == null || board == null) return;

            foreach (Collider c in board.GetComponentsInChildren<Collider>())
                c.sharedMaterial = boardSurface;
        }
    }
}