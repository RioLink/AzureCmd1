using System.ComponentModel.DataAnnotations.Schema;

namespace AzureCmd1.Models
{
    public class Video
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!;
        public long Size { get; set; }
        public TimeSpan Duration { get; set; }
        public string VideoUrl { get; set; } = null!;
        public string CoverUrl { get; set; } = null!;

        [ForeignKey("User")]
        public string UserId { get; set; } = null!;
        public User? User { get; set; } 
    }
}
