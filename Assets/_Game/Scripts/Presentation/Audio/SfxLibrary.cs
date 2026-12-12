using System;
using UnityEngine;

namespace Game.Presentation.Audio
{
    public enum Sfx { UiClick, StarPop, LevelComplete, TimeWarning, StartLevel }

    [CreateAssetMenu(menuName = "Game/Sfx Library", fileName = "SfxLibrary")]
    public class SfxLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public Sfx id;
            [Tooltip("Birden fazla klip koyarsan her seferinde rastgele biri çalar")]
            public AudioClip[] clips;
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("Her çalışta rastgele perde; (1,1) = sabit")]
            public Vector2 pitchRange = Vector2.one;
        }

        [SerializeField] private Entry[] entries;

        public bool TryGet(Sfx id, out Entry entry)
        {
            foreach (Entry e in entries)
            {
                if (e.id == id && e.clips != null && e.clips.Length > 0) { entry = e; return true; }
            }
            entry = null;
            return false;
        }
    }
}