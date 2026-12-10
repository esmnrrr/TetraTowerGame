using TMPro;
using UnityEngine;

namespace Game.Presentation.UI
{
    /// Pathway altındaki world sekmesi: seçili/kilitli/yakında durumlarını gösterir.
    public class WorldTabView : MonoBehaviour
    {
        public enum TabState { Open, Locked, ComingSoon }

        [SerializeField] private RectTransform visual;       // butonun içindeki ikon/resim objesi
        [SerializeField] private GameObject selectedMark;    // seçiliyken açılan parlama/çizgi
        [SerializeField] private GameObject lockIcon;        // kilitliyken açılan kilit simgesi
        [SerializeField] private TMP_Text statusText;        // "5 STARS" veya "SOON"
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

        public void SetState(TabState state, int starsNeeded = 0)
        {
            if (lockIcon != null) lockIcon.SetActive(state == TabState.Locked);

            if (statusText != null)
            {
                statusText.gameObject.SetActive(state != TabState.Open);
                statusText.text = state == TabState.Locked ? $"{starsNeeded} STARS" : "SOON";
            }
        }

        private void Update()
        {
            Vector2 goal = basePos + Vector2.up * targetLift;
            visual.anchoredPosition = Vector2.Lerp(visual.anchoredPosition, goal, Time.unscaledDeltaTime * speed);
        }
    }
}