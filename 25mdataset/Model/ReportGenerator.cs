using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace MovieLensApp.Model
{
    public class ReportGenerator
    {
        private readonly MovieLensData _data;
        private readonly string _outputBase;
        private readonly string[] _genresToReport = new[] { "Action", "Drama", "Comedy", "Fantasy" };

        public ReportGenerator(MovieLensData data)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _outputBase = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Output");
            Directory.CreateDirectory(_outputBase);
        }

        public void GenerateAllReports(bool useMultithreading)
        {
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            string folderName = useMultithreading ? "WithMultithreading" : "WithoutMultithreading";
            string outFolder = Path.Combine(_outputBase, folderName);
            if (Directory.Exists(outFolder)) Directory.Delete(outFolder, true);
            Directory.CreateDirectory(outFolder);

            var aggregates = useMultithreading ? BuildAggregatesMultiThreaded() : BuildAggregatesSingleThreaded();
            var topGeneral = ComputeTop10FromAggregates(aggregates, null);
            SaveCsv(topGeneral, Path.Combine(outFolder, "Top10_General.csv"));
            foreach (var g in _genresToReport)
            {
                var topGenre = ComputeTop10FromAggregates(aggregates, movie => movie.Genres.Any(gg => string.Equals(gg, g, StringComparison.OrdinalIgnoreCase)));
                SaveCsv(topGenre, Path.Combine(outFolder, $"Top10_{g}.csv"));
            }

            stopwatch.Stop();
            Console.WriteLine($"Completed reports ({folderName}) in {stopwatch.Elapsed.TotalSeconds:F2} seconds");
        }

        private Dictionary<int, (double Sum, int Count)> BuildAggregatesSingleThreaded()
        {
            var dict = new Dictionary<int, (double Sum, int Count)>();
            foreach (var r in _data.Ratings)
            {
                if (!dict.TryGetValue(r.MovieId, out var v)) v = (0.0, 0);
                v.Sum += r.Score;
                v.Count += 1;
                dict[r.MovieId] = v;
            }
            return dict;
        }

        private Dictionary<int, (double Sum, int Count)> BuildAggregatesMultiThreaded()
        {
            int chunkSize = 10000;
            int total = _data.Ratings.Count;
            int chunks = (int)Math.Ceiling(total / (double)chunkSize);

            var partials = new ConcurrentBag<Dictionary<int, (double Sum, int Count)>>();
            var tasks = new List<Task>(chunks);

            for (int i = 0; i < chunks; i++)
            {
                int start = i * chunkSize;
                int end = Math.Min(start + chunkSize, total);

                tasks.Add(Task.Run(() =>
                {
                    var local = new Dictionary<int, (double Sum, int Count)>();
                    for (int idx = start; idx < end; idx++)
                    {
                        var r = _data.Ratings[idx];
                        if (!local.TryGetValue(r.MovieId, out var v)) v = (0.0, 0);
                        v.Sum += r.Score;
                        v.Count += 1;
                        local[r.MovieId] = v;
                    }
                    partials.Add(local);
                }));
            }

            Task.WaitAll(tasks.ToArray());

            var allIds = new HashSet<int>();
            foreach (var p in partials) foreach (var id in p.Keys) allIds.Add(id);
            var orderedIds = allIds.OrderBy(id => id);

            var merged = new Dictionary<int, (double Sum, int Count)>();
            foreach (var id in orderedIds)
            {
                double sum = 0.0;
                int count = 0;
                foreach (var p in partials)
                {
                    if (p.TryGetValue(id, out var v))
                    {
                        sum += v.Sum;
                        count += v.Count;
                    }
                }
                merged[id] = (sum, count);
            }

            return merged;
        }

        private List<(int MovieId, string Title, double Avg, int Count)> ComputeTop10FromAggregates(
            Dictionary<int, (double Sum, int Count)> aggregates,
            Func<Movie, bool> movieFilter)
        {
            var movieDict = _data.Movies;

            var list = new List<(int MovieId, double Avg, int Count)>();
            foreach (var kv in aggregates)
            {
                int movieId = kv.Key;
                var (sum, count) = kv.Value;
                if (count == 0) continue;
                if (!movieDict.TryGetValue(movieId, out var movie)) continue;
                if (movieFilter != null && !movieFilter(movie)) continue;

                double avg = sum / count;
                list.Add((movieId, avg, count));
            }

            var top = list
                .OrderByDescending(x => x.Avg)
                .ThenByDescending(x => x.Count)
                .ThenBy(x => x.MovieId)
                .Take(10)
                .Select(x => (MovieId: x.MovieId, Title: movieDict[x.MovieId].Title, Avg: Math.Round(x.Avg, 2), Count: x.Count))
                .ToList();

            return top;
        }

        private void SaveCsv(List<(int MovieId, string Title, double Avg, int Count)> data, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? Path.GetDirectoryName(Path.GetFullPath(path)));
            using var w = new StreamWriter(path);
            w.WriteLine("MovieId,Title,AverageRating,RatingCount");
            foreach (var r in data)
            {
                string title = r.Title.Replace("\"", "\"\"");
                if (title.Contains(',') || title.Contains('"')) title = $"\"{title}\"";
                w.WriteLine($"{r.MovieId},{title},{r.Avg:F2},{r.Count}");
            }
        }
    }
}
