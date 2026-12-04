using UnityEngine;
using Game.Domain.Pieces;

namespace Game.Presentation.Input
{
    /// Rakibin tuttuğu parçayı yarı saydam, sadece görsel bir kopya olarak gösterir.
    /// Ağı bilmez; dışarıdan Begin / MoveTo / Clear ile sürülür.
    public class OpponentGhostView : MonoBehaviour
    {
        [SerializeField] private Material ghostMaterial;
        [SerializeField] private float smoothing = 18f;

        private GameObject ghost;
        private Vector3 targetPos;
        private Quaternion targetRot;

        public void Begin(PieceDefinition def)
        {
            Clear();
            if (def == null || def.Prefab == null) return;

            ghost = Instantiate(def.Prefab);
            ConvertToGhost(ghost);
            ghost.SetActive(false); // ilk konum gelene kadar görünmesin
        }

        public void MoveTo(Vector3 pos, Quaternion rot)
        {
            if (ghost == null) return;

            targetPos = pos;
            targetRot = rot;

            if (!ghost.activeSelf)
            {
                ghost.transform.SetPositionAndRotation(pos, rot); // ilk seferde ışınlan
                ghost.SetActive(true);
            }
        }

        public void Clear()
        {
            if (ghost != null) Destroy(ghost);
            ghost = null;
        }

        private void Update()
        {
            if (ghost == null || !ghost.activeSelf) return;

            float k = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
            ghost.transform.position = Vector3.Lerp(ghost.transform.position, targetPos, k);
            ghost.transform.rotation = Quaternion.Slerp(ghost.transform.rotation, targetRot, k);
        }

        private void OnDestroy() => Clear();

        /// Kamera/çöküş kodu bunu kule sanmasın: Untagged, çarpışma yok, fizik yok, script yok.
        private void ConvertToGhost(GameObject go)
        {
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                t.gameObject.tag = "Untagged";

            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;

            foreach (Rigidbody rb in go.GetComponentsInChildren<Rigidbody>(true))
            {
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.detectCollisions = false;
            }

            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                mb.enabled = false;

            if (ghostMaterial == null) return;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                for (int i = 0; i < mats.Length; i++) mats[i] = ghostMaterial;
                r.sharedMaterials = mats;
            }
        }
    }
}