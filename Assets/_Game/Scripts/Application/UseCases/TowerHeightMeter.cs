using UnityEngine;

namespace Game.Application.UseCases
{
    /// Kule yüksekliğini ölçer. Taban = platformun üst yüzeyi (başlangıçtaki hâli).
    public class TowerHeightMeter : MonoBehaviour
    {
        [SerializeField] private float horizontalMargin = 0.1f;

        public float BaselineY { get; private set; }
        public Bounds BoardBounds { get; private set; }

        [Tooltip("Tabanı elle yukarı/aşağı kaydırmak için (metre).")]
        [SerializeField] private float baselineOffset = 0f;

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

            // 1) Platform prefab'ında "HeightBaseline" adlı boş bir çocuk varsa taban orasıdır
            Transform marker = board.transform.Find("HeightBaseline");
            if (marker != null)
            {
                BaselineY = marker.position.y + baselineOffset;
                Debug.Log($"[Height] Taban = HeightBaseline marker: Y={BaselineY:0.00}");
                return;
            }

            // 2) Platformun tam ortasındaki üst yüzeyi bul (yukarıdan aşağı ışın, sadece platformun kendi collider'larına)
            Physics.SyncTransforms();
            Ray ray = new Ray(new Vector3(b.center.x, b.max.y + 1f, board.transform.position.z), Vector3.down);

            bool hit = false;
            float topY = float.NegativeInfinity;
            foreach (Collider c in board.GetComponentsInChildren<Collider>())
            {
                if (c.Raycast(ray, out RaycastHit h, b.size.y + 2f) && h.point.y > topY)
                {
                    topY = h.point.y;
                    hit = true;
                }
            }

            BaselineY = (hit ? topY : b.max.y) + baselineOffset;
            Debug.Log($"[Height] Platform bounds Y: {b.min.y:0.00} .. {b.max.y:0.00} | orta yüzey: {(hit ? topY.ToString("0.00") : "BULUNAMADI, bounds kullanıldı")} | Taban Y={BaselineY:0.00}");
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