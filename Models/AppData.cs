using System.Collections.Generic;
using isPlayer.Common;

namespace isPlayer.Models
{
    public class AppData
    {
        public string AppName { get; set; } = "isPlayer";
        public string AppVersion { get; set; } = "1.0.3";
        public int AppVolume { get; set; } = 50;
        public RepeatMode AppRepeat { get; set; } = RepeatMode.None;
        public List<PlaylistData> Playlists { get; set; } = new();
    }
}
