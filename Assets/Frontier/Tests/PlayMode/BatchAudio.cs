#if UNITY_EDITOR
using UnityEngine;

namespace Frontier.Tests
{
    internal static class BatchAudio
    {
        // Exercise playback, mixing and pause controls without sending the test
        // suite to the desktop speakers. Leave interactive Play Mode unchanged.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void SilenceTestOutput()
        {
            if(Application.isBatchMode)AudioListener.volume=0f;
        }
    }
}
#endif
