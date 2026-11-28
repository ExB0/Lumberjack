using System;
using System.Collections.Generic;
using UnityEngine;

namespace Audio
{
    public static class AudioRegistry
    {
        private static readonly List<Voiceover> _all = new List<Voiceover>();

        public static IReadOnlyList<Voiceover> All => _all;

        public static event Action<Voiceover> Registered;
        public static event Action<Voiceover> Unregistered;

        public static void Register(Voiceover voiceover)
        {
            if (voiceover == null || _all.Contains(voiceover))
            {
                return;
            }
            _all.Add(voiceover);
            Registered?.Invoke(voiceover);
        }

        public static void Unregister(Voiceover voiceover)
        {
            if (voiceover == null || !_all.Remove(voiceover))
            {
                return;
            }
            Unregistered?.Invoke(voiceover);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _all.Clear();
            Registered = null;
            Unregistered = null;
        }
    }
}