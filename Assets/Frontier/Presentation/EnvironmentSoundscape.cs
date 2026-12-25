using System;
using UnityEngine;

namespace Frontier
{
    // Two seamless stereo loops share the existing environment voice and volume
    // control. Their different lengths keep the combined bed from repeating in sync.
    internal sealed class EnvironmentSoundscape
    {
        private const int Rate = AmbientSoundClips.SampleRate;
        private static readonly Vector2[] Directions =
        {
            Vector2.right, Vector2.up, Vector2.left, Vector2.down,
            new Vector2(.707f,.707f), new Vector2(-.707f,.707f),
            new Vector2(-.707f,-.707f), new Vector2(.707f,-.707f)
        };
        private readonly float[] canopy, shore;
        private int forestCursor, riverCursor;
        private float level;
        private volatile float target;
        private volatile int generation;
        private int observed;
        public float ShoreLevel => target;

        public EnvironmentSoundscape()
        {
            canopy = Samples("Canopy");
            shore = Samples("Shore");
        }

        private static float[] Samples(string name)
        {
            var clip = Resources.Load<AudioClip>("FieldSounds/Environment/" + name);
            if (clip == null || clip.frequency != Rate || clip.channels != 2)
                throw new InvalidOperationException("Invalid environment sound " + name);
            float[] samples = new float[clip.samples * 2];
            if (!clip.GetData(samples,0)) throw new InvalidOperationException("Unreadable environment sound " + name);
            return samples;
        }

        public AudioClip CreateLoop() =>
            AudioClip.Create("Canopy and river",Rate * 240,2,Rate,true,Read);

        public void Follow(World world, int player, Vector2 focus, bool restart)
        {
            float water = 0;
            if (world.Layout.HasWater)
            {
                // The camera sees terrain only. Never query boats, fishing orders,
                // or unexplored river bends for a local ambience contribution.
                if (world.IsWater(focus)) water = .42f;
                foreach (var direction in Directions)
                {
                    Vector2 near = focus + 3.5f * direction, far = focus + 8 * direction;
                    if (world.Fog.At(player,near) == VisibilityState.Visible && world.IsWater(near)) water += .135f;
                    if (world.Fog.At(player,far) == VisibilityState.Visible && world.IsWater(far)) water += .055f;
                }
            }
            target = Mathf.Clamp01(water);
            if (restart) generation++;
        }

        public void Silence() { target = 0; generation++; }

        // Audio thread. The reader owns both cursors and never touches the world,
        // Resources, or any other Unity object. No per-buffer allocations.
        private void Read(float[] output)
        {
            int epoch = generation;
            float goal = target;
            if (epoch != observed) { observed = epoch; level = goal; }
            for (int i = 0; i < output.Length; i += 2)
            {
                level += (goal - level) * (1f / (.23f * Rate));
                float wind = 1 - .52f * level;
                output[i] = canopy[forestCursor] * wind + shore[riverCursor] * level;
                output[i+1] = canopy[forestCursor+1] * wind + shore[riverCursor+1] * level;
                if ((forestCursor += 2) >= canopy.Length) forestCursor = 0;
                if ((riverCursor += 2) >= shore.Length) riverCursor = 0;
            }
        }
    }
}
