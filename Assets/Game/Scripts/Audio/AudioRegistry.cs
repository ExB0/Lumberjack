using System;
using System.Collections.Generic;
using UnityEngine;

namespace Audio
{
    public static class AudioRegistry
    {
        private static readonly List<Voiceover> RegisteredVoices = new List<Voiceover>();

        public static event Action<Voiceover> Registered;

        public static event Action<Voiceover> Unregistered;

        public static IReadOnlyList<Voiceover> All => RegisteredVoices;

        public static void Register(Voiceover voiceover)
        {
            if (voiceover == null || RegisteredVoices.Contains(voiceover))
            {
                return;
            }

            RegisteredVoices.Add(voiceover);
            Registered?.Invoke(voiceover);
        }

        public static void Unregister(Voiceover voiceover)
        {
            if (voiceover == null || !RegisteredVoices.Remove(voiceover))
            {
                return;
            }

            Unregistered?.Invoke(voiceover);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            RegisteredVoices.Clear();
            Registered = null;
            Unregistered = null;
        }
    }
}