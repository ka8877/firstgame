using System;
using System.Collections.Generic;
using UnityEngine;

namespace PathOfDawn.Presentation
{
    internal sealed class GospelSpeechTrack
    {
        const string ResourcePath = "Voice/GospelNativity/speech-articulation";
        static Dictionary<string, GospelSpeechTrack> tracks;
        readonly float rate;
        readonly byte[] weights;

        [Serializable] sealed class Catalog { public int frameRate; public Entry[] clips; }
        [Serializable] sealed class Entry { public string name, weights; }

        GospelSpeechTrack(float rate, byte[] weights)
        {
            this.rate = rate;
            this.weights = weights;
        }

        internal static GospelSpeechTrack ForClip(AudioClip clip)
        {
            if (!clip) return null;
            if (tracks == null)
            {
                var asset = Resources.Load<TextAsset>(ResourcePath);
                var catalog = asset ? JsonUtility.FromJson<Catalog>(asset.text) : null;
                tracks = new Dictionary<string, GospelSpeechTrack>(StringComparer.Ordinal);
                if (catalog?.clips != null && catalog.frameRate > 0)
                {
                    foreach (var entry in catalog.clips)
                    {
                        var values = Convert.FromBase64String(entry.weights);
                        if (values.Length >= 3 && values.Length % 3 == 0)
                            tracks.Add(entry.name, new GospelSpeechTrack(catalog.frameRate, values));
                    }
                }
            }
            return tracks.TryGetValue(clip.name, out var track) ? track : null;
        }

        // Playback can seek, pause or begin late on WebGL. Locate each pose from
        // the sound source clock, including each recorded breath or closed lip.
        internal Vector3 At(float seconds)
        {
            float frame = Mathf.Max(0, seconds) * rate;
            int first = Mathf.FloorToInt(frame), offset = first * 3;
            if (offset + 2 >= weights.Length) return Vector3.zero;
            int next = Mathf.Min(offset + 3, weights.Length - 3);
            return Vector3.Lerp(new Vector3(weights[offset], weights[offset + 1], weights[offset + 2]),
                new Vector3(weights[next], weights[next + 1], weights[next + 2]), frame - first);
        }
    }
}
