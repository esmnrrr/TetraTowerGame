using UnityEngine;

namespace Game.Presentation.UI
{
    /// Hedef yüksekliği oyun dünyasında yatay bir çizgi olarak gösterir.
    public class GoalLineView : MonoBehaviour
    {
        [SerializeField] private Material lineMaterial;
        [SerializeField] private Color color = new Color(1f, 0.85f, 0.2f, 0.9f);
        [SerializeField] private float width = 0.06f;

        private LineRenderer line;

        public void Show(Bounds board, float y)
        {
            if (line == null)
            {
                line = gameObject.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.positionCount = 2;
                line.sharedMaterial = lineMaterial;
                line.startWidth = line.endWidth = width;
                line.startColor = line.endColor = color;
            }

            float half = board.extents.x + 1.5f;
            line.SetPosition(0, new Vector3(board.center.x - half, y, board.center.z));
            line.SetPosition(1, new Vector3(board.center.x + half, y, board.center.z));
            line.enabled = true;
        }

        public void Hide() { if (line != null) line.enabled = false; }
    }
}