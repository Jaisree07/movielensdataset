using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MovieLensApp.Model
{
    public class MovieLensData
    {
        public Dictionary<int, Movie> Movies { get; private set; } = new();
        public List<Rating> Ratings { get; private set; } = new();

        private readonly string dataFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");

        public void LoadData()
        {
            LoadMovies();
            LoadRatings();
        }

        private void LoadMovies()
        {
            string file = Path.Combine(dataFolder, "movies.dat");
            foreach (var line in File.ReadLines(file))
            {
                var parts = line.Split(new string[] { "::" }, StringSplitOptions.None);
                if (parts.Length < 3) continue;

                int movieId = int.Parse(parts[0]);
                var genres = parts[2].Split('|').ToList();

                Movies[movieId] = new Movie
                {
                    MovieId = movieId,
                    Title = parts[1],
                    Genres = genres
                };
            }
        }

        private void LoadRatings()
        {
            string file = Path.Combine(dataFolder, "ratings.dat");
            if (!File.Exists(file))
            {
                Console.WriteLine("Error: ratings.dat not found in Data folder!");
                return;
            }

            int skipped = 0;

            foreach (var line in File.ReadLines(file))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                var parts = line.Split(new string[] { "::" }, StringSplitOptions.None);
                if (parts.Length < 4)
                {
                    skipped++;
                    continue;
                }

                if (!int.TryParse(parts[0].Trim(), out int userId) ||
                    !int.TryParse(parts[1].Trim(), out int movieId) ||
                    !int.TryParse(parts[2].Trim(), out int score) ||
                    !long.TryParse(parts[3].Trim(), out long timestamp))
                {
                    skipped++;
                    continue;
                }

                Ratings.Add(new Rating
                {
                    UserId = userId,
                    MovieId = movieId,
                    Score = score,
                    Timestamp = timestamp
                });
            }

            Console.WriteLine($"Loaded {Ratings.Count} ratings. Skipped {skipped} invalid lines.");
        }

    }
}
