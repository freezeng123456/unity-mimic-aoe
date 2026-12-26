using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Frontier.Tests
{
    public sealed class FieldSoundBankTests
    {
        [Test] public void EveryGameplayCueHasAReadableImportedClipWithHeadroom()
        {
            var actions = Resources.LoadAll<AudioClip>("FieldSounds/Actions");
            var notices = Resources.LoadAll<AudioClip>("FieldSounds/Notices");
            foreach (EventAudio.SoundCategory kind in Enum.GetValues(typeof(EventAudio.SoundCategory)))
            {
                if (kind == EventAudio.SoundCategory.Notice) continue;
                Assert.IsTrue(actions.Any(c => c.name == kind + "_1"),kind.ToString());
            }
            foreach (NoticeCue cue in Enum.GetValues(typeof(NoticeCue)))
                if (cue != NoticeCue.None) Assert.AreEqual(1,notices.Count(c => c.name == cue.ToString()),cue.ToString());
            foreach (var clip in actions.Concat(notices))
            {
                Assert.AreEqual(1,clip.channels,clip.name);
                Assert.AreEqual(22050,clip.frequency,clip.name);
                var data = new float[clip.samples];
                Assert.IsTrue(clip.GetData(data,0),clip.name);
                Assert.AreEqual(0,data[0],clip.name);
                Assert.AreEqual(0,data[data.Length - 1],clip.name);
                float peak = 0;
                foreach (float v in data) peak = Mathf.Max(peak,Mathf.Abs(v));
                Assert.That(peak,Is.InRange(.03f,.95f),clip.name);
            }
        }

        [Test] public void EnvironmentalBedsLoopWithoutASilentGapOrLargeBoundaryJump()
        {
            foreach (var name in new[]{"Canopy","Shore"})
            {
                var clip = Resources.Load<AudioClip>("FieldSounds/Environment/" + name);
                Assert.IsNotNull(clip,name);
                Assert.AreEqual(2,clip.channels);
                Assert.AreEqual(22050,clip.frequency);
                var data = new float[2 * clip.samples];
                Assert.IsTrue(clip.GetData(data,0));
                for (int c = 0;c < 2;c++)
                {
                    int last = data.Length - 2 + c;
                    Assert.Less(Mathf.Abs(data[c] - data[last]),.05f,name);
                    double energy = 0;
                    for (int i = 0;i < 1024;i+=2)
                        energy += data[c+i]*data[c+i] + data[last-i]*data[last-i];
                    Assert.Greater(energy,.01,name);

                    // A seamless bed can still buzz. Average aligned 100 ms blocks
                    // to isolate the fixed 10 Hz comb from the moving background.
                    int period=clip.frequency/10;
                    int blocks=clip.samples/period;
                    double coherent=0,total=0;
                    for(int k=0;k<period;k++)
                    {
                        double sum=0;
                        for(int block=0;block<blocks;block++)
                        {
                            double sample=data[(block*period+k)*2+c];
                            sum+=sample;total+=sample*sample;
                        }
                        coherent+=sum*sum/blocks;
                    }
                    Assert.Less(coherent/total,.015,name+" has a repeating 100 ms buzz");
                }
            }
        }
    }
}
