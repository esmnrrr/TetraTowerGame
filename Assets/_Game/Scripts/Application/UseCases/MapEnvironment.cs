using UnityEngine;
using Game.Domain.Pieces;

namespace Game.Application.UseCases
{
    /// Bir map sahnesinin "kalıcı karakteri". Sahneye bir tane konur.
    /// Boş bırakılan alan = o özellik yok (mutfak gibi varsayılan davranış).
    public class MapEnvironment : MonoBehaviour
    {
        public static MapEnvironment Current { get; private set; }

        [Header("Yüzey fiziği")]
        [Tooltip("Platformun collider'larına uygulanır. Friction Combine = Minimum olmalı.")]
        [SerializeField] private PhysicsMaterial boardSurface;

        [Tooltip("Tüm parçaların materyalinin yerine geçer (IgnoreMapSurface işaretli parçalar hariç).")]
        [SerializeField] private PhysicsMaterial pieceSurface;

        [Header("Platform görünümü (opsiyonel)")]
        [Tooltip("Dolu ise platformun materyalleri bununla DEĞİŞTİRİLİR (ileride ıslak texture'lı materyal için).")]
        [SerializeField] private Material boardLook;

        [Tooltip("Texture olmadan ıslak görünüm: platformun parlaklığı. 0 = kapalı, ~0.85 ıslak gösterir.")]
        [Range(0f, 1f)] [SerializeField] private float boardSmoothness = 0f;

        [Tooltip("Islak yüzey daha koyu görünür. 1 = değişmez, 0.8 = hafif koyu.")]
        [Range(0.5f, 1f)] [SerializeField] private float boardDarken = 1f;

        [Header("Her zaman açık map efektleri (opsiyonel)")]
        [SerializeField] private GameObject[] alwaysOnEffects;

        [Header("Briefing")]
        [SerializeField, TextArea(1, 3)] private string ruleHint;
        public string RuleHint => ruleHint;

        private void Awake()
        {
            Current = this;   // Awake, tüm Start'lardan önce çalışır

            foreach (GameObject fx in alwaysOnEffects)
                if (fx != null) Instantiate(fx);
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        public PhysicsMaterial ResolvePieceMaterial(PieceDefinition def)
        {
            if (def == null) return null;
            if (def.IgnoreMapSurface || pieceSurface == null) return def.PhysicsMaterial;
            return pieceSurface;
        }

        /// FİZİK: sadece oyunu yöneten tarafta (host / solo) çağrılır.
        public void ApplyToBoard(GameObject board)
        {
            if (boardSurface == null || board == null) return;

            foreach (Collider c in board.GetComponentsInChildren<Collider>())
                c.sharedMaterial = boardSurface;
        }

        /// GÖRSEL: her oyuncuda, platformun kendisi çağırır (BoardLookApplier).
        public void ApplyLook(GameObject board)
        {
            if (board == null) return;

            if (boardLook != null)
            {
                foreach (Renderer r in board.GetComponentsInChildren<Renderer>())
                {
                    var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                    for (int i = 0; i < mats.Length; i++) mats[i] = boardLook;
                    r.sharedMaterials = mats;
                }
            }

            if (boardSmoothness > 0f || boardDarken < 1f)
            {
                var block = new MaterialPropertyBlock();
                foreach (Renderer r in board.GetComponentsInChildren<Renderer>())
                {
                    r.GetPropertyBlock(block);

                    if (boardSmoothness > 0f)
                        block.SetFloat("_Smoothness", boardSmoothness);

                    if (boardDarken < 1f)
                    {
                        Color c = r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor")
                            ? r.sharedMaterial.GetColor("_BaseColor")
                            : Color.white;
                        block.SetColor("_BaseColor", c * boardDarken);
                    }

                    r.SetPropertyBlock(block);
                }
            }
        }
    }
}