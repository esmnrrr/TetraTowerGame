using UnityEngine;

namespace Game.Application.UseCases
{
    public class WindForceController : MonoBehaviour
    {
        [Header("Wind Settings")]
        public Vector3 windForce = new Vector3(3f, 0, 0);
        public float windGustInterval = 5f;
        public float gustDuration = 1.5f;

        [Header("Audio (opsiyonel)")]
        public AudioSource gustAudio;

        [Header("Visual Effects")]
        public ParticleSystem windParticles;

        private float timer = 0f;
        private bool isGusting;      // artık sınıf alanı: Update de görebilir
        private bool stopped;        // level bitince true olur

        private void Start()
        {
            if (windParticles != null)
            {
                if (windForce != Vector3.zero)
                    windParticles.transform.rotation = Quaternion.LookRotation(windForce);

                var emission = windParticles.emission;
                emission.enabled = false;
            }
        }

        // SES: Update'te, çünkü FixedUpdate timeScale 0 iken hiç çalışmaz
        private void Update()
        {
            if (gustAudio == null) return;

            bool wantSound = isGusting && !stopped && Time.timeScale > 0f;

            if (wantSound && !gustAudio.isPlaying) gustAudio.Play();
            else if (!wantSound && gustAudio.isPlaying) gustAudio.Stop();
        }

        // FİZİK + PARTİKÜL
        private void FixedUpdate()
        {
            if (stopped) return;

            timer += Time.fixedDeltaTime;
            isGusting = (timer % windGustInterval) < gustDuration;

            if (windParticles != null)
            {
                var emission = windParticles.emission;
                emission.enabled = isGusting;
            }

            if (isGusting)
            {
                GameObject[] pieces = GameObject.FindGameObjectsWithTag("Piece");
                foreach (var piece in pieces)
                {
                    Rigidbody rb = piece.GetComponent<Rigidbody>();
                    if (rb != null && !rb.isKinematic)
                        rb.AddForce(windForce, ForceMode.Force);
                }
            }
        }

        // Level bitince LevelManager bunu çağırır
        public void StopEffects()
        {
            stopped = true;
            isGusting = false;

            if (gustAudio != null) gustAudio.Stop();

            if (windParticles != null)
            {
                var emission = windParticles.emission;
                emission.enabled = false;
            }
        }

        private void OnDisable()
        {
            if (gustAudio != null) gustAudio.Stop();
        }
    }
}