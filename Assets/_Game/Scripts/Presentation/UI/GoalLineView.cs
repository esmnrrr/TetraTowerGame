using UnityEngine;

namespace Game.Presentation.UI
{
    /// Hedef yüksekliği oyun dünyasında yatay bir çizgi olarak gösterir.
    public class GoalLineView : MonoBehaviour
    {
        [SerializeField] private Material lineMaterial;
        [SerializeField] private Color color = new Color(1f, 0.85f, 0.2f, 0.9f);
        [SerializeField] private float width = 0.008f;
        [SerializeField] private float sideMargin = 0.1f;

        private LineRenderer line;
        [SerializeField] private Color reachedColor = new Color(0.3f, 1f, 0.4f, 1f);
        private bool reached;

        public void Show(Bounds board, float y)
        {
            if (line == null)
            {
                line = gameObject.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.numCapVertices = 0;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
            }

            // Değerler her Show'da uygulanır, böylece Inspector'daki güncel değer kullanılır
            line.sharedMaterial = lineMaterial;
            line.widthMultiplier = 1f;
            line.startWidth = line.endWidth = width;
            reached = false;
            line.startColor = line.endColor = color;

            float half = board.extents.x + sideMargin;
            line.SetPosition(0, new Vector3(board.center.x - half, y, board.center.z));
            line.SetPosition(1, new Vector3(board.center.x + half, y, board.center.z));
            line.enabled = true;
        }

        public void SetReached(bool value)
        {
            if (line == null || reached == value) return;
            reached = value;
            line.startColor = line.endColor = value ? reachedColor : color;
        }

        public void Hide() { if (line != null) line.enabled = false; }
    }
}