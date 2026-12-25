using System;
using System.Collections.Generic;
using UnityEngine;
using Category = Frontier.EventAudio.SoundCategory;

namespace Frontier
{
    // Imported clips belong to Resources. A match only owns the cursors, never
    // destroys the shared clips and never consumes the simulation random stream.
    internal sealed class FieldSoundBank
    {
        private sealed class Variants
        {
            public readonly List<AudioClip> Clips = new List<AudioClip>();
            public int Next;
        }

        private readonly Dictionary<Category, Variants> sets = new Dictionary<Category, Variants>();
        private readonly Dictionary<NoticeCue, AudioClip> notices = new Dictionary<NoticeCue, AudioClip>();
        private static readonly float[] Pitch = { 1, .966f, 1.022f, .987f, 1.035f, .976f, 1.012f };

        public FieldSoundBank()
        {
            var clips = Resources.LoadAll<AudioClip>("FieldSounds/Actions");
            Array.Sort(clips, (a,b) => string.CompareOrdinal(a.name,b.name));
            foreach (var clip in clips)
            {
                string name = clip.name;
                int suffix = name.LastIndexOf('_');
                if (suffix < 1 || !Enum.TryParse(name.Substring(0,suffix), out Category key))
                    throw new InvalidOperationException("Unknown sound variant " + name);
                if (!sets.TryGetValue(key, out var set)) sets[key] = set = new Variants();
                set.Clips.Add(clip);
            }
            foreach (var clip in Resources.LoadAll<AudioClip>("FieldSounds/Notices"))
                notices.Add((NoticeCue)Enum.Parse(typeof(NoticeCue),clip.name),clip);
        }

        public AudioClip Notice(NoticeCue cue) => notices[cue];

        public AudioClip Next(Category key, out float pitch)
        {
            var set = sets[key];
            int index = set.Next;
            set.Next = (index + 1) % (set.Clips.Count * Pitch.Length);
            pitch = Pitch[index % Pitch.Length];
            return set.Clips[index % set.Clips.Count];
        }

        public void Reset()
        {
            foreach (var set in sets.Values) set.Next = 0;
        }

        // The existing editor audit API returns a disposable, readable copy.
        public static AudioClip Copy(string path, string name)
        {
            var asset = Resources.Load<AudioClip>("FieldSounds/" + path);
            if (asset == null) throw new ArgumentOutOfRangeException(nameof(path),path,"Unknown sound");
            var samples = new float[asset.samples * asset.channels];
            if (!asset.GetData(samples,0)) throw new InvalidOperationException("Unreadable audio " + path);
            var copy = AudioClip.Create(name,asset.samples,asset.channels,asset.frequency,false);
            copy.SetData(samples,0);
            return copy;
        }
    }
}
