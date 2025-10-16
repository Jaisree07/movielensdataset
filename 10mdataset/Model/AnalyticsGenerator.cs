using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace MovieLensApp.Model
{
    public class AnalyticsGenerator
    {
        private readonly MovieLensData _data;
        private readonly string _outputPath;

        public AnalyticsGenerator(MovieLensData data)
        {
            _data = data;
            _outputPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Output");
            if (!Directory.Exists(_outputPath))
                Directory.CreateDirectory(_outputPath);
        }

        public void GenerateReports(bool useThreads)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();

            string folderName = useThreads ? "WithMultithreading" : "WithoutMultithreading";
            string folder = Path.Combine(_outputPath, folderName);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);

            List<Rating> ratings;
            if (useThreads)
                ratings = LoadRatingsWithThreads();
            else
                ratings = _data.Ratings;

            SaveCsv(Top10Movies(ratings), Path.Combine(folder, "Top10_General.csv"));
            SaveCsv(Top10MoviesByGenre(ratings, "Action"), Path.Combine(folder, "Top10_Action.csv"));
            SaveCsv(Top10MoviesByGenre(ratings, "Drama"), Path.Combine(folder, "Top10_Drama.csv"));
            SaveCsv(Top10MoviesByGenre(ratings, "Comedy"), Path.Combine(folder, "Top10_Comedy.csv"));
            SaveCsv(Top10MoviesByGenre(ratings, "Fantasy"), Path.Combine(folder, "Top10_Fantasy.csv"));

            watch.Stop();
            Console.WriteLine($"Execution Time: {watch.Elapsed.TotalSeconds:F2} seconds");
        }

        private List<Rating> LoadRatingsWithThreads()
        {
            int chunkSize = 10000;
            int total = _data.Ratings.Count;
            int threadCount = (int)Math.Ceiling((double)total / chunkSize);
            var partialRatings = new ConcurrentBag<List<Rating>>();
            var tasks = new List<Task>();

            for (int t = 0; t < threadCount; t++)
            {
                int start = t * chunkSize;
                int end = Math.Min(start + chunkSize, total);

                tasks.Add(Task.Run(() =>
                {
                    var chunk = _data.Ratings.GetRange(start, end - start);
                    partialRatings.Add(chunk);
                }));
            }

            Task.WaitAll(tasks.ToArray());
            return partialRatings.SelectMany(c => c).ToList();
        }

        private List<(string Title, double Avg)> Top10Movies(List<Rating> ratings)
        {
            return ratings
                .GroupBy(r => r.MovieId)
                .Select(g => new { MovieId = g.Key, Avg = g.Average(r => r.Score), Count = g.Count() })
                .OrderByDescending(x => x.Avg)
                .ThenByDescending(x => x.Count)
                .ThenBy(x => x.MovieId)
                .Take(10)
                .Select(x => (Title: _data.Movies[x.MovieId].Title, Avg: x.Avg))
                .ToList();
        }

        private List<(string Title, double Avg)> Top10MoviesByGenre(List<Rating> ratings, string genre)
        {
            var movieIds = _data.Movies.Values
                .Where(m => m.Genres.Contains(genre))
                .Select(m => m.MovieId)
                .ToHashSet();

            return ratings
                .Where(r => movieIds.Contains(r.MovieId))
                .GroupBy(r => r.MovieId)
                .Select(g => new { MovieId = g.Key, Avg = g.Average(r => r.Score), Count = g.Count() })
                .OrderByDescending(x => x.Avg)
                .ThenByDescending(x => x.Count)
                .ThenBy(x => x.MovieId)
                .Take(10)
                .Select(x => (Title: _data.Movies[x.MovieId].Title, Avg: x.Avg))
                .ToList();
        }

        private void SaveCsv(List<(string Title, double Avg)> data, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var writer = new StreamWriter(path);
            writer.WriteLine("Title,AverageRating");
            foreach (var d in data)
                writer.WriteLine($"{d.Title},{d.Avg:F2}");
        }
    }
}
