using System.Collections.Generic;

namespace isPlayer.Models
{
    public class PlaylistData
    {
        public string Header { get; set; } = "";
        public List<TrackItem> Tracks { get; set; } = new();
    }
}