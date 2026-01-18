using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Collections.Generic;
using isPlayer.Models;

namespace isPlayer.Services
{
    public class PlaylistService
    {
        private const string DATA_FILE = "playlists.json";

        public AppData? LoadPlaylists()
        {
            try
            {
                if (File.Exists(DATA_FILE))
                {
                    string json = File.ReadAllText(DATA_FILE);
                    var data = JsonSerializer.Deserialize<AppData>(json);
                    if (data?.AppName == "isPlayer")
                    {
                        return data;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading playlists: {ex.Message}");
            }
            return null;
        }

        public void SavePlaylists(AppData data)
        {
            try
            {
                string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(DATA_FILE, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving playlists: {ex.Message}");
            }
        }

        public void SaveM3U8(string filePath, List<TrackItem> tracks)
        {
            using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
            {
                writer.WriteLine("#EXTM3U");
                foreach (var track in tracks)
                {
                    writer.WriteLine($"#EXTINF:-1,{track.Artist} - {track.Title}");
                    writer.WriteLine(track.FilePath);
                }
            }
        }

        public List<TrackItem> LoadM3U8(string filePath, MetadataService metadataService)
        {
            var tracks = new List<TrackItem>();
            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("#EXTINF"))
                {
                    if (i + 1 < lines.Length && !lines[i + 1].StartsWith("#"))
                    {
                        string audioPath = lines[i + 1];
                        if (File.Exists(audioPath))
                        {
                            tracks.Add(metadataService.ReadMetadata(audioPath));
                        }
                        i++;
                    }
                }
            }

            return tracks;
        }
    }
}