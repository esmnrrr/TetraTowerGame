using UnityEngine;

namespace Game.Presentation.UI
{
    /// Pathway altındaki world sekmesi: seçiliyse görseli yukarı kayar, işaret objesi açılır.
    public class WorldTabView : MonoBehaviour
    {
        [SerializeField] private RectTransform visual;       // butonun içindeki ikon/resim objesi
        [SerializeField] private GameObject selectedMark;    // opsiyonel: parlama, çerçeve, alt çizgi
        [SerializeField] private float liftPixels = 16f;
        [SerializeField] private float speed = 14f;

        private Vector2 basePos;
        private float targetLift;
        private bool initialized;

        private void Awake() => Init();

        private void Init()
        {
            if (initialized) return;
            basePos = visual.anchoredPosition;
            initialized = true;
        }

        public void SetSelected(bool selected, bool instant = false)
        {
            Init();
            targetLift = selected ? liftPixels : 0f;
            if (selectedMark != null) selectedMark.SetActive(selected);
            if (instant) visual.anchoredPosition = basePos + Vector2.up * targetLift;
        }

        private void Update()
        {
            Vector2 goal = basePos + Vector2.up * targetLift;
            visual.anchoredPosition = Vector2.Lerp(visual.anchoredPosition, goal, Time.unscaledDeltaTime * speed);
        }
    }
}