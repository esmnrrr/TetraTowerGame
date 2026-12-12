using UnityEngine;

namespace Game.Presentation.Audio
{
    public class PieceCollisionAudio : MonoBehaviour
    {
        public AudioClip impactSound;

        [Tooltip("Sesin çalması için gereken minimum çarpışma hızı")]
        public float minImpactVelocity = 1.5f;

        [SerializeField] private ParticleSystem dustPrefab;
        private bool dustPlayed;

        private void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (speed < minImpactVelocity || impactSound == null) return;
            if (dustPrefab != null && !dustPlayed)
            {
                dustPlayed = true;   // sadece ilk çarpışmada
                var fx = Instantiate(dustPrefab, collision.GetContact(0).point, Quaternion.identity);
                fx.Play();
                Destroy(fx.gameObject, 1.5f);
            }

            // Dünya minyatür olduğu için düşme hızları düşük; 5'e bölmek sesi duyulur tutar.
            SfxPlayer.PlayClip(impactSound, Mathf.Clamp01(speed / 5f));
        }
    }
}