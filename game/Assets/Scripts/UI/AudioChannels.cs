using System.Collections.Generic;
using UnityEngine;

namespace BaGio12.Gameplay
{
    public enum AudioChannel { Effects, Interface }

    public static class AudioChannels
    {
        static readonly float[] levels = { 1, 1 };
        static readonly List<(AudioSource source, AudioChannel channel, float baseline)> sources = new List<(AudioSource, AudioChannel, float)>();

        public static float Level(AudioChannel channel) => levels[(int)channel];

        public static void Set(AudioChannel channel, float level)
        {
            levels[(int)channel] = Mathf.Clamp01(level);
            sources.RemoveAll(entry => entry.source == null);
            foreach (var (source, kind, baseline) in sources)
                if (kind == channel) source.volume = baseline * levels[(int)channel];
        }

        public static AudioSource Bind(AudioSource source, AudioChannel channel, float baseline = 1)
        {
            sources.RemoveAll(entry => entry.source == null || entry.source == source);
            sources.Add((source, channel, baseline));
            source.volume = baseline * levels[(int)channel];
            return source;
        }
    }
}
