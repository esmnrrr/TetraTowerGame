using UnityEngine;

namespace Game.Presentation.Camera
{
    /// Tracker'dan sonra çalışır (order 100), her karede kendi ofsetini geri alıp yenisini ekler.
    [DefaultExecutionOrder(100)]
    public class CameraShake : MonoBehaviour
    {
        private Vector3 lastOffset;
        private float timeLeft;
        private float duration;
        private float magnitude;

        public void Shake(float seconds, float strength)
        {
            duration = Mathf.Max(0.01f, seconds);
            timeLeft = duration;
            magnitude = strength;
        }

        private void LateUpdate()
        {
            transform.position -= lastOffset;
            lastOffset = Vector3.zero;

            if (timeLeft <= 0f) return;

            timeLeft -= Time.unscaledDeltaTime;
            float fade = Mathf.Clamp01(timeLeft / duration);
            lastOffset = (Vector3)Random.insideUnitCircle * (magnitude * fade);
            transform.position += lastOffset;
        }
    }
}