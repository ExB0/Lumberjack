using System;
using System.Collections.Generic;
using UnityEngine;

namespace Audio
{
    public static class AudioRegistry
    {
        private static readonly List<Voiceover> _all = new List<Voiceover>();

        public static IReadOnlyList<Voiceover> All => _all;

        public static event Action<Voiceover> OnRegistered;
        public static event Action<Voiceover> OnUnregistered;

        public static void Register(Voiceover voiceover)
        {
            if (voiceover == null || _all.Contains(voiceover)) return;
            _all.Add(voiceover);
            OnRegistered?.Invoke(voiceover);
        }

        public static void Unregister(Voiceover voiceover)
        {
            if (voiceover == null || !_all.Remove(voiceover)) return;
            OnUnregistered?.Invoke(voiceover);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _all.Clear();
            OnRegistered = null;
            OnUnregistered = null;
        }
    }
}