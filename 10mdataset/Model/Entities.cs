using System.Collections.Generic;

namespace MovieLensApp.Model
{
    public class Movie
    {
        public int MovieId { get; set; }
        public string Title { get; set; }
        public List<string> Genres { get; set; } = new();
    }

    public class Rating
    {
        public int UserId { get; set; }
        public int MovieId { get; set; }
        public int Score { get; set; }
        public long Timestamp { get; set; }
    }
}
