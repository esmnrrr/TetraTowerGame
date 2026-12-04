using System;
using UnityEngine;

namespace Game.Application.UseCases
{
    /// Sadece geri sayar ve olay fırlatır. Oyun kuralını bilmez.
    public class LevelTimer : MonoBehaviour
    {
        public event Action<float> Ticked;   // kalan saniye
        public event Action TimeUp;

        public float Remaining { get; private set; }
        public bool IsActive { get; private set; }

        private bool running;

        public void Initialize(float seconds)
        {
            Remaining = Mathf.Max(1f, seconds);
            IsActive = true;
            running = true;   // oyun zaten seçim aşamasında başlıyor
            Ticked?.Invoke(Remaining);
        }

        public void Resume() { if (IsActive) running = true; }
        public void Pause() { running = false; }

        public void Stop()
        {
            running = false;
            IsActive = false;   // Remaining son değerinde kalır (yıldız hesabı için)
        }

        private void Update()
        {
            if (!IsActive || !running) return;

            Remaining -= Time.deltaTime;   // pause menüsünde timeScale=0 olduğu için otomatik durur

            if (Remaining <= 0f)
            {
                Remaining = 0f;
                Ticked?.Invoke(0f);
                Stop();
                TimeUp?.Invoke();
                return;
            }

            Ticked?.Invoke(Remaining);
        }
    }
}