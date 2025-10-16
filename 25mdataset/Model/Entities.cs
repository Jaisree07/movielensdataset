using System.Collections.Generic;

namespace MovieLensApp.Model
{
    public class Movie
    {
        public int MovieId { get; set; }
        public string Title { get; set; } = string.Empty;
        public List<string> Genres { get; set; } = new();
        public int? ImdbId { get; set; }
        public int? TmdbId { get; set; }
    }

    public class Rating
    {
        public int UserId { get; set; }
        public int MovieId { get; set; }
        public double Score { get; set; }
        public long Timestamp { get; set; }
    }
}
