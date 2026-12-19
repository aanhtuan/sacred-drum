using System;
using UnityEngine;

namespace SacredDrum.Gameplay
{
    [Flags]
    public enum DrumFragmentId
    {
        None = 0,
        CanhDong = 1,
        GiengLang = 2,
        Both = CanhDong | GiengLang
    }

    public static class DrumFragments
    {
        public static DrumFragmentId Collected { get; private set; }
        public static bool HasBoth => Collected == DrumFragmentId.Both;

        // Call from the successful pickup interaction in each level.
        public static void Record(DrumFragmentId fragment) => Collected |= fragment & DrumFragmentId.Both;
        public static void Clear(DrumFragmentId fragment) => Collected &= ~fragment;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() => Collected = DrumFragmentId.None;
    }
}
