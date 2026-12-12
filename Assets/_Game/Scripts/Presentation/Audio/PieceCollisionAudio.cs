using UnityEngine;

namespace Game.Presentation.Audio
{
    public class PieceCollisionAudio : MonoBehaviour
    {
        public AudioClip impactSound;

        [Tooltip("Sesin çalması için gereken minimum çarpışma hızı")]
        public float minImpactVelocity = 1.5f;

        private void OnCollisionEnter(Collision collision)
        {
            float speed = collision.relativeVelocity.magnitude;
            if (speed < minImpactVelocity || impactSound == null) return;

            // Dünya minyatür olduğu için düşme hızları düşük; 5'e bölmek sesi duyulur tutar.
            SfxPlayer.PlayClip(impactSound, Mathf.Clamp01(speed / 5f));
        }
    }
}