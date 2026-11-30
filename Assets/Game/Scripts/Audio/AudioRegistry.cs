using System;
using System.Collections.Generic;
using UnityEngine;

namespace Audio
{
    public static class AudioRegistry
    {
        private static readonly List<Voiceover> s_all = new List<Voiceover>();

        public static event Action<Voiceover> Registered;
        public static event Action<Voiceover> Unregistered;

        public static IReadOnlyList<Voiceover> All => s_all;

        public static void Register(Voiceover voiceover)
        {
            if (voiceover == null || s_all.Contains(voiceover))
            {
                return;
            }

            s_all.Add(voiceover);
            Registered?.Invoke(voiceover);
        }

        public static void Unregister(Voiceover voiceover)
        {
            if (voiceover == null || !s_all.Remove(voiceover))
            {
                return;
            }

            Unregistered?.Invoke(voiceover);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_all.Clear();
            Registered = null;
            Unregistered = null;
        }
    }
}