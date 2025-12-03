namespace AzureCmd1.ViewModels
{
    public class VideoViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!;
        public string Author { get; set; } = null!;
        public string Duration { get; set; } = null!;
        public string VideoUrl { get; set; } = null!;
        public string CoverUrl { get; set; } = null!;
    }
}
