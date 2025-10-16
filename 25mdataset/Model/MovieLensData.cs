using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace MovieLensApp.Model
{
    public class MovieLensData
    {
        public Dictionary<int, Movie> Movies { get; private set; } = new Dictionary<int, Movie>();
        public List<Rating> Ratings { get; private set; } = new List<Rating>();

        private readonly string dataFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");

        public void LoadData()
        {
            LoadMovies();
            LoadLinks();
            LoadRatings();
        }

        private void LoadMovies()
        {
            string file = Path.Combine(dataFolder, "movies.csv");
            if (!File.Exists(file))
            {
                Console.WriteLine($"movies.csv not found at {file}");
                return;
            }

            int count = 0;
            foreach (var raw in File.ReadLines(file))
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;

                var parts = SplitCsvLine(raw);
                if (parts.Length < 3) continue;

                if (!int.TryParse(parts[0], out int movieId)) continue;
                string title = parts[1];

                var genres = parts[2]
                    .Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(g => g.Trim())
                    .Where(g => g.Length > 0)
                    .ToList();

                Movies[movieId] = new Movie
                {
                    MovieId = movieId,
                    Title = title,
                    Genres = genres
                };
                count++;
            }

            Console.WriteLine($"Loaded {count} movies.");
        }


        private void LoadLinks()
        {
            string file = Path.Combine(dataFolder, "links.csv");
            if (!File.Exists(file))
            {
                Console.WriteLine("links.csv not found — skipping link import.");
                return;
            }

            int updated = 0;
            foreach (var raw in File.ReadLines(file))
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var parts = raw.Split(',');
                if (parts.Length < 3) continue;
                if (!int.TryParse(parts[0], out int movieId)) continue;
                if (!Movies.TryGetValue(movieId, out var movie)) continue;

                if (int.TryParse(parts[1], out int imdb)) movie.ImdbId = imdb;
                if (int.TryParse(parts[2], out int tmdb)) movie.TmdbId = tmdb;
                updated++;
            }

            Console.WriteLine($"Linked IMDb/TMDB for {updated} movies (if links.csv present).");
        }

        private void LoadRatings()
        {
            string file = Path.Combine(dataFolder, "ratings.csv");
            if (!File.Exists(file))
            {
                Console.WriteLine($"ratings.csv not found at {file}");
                return;
            }

            int count = 0;
            int skipped = 0;
            var lines = File.ReadLines(file);
            var enumerator = lines.GetEnumerator();
            bool first = true;
            while (enumerator.MoveNext())
            {
                var raw = enumerator.Current;
                if (string.IsNullOrWhiteSpace(raw)) continue;
                if (first)
                {
                    if (raw.StartsWith("userId", StringComparison.OrdinalIgnoreCase) ||
                        raw.StartsWith("userId,", StringComparison.OrdinalIgnoreCase))
                    {
                        first = false;
                        continue;
                    }
                    first = false;
                }

                var parts = raw.Split(',');
                if (parts.Length < 4)
                {
                    skipped++;
                    continue;
                }
                if (!int.TryParse(parts[0].Trim(), out int userId) ||
                    !int.TryParse(parts[1].Trim(), out int movieId) ||
                    !double.TryParse(parts[2].Trim(), out double score))
                {
                    skipped++;
                    continue;
                }

                long timestamp = 0;
                long.TryParse(parts[3].Trim(), out timestamp);

                Ratings.Add(new Rating
                {
                    UserId = userId,
                    MovieId = movieId,
                    Score = score,
                    Timestamp = timestamp
                });

                count++;
                if ((count % 500000) == 0)
                {
                    Console.WriteLine($"Loaded {count} ratings...");
                }
            }

            Console.WriteLine($"Loaded Ratings: {count}. Skipped lines: {skipped}.");
        }

        private static string[] SplitCsvLine(string line)
        {
            if (string.IsNullOrEmpty(line)) return Array.Empty<string>();
            var fields = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        sb.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == ',' && !inQuotes)
                {
                    fields.Add(sb.ToString());
                    sb.Clear();
                }
                else
                {
                    sb.Append(c);
                }
            }
            fields.Add(sb.ToString());
            return fields.ToArray();
        }
    }
}
