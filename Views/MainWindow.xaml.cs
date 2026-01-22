using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using isPlayer.Models;
using isPlayer.ViewModels;
using isPlayer.Helper;

namespace isPlayer.Views
{
    public partial class MainWindow : Window
    {
        private MainViewModel ViewModel => (MainViewModel)DataContext;
        private List<TrackItem> clipboard = new();

        // features [2] vvv
        private Point _dragStartPoint;
        private ListViewItem _draggedItem;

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
                _appTitle = (value == string.Empty) ? $"{appData.AppName} v{appData.AppVersion}" : $"{value}";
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

        private void ListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is ListView listView && listView.SelectedItem is TrackItem)
            {
                ViewModel.PlayCommand.Execute(null);
                // shortcomings [3]
                appTitle = ViewModel.TrackTitle;
            }
        }


        private void ListView_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = DragDropEffects.Copy;
            }
        }

        // features [2] vvv ----------------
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
            else if (e.Data.GetDataPresent(typeof(List<TrackItem>)))
            {
                var listView = (ListView)sender;
                var draggedItems = (List<TrackItem>)e.Data.GetData(typeof(List<TrackItem>));
                var collection = ViewModel.SelectedPlaylist?.Tracks;

                if (draggedItems == null || collection == null || draggedItems.Count == 0)
                    return;

                var targetContainer = GetNearestContainer(listView, e.OriginalSource as DependencyObject);
                var targetItem = targetContainer != null
                    ? listView.ItemContainerGenerator.ItemFromContainer(targetContainer) as TrackItem
                    : null;

                int insertIndex = targetItem != null
                    ? collection.IndexOf(targetItem)
                    : collection.Count;

                // 先依原本 index 排序
                var ordered = draggedItems
                    .Select(item => new { Item = item, Index = collection.IndexOf(item) })
                    .OrderBy(x => x.Index)
                    .ToList();

                // 從後往前移除，避免 index 亂掉
                for (int i = ordered.Count - 1; i >= 0; i--)
                {
                    collection.Remove(ordered[i].Item);
                }
                if (insertIndex > collection.Count) insertIndex = collection.Count;

                // 維持原本相對順序 insert
                foreach (var entry in ordered)
                {
                    collection.Insert(insertIndex++, entry.Item);
                }

            }
        }

        private void ListView_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _dragStartPoint = e.GetPosition(null);
        }

        private static T FindAncestor<T>(DependencyObject current) where T : DependencyObject
        {
            while (current != null)
            {
                if (current is T target)
                    return target;

                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }

        private void ListView_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed)
                return;

            Point currentPos = e.GetPosition(null);

            if (Math.Abs(currentPos.X - _dragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance &&
                Math.Abs(currentPos.Y - _dragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
                return;

            var listView = (ListView)sender;

            // 從 Item 開始拖
            var item = FindAncestor<ListViewItem>((DependencyObject)e.OriginalSource);
            if (item == null)
                return;

            var selectedItems = listView.SelectedItems.Cast<TrackItem>().ToList();
            if (selectedItems.Count == 0)
                return;

            DragDrop.DoDragDrop(
                listView,
                new DataObject(typeof(List<TrackItem>), selectedItems),
                DragDropEffects.Move
            );
        }

        private static ListViewItem GetNearestContainer(ListView listView, DependencyObject source)
        {
            var item = VisualUpwardSearch<ListViewItem>(source);
            return item;
        }

        private static T VisualUpwardSearch<T>(DependencyObject source) where T : DependencyObject
        {
            while (source != null && source is not T)
            {
                source = VisualTreeHelper.GetParent(source);
            }
            return source as T;
        }
        // features [2] ^^^ ----------------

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
            var listView = ContextMenuHelper.GetPlacement<ListView>(sender);
            if (listView?.SelectedItems.Count > 0)
            {
                clipboard = listView.SelectedItems.Cast<TrackItem>().ToList();
            }
            /* keep origin code for reference
            if (FindListView() is ListView listView && listView.SelectedItems.Count > 0)
            {
                clipboard = listView.SelectedItems.Cast<TrackItem>().ToList();
            }
            */
        }
        /* keep origin code for reference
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
        */

        private void MenuCut_Click(object sender, RoutedEventArgs e)
        {
            var listView = ContextMenuHelper.GetPlacement<ListView>(sender);
            if (listView?.SelectedItems.Count > 0)
            {
                clipboard = listView.SelectedItems.Cast<TrackItem>().ToList();
                MenuDelete_Click(sender, e);
            }
        }

        private void MenuDelete_Click(object sender, RoutedEventArgs e)
        {
            
            if (ViewModel.SelectedPlaylist != null)
            {
                var listView = ContextMenuHelper.GetPlacement<ListView>(sender);
                if (listView is null) return;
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
            if ( ContextMenuHelper.GetPlacement<ListView>(sender)?.SelectedItem is TrackItem track )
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
