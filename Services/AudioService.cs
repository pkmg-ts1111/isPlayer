using System;
using NAudio.Wave;

namespace isPlayer.Services
{
    public enum PlayState
    {
        Stopped,
        Playing,
        Paused
    }

    public enum RepeatMode
    {
        None,
        All,
        One
    }

    public class AudioService : IDisposable
    {
        private IWavePlayer? wavePlayer;
        private AudioFileReader? audioFileReader;

        public PlayState CurrentState { get; private set; } = PlayState.Stopped;
        public event EventHandler<StoppedEventArgs>? PlaybackStopped;
        public event EventHandler? PlaybackStateChanged;

        public TimeSpan CurrentTime => audioFileReader?.CurrentTime ?? TimeSpan.Zero;
        public TimeSpan TotalTime => audioFileReader?.TotalTime ?? TimeSpan.Zero;
        public int SampleRate => audioFileReader?.WaveFormat.SampleRate ?? 0;
        public int Channels => audioFileReader?.WaveFormat.Channels ?? 0;
        public int BitsPerSample => audioFileReader?.WaveFormat.BitsPerSample ?? 0;

        public void Play(string filePath, float volume)
        {
            Stop();

            audioFileReader = new AudioFileReader(filePath);
            wavePlayer = new WaveOutEvent();
            wavePlayer.Init(audioFileReader);
            wavePlayer.Volume = volume;
            wavePlayer.PlaybackStopped += OnPlaybackStopped;
            wavePlayer.Play();

            CurrentState = PlayState.Playing;
            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Pause()
        {
            if (wavePlayer != null && CurrentState == PlayState.Playing)
            {
                wavePlayer.Pause();
                CurrentState = PlayState.Paused;
                PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public void Resume()
        {
            if (wavePlayer != null && CurrentState == PlayState.Paused)
            {
                wavePlayer.Play();
                CurrentState = PlayState.Playing;
                PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public void Stop()
        {
	    // bug issue [2-2] vvv 
            if (wavePlayer != null)
                wavePlayer.PlaybackStopped -= OnPlaybackStopped;
            wavePlayer?.Stop();
            wavePlayer?.Dispose();
            audioFileReader?.Dispose();
            wavePlayer = null;
            audioFileReader = null;

            CurrentState = PlayState.Stopped;
            PlaybackStateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void SetVolume(float volume)
        {
            if (wavePlayer != null)
            {
                wavePlayer.Volume = volume;
            }
        }

        public void SetPosition(TimeSpan position)
        {
            if (audioFileReader != null)
            {
                audioFileReader.CurrentTime = position;
            }
        }

        private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
        {
            CurrentState = PlayState.Stopped;
            PlaybackStopped?.Invoke(this, e);
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
