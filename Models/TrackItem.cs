using CommunityToolkit.Mvvm.ComponentModel;

namespace isPlayer.Models
{
    public partial class TrackItem : ObservableObject
    {
        [ObservableProperty]
        private string date = "";

        [ObservableProperty]
        private string artist = "";

        [ObservableProperty]
        private string album = "";

        [ObservableProperty]
        private string trackNumber = "";

        [ObservableProperty]
        private string title = "";

        [ObservableProperty]
        private string filePath = "";

        public string ArtistAlbum => $"{Artist} / {Album}";
    }
}