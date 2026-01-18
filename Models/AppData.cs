using System.Collections.Generic;

namespace isPlayer.Models
{
    public class AppData
    {
        public string AppName { get; set; } = "isPlayer";
        public List<PlaylistData> Playlists { get; set; } = new();
    }
}