using System;
using System.IO;
using isPlayer.Models;

namespace isPlayer.Services
{
    public class MetadataService
    {
        public TrackItem ReadMetadata(string filePath)
        {
            var track = new TrackItem { FilePath = filePath };

            try
            {
                using (var tagFile = TagLib.File.Create(filePath))
                {
                    track.Title = string.IsNullOrEmpty(tagFile.Tag.Title)
                        ? Path.GetFileNameWithoutExtension(filePath)
                        : tagFile.Tag.Title;
                    track.Artist = string.IsNullOrEmpty(tagFile.Tag.FirstPerformer)
                        ? "Unknown"
                        : tagFile.Tag.FirstPerformer;
                    track.Album = string.IsNullOrEmpty(tagFile.Tag.Album)
                        ? "Unknown"
                        : tagFile.Tag.Album;
                    track.TrackNumber = tagFile.Tag.Track > 0
                        ? tagFile.Tag.Track.ToString()
                        : "";
                    track.Date = tagFile.Tag.Year > 0
                        ? tagFile.Tag.Year.ToString()
                        : "";
                }
            }
            catch
            {
                track.Title = Path.GetFileNameWithoutExtension(filePath);
                track.Artist = "Unknown";
                track.Album = "Unknown";
            }

            return track;
        }
    }
}