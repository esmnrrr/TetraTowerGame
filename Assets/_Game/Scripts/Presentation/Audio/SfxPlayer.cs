using UnityEngine;
using UnityEngine.Audio;

namespace Game.Presentation.Audio
{
    /// UI ve efekt sesleri için tek giriş noktası.
    public static class SfxPlayer
    {
        private static AudioSource source;
        private static SfxLibrary library;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            library = Resources.Load<SfxLibrary>("Audio/SfxLibrary");
            if (library == null) Debug.LogWarning("[Sfx] Resources/Audio/SfxLibrary bulunamadı; sadece PlayClip çalışır.");

            var go = new GameObject("[SfxPlayer]");
            Object.DontDestroyOnLoad(go);
            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;

            var mixer = Resources.Load<AudioMixer>("Audio/MainMixer");
            if (mixer != null)
            {
                AudioMixerGroup[] groups = mixer.FindMatchingGroups("SFX");
                if (groups.Length > 0) source.outputAudioMixerGroup = groups[0];
            }
        }

        public static void Play(Sfx id, float pitchMultiplier = 1f)
        {
            if (source == null || library == null) return;
            if (!library.TryGet(id, out SfxLibrary.Entry entry)) return;

            AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];
            float pitch = entry.pitchRange.y > 0f
                ? Random.Range(entry.pitchRange.x, entry.pitchRange.y)
                : 1f;
            float vol = entry.volume > 0f ? entry.volume : 1f;
            source.PlayOneShot(clip, vol);
        }

        public static void PlayClip(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (source == null || clip == null) return;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }
    }
}