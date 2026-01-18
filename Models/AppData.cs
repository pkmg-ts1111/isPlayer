using System.Collections.Generic;

namespace isPlayer.Models
{
    public class AppData
    {
        public string AppName { get; set; } = "isPlayer";
        public string AppVersion { get; set; } = "1.0.0";
        public List<PlaylistData> Playlists { get; set; } = new();
    }
}
