using UnityEngine;

namespace Frontier
{
    public static class ActivitySoundClips
    {
        public static AudioClip Create(EventAudio.SoundCategory category)
        {
            if (!EventAudio.IsActivity(category) && category != EventAudio.SoundCategory.Heal)
                throw new System.ArgumentOutOfRangeException(nameof(category));
            return FieldSoundBank.Copy("Actions/" + category + "_1", "Activity " + category);
        }
    }
}
