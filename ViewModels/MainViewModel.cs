using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using isPlayer.Models;
using isPlayer.Services;
using isPlayer.Common;

namespace isPlayer.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly AudioService audioService;
        private readonly PlaylistService playlistService;
        private readonly MetadataService metadataService;
        private readonly DispatcherTimer timer;

        [ObservableProperty]
        private ObservableCollection<TabItemViewModel> playlists = new();

        [ObservableProperty]
        private TabItemViewModel? selectedPlaylist;

        [ObservableProperty]
        private int volume = 50;

        [ObservableProperty]
        private double progress = 0;

        [ObservableProperty]
        private double maxProgress = 100;

        [ObservableProperty]
        private string currentTime = "00:00";

        [ObservableProperty]
        private string totalTime = "00:00";

        [ObservableProperty]
        private string statusText = "Ready";

        [ObservableProperty]
        private bool isStopEnabled = false;

        // bug issue [2-1] vvv
        [ObservableProperty]
        private bool isPlayEnabled = true;

        [ObservableProperty]
        private bool isPauseEnabled = false;
        // bug issue [2-1] ^^^

        [ObservableProperty]
        private bool isPrevNextEnabled = false;

        [ObservableProperty]
        private string playPauseIcon = "▶";

        [ObservableProperty]
        private string repeatIcon = "➡️";

        [ObservableProperty]
        private bool stopAfterCurrent = false;

        private RepeatMode repeatMode = RepeatMode.None;
        private TrackItem? currentTrack;
        private bool isDraggingProgress = false;

        // shortcomings issue [3] vvv 
        [ObservableProperty]
        private string trackTitle = string.Empty;
        public event Action? RequestClose;

        // bug issue [2-2] vvv 
        private bool eventChecked = false;

	    // bug issue [1] vvv 
        private readonly IDialogService _dialogService;

        public MainViewModel(IDialogService dialogService)
        {
            _dialogService = dialogService;
	        // bug issue [1] ^^^
            audioService = new AudioService();
            playlistService = new PlaylistService();
            metadataService = new MetadataService();

            // bug issue [2-3]
            audioService.PlaybackStateChanged += AudioService_PlaybackStateChanged;

            timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            timer.Tick += Timer_Tick;

            LoadPlaylists();
        }

        private void LoadPlaylists()
        {
            var data = playlistService.LoadPlaylists();
            if (data != null && data.Playlists.Count > 0)
            {
		// shortcomings [2] vvv
                Volume = data.AppVolume;
                repeatMode = data.AppRepeat;
                RepeatIconUpdate();
		// shortcomings [2] ^^^
                foreach (var playlist in data.Playlists)
                {
                    var tabItem = new TabItemViewModel
                    {
                        Header = playlist.Header,
                        Tracks = new ObservableCollection<TrackItem>(playlist.Tracks)
                    };
                    Playlists.Add(tabItem);
                }
                SelectedPlaylist = Playlists[0];
		// shortcomings [2]
                if (SelectedPlaylist?.Tracks.Count > 0)
                    SelectedPlaylist.SelectedTrack = SelectedPlaylist.Tracks[0];
            }
            else
            {
                AddNewPlaylist();
            }
        }

        public void SavePlaylists()
        {
            var data = new AppData
            {
                AppName = "isPlayer",
		// shortcomings [2] vvv
                AppVolume = this.Volume,
                AppRepeat = this.repeatMode,
		// shortcomings [2] ^^^
                Playlists = Playlists.Select(p => new PlaylistData
                {
                    Header = p.Header,
                    Tracks = p.Tracks.ToList()
                }).ToList()
            };
            playlistService.SavePlaylists(data);
        }

        [RelayCommand]
        private void OpenFiles()
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Audio Files|*.mp3;*.wav;*.flac;*.m4a;*.aac;*.ogg;*.wma|All Files|*.*",
                Multiselect = true
            };

            if (dialog.ShowDialog() == true)
            {
                AddFiles(dialog.FileNames);
            }
        }

        [RelayCommand]
        private void OpenDirectory()
        {
            var dialog = new System.Windows.Forms.FolderBrowserDialog();
            if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                string[] extensions = { ".mp3", ".wav", ".flac", ".m4a", ".aac", ".ogg", ".wma" };
                var files = Directory.GetFiles(dialog.SelectedPath, "*.*", SearchOption.AllDirectories)
                    .Where(f => extensions.Contains(Path.GetExtension(f).ToLower()))
                    .ToArray();
                AddFiles(files);
            }
        }

	    // bug issue [1] vvv
        /*
        [RelayCommand]
        private void ShowAbout()
        {
            MessageBox.Show("isPlayer\nA simple audio player.\n\nDeveloped by OpenAI.", "About isPlayer", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        */

        [RelayCommand]
        private void ShowAbout()
        {
            _dialogService.ShowAbout();
        }
	    // bug issue [1] ^^^


        private void AddFiles(string[] filePaths)
        {
            if (SelectedPlaylist == null) return;

            foreach (var path in filePaths)
            {
                var track = metadataService.ReadMetadata(path);
                SelectedPlaylist.Tracks.Add(track);
            }
        }

        [RelayCommand]
        private void Stop()
        {
	        // bug issue [2-2] vvv 
            if (eventChecked == true)
            {
                audioService.PlaybackStopped -= AudioService_PlaybackStopped;
                eventChecked = false;
            }
            audioService.Stop();
            currentTrack = null;
            timer.Stop();
            Progress = 0;
            CurrentTime = "00:00";
            TotalTime = "00:00";
            StatusText = "Ready";

            // shortcomings issue [3] vvv
            TrackTitle = string.Empty;
            RequestClose?.Invoke();
            // shortcomings issue [3] ^^^
        }

        [RelayCommand]
        private void Play()
        {
	        // bug issue [2-1]
            if (audioService.CurrentState == Common.PlayState.Paused)
            {
                audioService.Resume();
                UpdateStatusForPlaying();
            }
            else
            {
                PlaySelectedTrack();
            }
        }

        [RelayCommand]
        private void Pause()
        {
	        // bug issue [2-1]
            if (audioService.CurrentState == Common.PlayState.Playing)
            {
                audioService.Pause();
                StatusText = "Pause...";
            }
	        // bug issue [2-1]
            else if (audioService.CurrentState == Common.PlayState.Paused)
            {
                audioService.Resume();
                UpdateStatusForPlaying();
            }
        }

        private void PlaySelectedTrack()
        {
            if (SelectedPlaylist?.SelectedTrack != null)
            {
                PlayTrack(SelectedPlaylist.SelectedTrack);
            }
        }

        private void PlayTrack(TrackItem track)
        {
            try
            {
                currentTrack = track;
	            // bug issue [2-2] vvv 
                if (eventChecked == false)
                {
                    audioService.PlaybackStopped += AudioService_PlaybackStopped;
                    eventChecked = true;
                }
                audioService.Play(track.FilePath, Volume / 100f);
                timer.Start();

                MaxProgress = audioService.TotalTime.TotalSeconds;
                UpdateStatusForPlaying();

                // shortcomings [3] vvv
                var fileInfo = new FileInfo(currentTrack.FilePath);
                TrackTitle = $"[{currentTrack.Artist}] {currentTrack.Title}";
                RequestClose?.Invoke();
                // shortcomings [3] ^^^

                // Update selection
                if (SelectedPlaylist != null)
                {
                    SelectedPlaylist.SelectedTrack = track;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error playing: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private void Previous()
        {
            if (SelectedPlaylist == null || currentTrack == null) return;

            int index = SelectedPlaylist.Tracks.IndexOf(currentTrack);
            if (index > 0)
            {
	            // bug issue [2-2] vvv 
                Stop();
                PlayTrack(SelectedPlaylist.Tracks[index - 1]);
            }
        }

        [RelayCommand]
        private void Next()
        {
            if (SelectedPlaylist == null || currentTrack == null) return;

            int index = SelectedPlaylist.Tracks.IndexOf(currentTrack);
            if (index >= 0 && index < SelectedPlaylist.Tracks.Count - 1)
            {
	            // bug issue [2-2] vvv 
                Stop();
                PlayTrack(SelectedPlaylist.Tracks[index + 1]);
            }
        }

	    // bug issue [2-1]
        private void RepeatIconUpdate()
        {
            RepeatIcon = repeatMode switch
            {
                RepeatMode.None => "➡️",
                RepeatMode.All => "🔁",
                RepeatMode.One => "🔂",
                _ => "➡️"
            };
        }
        [RelayCommand]
        private void ToggleRepeat()
        {
            repeatMode = repeatMode switch
            {
                RepeatMode.None => RepeatMode.All,
                RepeatMode.All => RepeatMode.One,
                RepeatMode.One => RepeatMode.None,
                _ => RepeatMode.None
            };

	        // bug issue [2-1]
            RepeatIconUpdate();
        }

        [RelayCommand]
        private void AddNewPlaylist()
        {
            int count = Playlists.Count + 1;
            var newPlaylist = new TabItemViewModel
            {
                Header = $"Playlist {count}",
                Tracks = new ObservableCollection<TrackItem>()
            };
            Playlists.Add(newPlaylist);
            SelectedPlaylist = newPlaylist;
        }

        public void DeletePlaylist(TabItemViewModel playlist)
        {
            if (Playlists.Count > 1)
            {
                Playlists.Remove(playlist);
            }
        }

        public void SavePlaylistToM3U8(TabItemViewModel playlist)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "M3U8 Playlist|*.m3u8",
                FileName = playlist.Header
            };

            if (dialog.ShowDialog() == true)
            {
                playlistService.SaveM3U8(dialog.FileName, playlist.Tracks.ToList());
            }
        }

        public void LoadPlaylistFromM3U8(TabItemViewModel playlist)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "M3U8 Playlist|*.m3u8"
            };

            if (dialog.ShowDialog() == true)
            {
                var tracks = playlistService.LoadM3U8(dialog.FileName, metadataService);
                playlist.Tracks.Clear();
                foreach (var track in tracks)
                {
                    playlist.Tracks.Add(track);
                }
            }
        }

        partial void OnVolumeChanged(int value)
        {
            audioService.SetVolume(value / 100f);
        }

        public void StartDraggingProgress()
        {
            isDraggingProgress = true;
        }

        public void StopDraggingProgress()
        {
            isDraggingProgress = false;
            audioService.SetPosition(TimeSpan.FromSeconds(Progress));
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            if (!isDraggingProgress && audioService.CurrentState == Common.PlayState.Playing)
            {
                Progress = audioService.CurrentTime.TotalSeconds;
                CurrentTime = audioService.CurrentTime.ToString(@"mm\:ss");
                TotalTime = audioService.TotalTime.ToString(@"mm\:ss");
            }
        }

        private void AudioService_PlaybackStopped(object? sender, NAudio.Wave.StoppedEventArgs e)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (stopAfterCurrent)
                {
                    Stop();
                    stopAfterCurrent = false;
                    return;
                }

                if (repeatMode == RepeatMode.One && currentTrack != null)
                {
                    PlayTrack(currentTrack);
                }
                else
                {
                    PlayNextInSequence();
                }
            });
        }

        private void PlayNextInSequence()
        {
            if (SelectedPlaylist == null || currentTrack == null) return;

            int index = SelectedPlaylist.Tracks.IndexOf(currentTrack);
            if (index >= 0 && index < SelectedPlaylist.Tracks.Count - 1)
            {
                PlayTrack(SelectedPlaylist.Tracks[index + 1]);
            }
            else if (repeatMode == RepeatMode.All && SelectedPlaylist.Tracks.Count > 0)
            {
	            // bug issue [2-2] vvv 
                if (eventChecked == true) {
                    audioService.PlaybackStopped -= AudioService_PlaybackStopped;
                    eventChecked = false;
                }
                PlayTrack(SelectedPlaylist.Tracks[0]);
            }
            else
            {
                Stop();
            }
        }

        private void AudioService_PlaybackStateChanged(object? sender, EventArgs e)
        {
            UpdateButtonStates();
        }

        private void UpdateButtonStates()
        {
            IsStopEnabled = audioService.CurrentState != Common.PlayState.Stopped;
            IsPlayEnabled = true;
            IsPauseEnabled = audioService.CurrentState != Common.PlayState.Stopped;
            IsPrevNextEnabled = audioService.CurrentState != Common.PlayState.Stopped;

            PlayPauseIcon = audioService.CurrentState == Common.PlayState.Playing ? "⏸" : "▶";
        }

        private void UpdateStatusForPlaying()
        {
            if (currentTrack != null)
            {
                var fileInfo = new FileInfo(currentTrack.FilePath);
                StatusText = $"Duration: {audioService.TotalTime:mm\\:ss} | " +
                           $"Sample Rate: {audioService.SampleRate} Hz | " +
                           $"Channels: {audioService.Channels} | " +
                           $"Bit Depth: {audioService.BitsPerSample} bit | " +
                           $"File Size: {fileInfo.Length / 1024.0 / 1024.0:F2} MB";
            }
        }
    }

    public partial class TabItemViewModel : ObservableObject
    {
        [ObservableProperty]
        private string header = "";

        [ObservableProperty]
        private ObservableCollection<TrackItem> tracks = new();

        [ObservableProperty]
        private TrackItem? selectedTrack;
    }
}
