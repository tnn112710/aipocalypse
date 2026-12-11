using Ami.BroAudio;
using UnityEngine;

namespace MB13.Aipocalypse.Core.AudioSystem
{
    // Game code plays sounds through this, never BroAudio's static facade: sounds are BroAudio entities picked as SoundIDs
    // (libraries in Data/Audio), and BroAudio pools the players. Unset ids are silent.
    public sealed class AudioService
    {
        // 2D: the listener's own sounds (held weapon, footsteps, UI).
        public void Play(SoundID id, float volume = 1f)
        {
            if (!id.IsValid())
                return;
            IAudioPlayer player = BroAudio.Play(id);
            if (volume != 1f)
                player.SetVolume(volume);
        }

        // 2D sound kept by the caller (loops): fade its volume with SetVolume and end it with Stop. Null when unset.
        public IAudioPlayer Start(SoundID id, float volume = 1f, float fadeIn = 0f)
        {
            if (!id.IsValid())
                return null;
            IAudioPlayer player = fadeIn > 0f ? BroAudio.Play(id, fadeIn) : BroAudio.Play(id);
            if (volume != 1f)
                player.SetVolume(volume);
            return player;
        }

        public void SetVolume(IAudioPlayer player, float volume, float fadeTime = 0f)
        {
            if (player != null && player.IsActive)
                player.SetVolume(volume, fadeTime);
        }

        public void Pause(IAudioPlayer player)
        {
            if (player != null && player.IsActive)
                player.Pause();
        }

        public void UnPause(IAudioPlayer player)
        {
            if (player != null && player.IsActive)
                player.UnPause();
        }

        public void Stop(IAudioPlayer player, float fadeOut = 0f)
        {
            if (player != null && player.IsActive)
                player.Stop(fadeOut);
        }

        // 3D sound kept by the caller (a campfire's crackle loop) at a point in the world. Null when unset.
        public IAudioPlayer StartAt(SoundID id, Vector3 position, float volume = 1f)
        {
            if (!id.IsValid())
                return null;
            IAudioPlayer player = BroAudio.Play(id, position);
            if (volume != 1f)
                player.SetVolume(volume);
            return player;
        }

        // Every sound effect muffled through a low-pass at `frequency` Hz (badly hurt), or back to clear.
        public void MuffleEffects(float frequency, float fadeTime) => BroAudio.SetEffect(Effect.LowPass(frequency, fadeTime), BroAudioType.SFX);
        public void ClearEffects(float fadeTime) => BroAudio.SetEffect(Effect.ResetLowPass(fadeTime), BroAudioType.SFX);

        // 3D one-shot at a point in the world.
        public void PlayAt(SoundID id, Vector3 position, float volume = 1f)
        {
            if (!id.IsValid())
                return;
            IAudioPlayer player = BroAudio.Play(id, position);
            if (volume != 1f)
                player.SetVolume(volume);
        }
    }
}
