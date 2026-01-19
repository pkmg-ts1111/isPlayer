using isPlayer.Models;
using isPlayer.ViewModels;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace isPlayer.Views
{
    public partial class MainWindow : Window
    {
        private MainViewModel ViewModel => (MainViewModel)DataContext;
        private List<TrackItem> clipboard = new();

        public MainWindow()
        {
            InitializeComponent();
            // bug issue [1]
            //DataContext = new MainViewModel();
            // shortcomings [3] vvv
            var appData = new AppData();
            Title = $"{appData.AppName} v{appData.AppVersion}";
        }

        public void myOnClosing()
        {
            if (DataContext is MainViewModel vm)
            {
                vm.RequestClose += () => this.UpdateTitle();
            }
        }

        private string _appTitle;
        public string appTitle
        {
            get => _appTitle;
            set
            {
                var appData = new AppData();
                if (value != string.Empty)
                {
                    _appTitle = $"{value}";
                }
                else
                {
                    _appTitle = $"{appData.AppName} v{appData.AppVersion}";
                }
                Title = _appTitle;
            }
        }
        // shortcomings [3] ^^^

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            ViewModel.SavePlaylists();
        }

        private void ProgressSlider_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            ViewModel.StartDraggingProgress();
        }

        private void ProgressSlider_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            ViewModel.StopDraggingProgress();
        }

        private void ListView_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = DragDropEffects.Copy;
            }
        }

        private void ListView_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                string[] extensions = { ".mp3", ".wav", ".flac", ".m4a", ".aac", ".ogg", ".wma" };
                var audioFiles = files.Where(f => extensions.Contains(System.IO.Path.GetExtension(f).ToLower())).ToArray();

                if (audioFiles.Length > 0)
                {
                    // Use ViewModel's AddFiles through a helper
                    foreach (var file in audioFiles)
                    {
                        var track = new Services.MetadataService().ReadMetadata(file);
                        ViewModel.SelectedPlaylist?.Tracks.Add(track);
                    }
                }
            }
        }

        private void ListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is ListView listView && listView.SelectedItem is TrackItem)
            {
                ViewModel.PlayCommand.Execute(null);
                // shortcomings [3]
                appTitle = ViewModel.TrackTitle;
            }
        }

        private void TabControl_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            // Context menu will show automatically
        }

        private void MenuNewPlaylist_Click(object sender, RoutedEventArgs e)
        {
            ViewModel.AddNewPlaylistCommand.Execute(null);
        }

        private void MenuDeletePlaylist_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel.SelectedPlaylist != null)
            {
                var result = MessageBox.Show("Delete this playlist?", "Confirm",
                    MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    ViewModel.DeletePlaylist(ViewModel.SelectedPlaylist);
                }
            }
        }

        private void MenuRenamePlaylist_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel.SelectedPlaylist != null)
            {
                var dialog = new InputDialog("Rename Playlist", "Enter new name:",
                    ViewModel.SelectedPlaylist.Header);
                if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.ResponseText))
                {
                    ViewModel.SelectedPlaylist.Header = dialog.ResponseText;
                }
            }
        }

        private void MenuSavePlaylist_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel.SelectedPlaylist != null)
            {
                ViewModel.SavePlaylistToM3U8(ViewModel.SelectedPlaylist);
            }
        }

        private void MenuLoadPlaylist_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel.SelectedPlaylist != null)
            {
                ViewModel.LoadPlaylistFromM3U8(ViewModel.SelectedPlaylist);
            }
        }

        private void MenuCopy_Click(object sender, RoutedEventArgs e)
        {
            if (FindListView() is ListView listView && listView.SelectedItems.Count > 0)
            {
                clipboard = listView.SelectedItems.Cast<TrackItem>().ToList();
            }
        }

        private void MenuCut_Click(object sender, RoutedEventArgs e)
        {
            if (FindListView() is ListView listView && listView.SelectedItems.Count > 0)
            {
                clipboard = listView.SelectedItems.Cast<TrackItem>().ToList();
                MenuDelete_Click(sender, e);
            }
        }

        private void MenuDelete_Click(object sender, RoutedEventArgs e)
        {
            if (FindListView() is ListView listView && ViewModel.SelectedPlaylist != null)
            {
                var itemsToRemove = listView.SelectedItems.Cast<TrackItem>().ToList();
                foreach (var item in itemsToRemove)
                {
                    ViewModel.SelectedPlaylist.Tracks.Remove(item);
                }
            }
        }

        private void MenuPaste_Click(object sender, RoutedEventArgs e)
        {
            if (ViewModel.SelectedPlaylist != null && clipboard.Count > 0)
            {
                foreach (var item in clipboard)
                {
                    ViewModel.SelectedPlaylist.Tracks.Add(item);
                }
            }
        }

        // features [1] vvvvv
        private void MenuOpenFolder_Click(object sender, RoutedEventArgs e)
        {
            if (FindListView() is ListView listView)
            {
                if (listView.SelectedItem is TrackItem track)
                {
                    var filePath = track.FilePath;
                    if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                        return;
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = $"/select,\"{filePath}\"",
                        UseShellExecute = true
                    });
                }
            }
        }

        private ListView? FindListView()
        {
            return FindVisualChild<ListView>(this);
        }

        private static T? FindVisualChild<T>(DependencyObject obj) where T : DependencyObject
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(obj); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(obj, i);
                if (child is T t)
                    return t;
                var result = FindVisualChild<T>(child);
                if (result != null)
                    return result;
            }
            return null;
        }

        // shortcomings [3] vvv
        private void UpdateTitle()
        {
            appTitle = ViewModel.TrackTitle;
        }
    }

    // Simple Input Dialog
    public class InputDialog : Window
    {
        private TextBox txtInput;
        public string ResponseText => txtInput.Text;

        public InputDialog(string title, string prompt, string defaultValue = "")
        {
            Title = title;
            Width = 400;
            Height = 150;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;

            var grid = new Grid { Margin = new Thickness(15) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var lblPrompt = new TextBlock { Text = prompt, Margin = new Thickness(0, 0, 0, 10) };
            Grid.SetRow(lblPrompt, 0);

            txtInput = new TextBox { Height = 25, Margin = new Thickness(0, 0, 0, 15), Text = defaultValue };
            Grid.SetRow(txtInput, 1);

            var panel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var btnOK = new Button { Content = "OK", Width = 80, Height = 30, Margin = new Thickness(0, 0, 10, 0), IsDefault = true };
            btnOK.Click += (s, e) => { DialogResult = true; Close(); };
            var btnCancel = new Button { Content = "Cancel", Width = 80, Height = 30, IsCancel = true };
            btnCancel.Click += (s, e) => { DialogResult = false; Close(); };
            panel.Children.Add(btnOK);
            panel.Children.Add(btnCancel);
            Grid.SetRow(panel, 3);

            grid.Children.Add(lblPrompt);
            grid.Children.Add(txtInput);
            grid.Children.Add(panel);

            Content = grid;
            txtInput.SelectAll();
            txtInput.Focus();
        }
    }
}
