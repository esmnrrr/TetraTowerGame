using System.Collections;
using TMPro;
using UnityEngine;

namespace Game.Presentation.UI
{
    public class TimerView : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private int warningThreshold = 10;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color warningColor = new Color32(231, 76, 60, 255);

        private int lastShown = -1;

        public void SetTime(float remaining)
        {
            gameObject.SetActive(true);

            int s = Mathf.CeilToInt(remaining);
            if (s == lastShown) return;      // metni sadece saniye değişince güncelle
            lastShown = s;

            label.text = $"{s / 60}:{s % 60:00}";
            bool warning = s <= warningThreshold;
            label.color = warning ? warningColor : normalColor;

            if (warning) { StopAllCoroutines(); StartCoroutine(Pulse()); }
        }

        public void Hide()
        {
            lastShown = -1;
            gameObject.SetActive(false);
        }

        private IEnumerator Pulse()
        {
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                float sc = 1f + 0.2f * Mathf.Sin(Mathf.Clamp01(t / 0.25f) * Mathf.PI);
                transform.localScale = new Vector3(sc, sc, 1f);
                yield return null;
            }
            transform.localScale = Vector3.one;
        }
    }
}