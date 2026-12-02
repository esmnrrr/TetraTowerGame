using UnityEngine;

namespace Game.Application.UseCases
{
    /// Kule yüksekliğini ölçer. Taban = platformun üst yüzeyi (başlangıçtaki hâli).
    public class TowerHeightMeter : MonoBehaviour
    {
        [SerializeField] private float horizontalMargin = 1f;

        public float BaselineY { get; private set; }
        public Bounds BoardBounds { get; private set; }

        public void SetBaseline(GameObject board)
        {
            Bounds b = new Bounds(board.transform.position, Vector3.zero);
            bool first = true;
            foreach (Renderer r in board.GetComponentsInChildren<Renderer>())
            {
                if (first) { b = r.bounds; first = false; }
                else b.Encapsulate(r.bounds);
            }
            BoardBounds = b;

            // Platform prefab'ında "HeightBaseline" adlı boş bir çocuk varsa taban orasıdır,
            // yoksa tüm renderer'ların en üst noktası kullanılır.
            Transform marker = board.transform.Find("HeightBaseline");
            BaselineY = marker != null ? marker.position.y : b.max.y;
        }

        public float Measure()
        {
            float top = BaselineY;

            foreach (GameObject piece in GameObject.FindGameObjectsWithTag("Piece"))
            {
                Rigidbody rb = piece.GetComponentInParent<Rigidbody>();
                if (rb != null && rb.isKinematic) continue;   // ghost veya henüz bırakılmamış

                foreach (Renderer r in piece.GetComponentsInChildren<Renderer>())
                {
                    // Tabloya/yere düşmüş parçalar sayılmasın: platformun yatay aralığında olmalı
                    if (Mathf.Abs(r.bounds.center.x - BoardBounds.center.x) > BoardBounds.extents.x + horizontalMargin) continue;
                    top = Mathf.Max(top, r.bounds.max.y);
                }
            }

            return top - BaselineY;
        }
    }
}