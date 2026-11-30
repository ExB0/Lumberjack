namespace Audio
{
    internal sealed class ProximityVoice
    {
        private readonly Voiceover _voiceover;

        private bool _paused;

        public ProximityVoice(Voiceover voiceover)
        {
            _voiceover = voiceover;
        }

        public Voiceover Voiceover => 
            _voiceover;

        public bool Paused => 
            _paused;

        public void SetPaused(bool paused)
        {
            _paused = paused;
        }
    }
}