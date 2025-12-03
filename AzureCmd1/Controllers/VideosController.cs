using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using AzureCmd1.Models;
using AzureCmd1.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Practicas_Azure.Data;
using System;
using System.IO;
using System.Security.Claims;
using System.Text.Json;

namespace AzureCmd1.Controllers
{
    [Authorize]
    public class VideosController : Controller
    {
        private readonly string connectionString = "AZURE_STORAGE_CONNECTION"; 
        private readonly AzureDbContext _context;
        private readonly UserManager<User> _userManager;

        public VideosController(AzureDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> GetVideos() 
        {
            var videosFromDb = await _context.Videos.ToListAsync();
            var videos = new List<VideoViewModel>();

            foreach (var video in videosFromDb)
            {
                var author = (await _userManager.FindByIdAsync(video.UserId))!.UserName;

                videos.Add(new VideoViewModel
                {
                    Id = video.Id,
                    Title = video.Title,
                    Author = author!,
                    Duration = $"{(int)video.Duration.TotalHours:D2}:{video.Duration.Minutes:D2}:{video.Duration.Seconds:D2}",
                    VideoUrl = video.VideoUrl,
                    CoverUrl = video.CoverUrl
                });
            }

            return Json(videos);
        }

        public IActionResult Create() 
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(IFormFile video)
        {
            if(video == null) 
            {
                ModelState.AddModelError("video", "Video should be added."); 
                return View();
            }
            
            if (Path.GetExtension(video.FileName.ToString()) != ".mp4") 
            {
                ModelState.AddModelError("video", "The file must be in mp4 format.");
                return View(video);
            }
            
            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            BlobContainerClient container = new BlobContainerClient(connectionString, "videos");
            await container.CreateIfNotExistsAsync(publicAccessType: PublicAccessType.BlobContainer);

            var headers = new BlobHttpHeaders { ContentType = "video/mp4" };

            BlobClient blobClient = container.GetBlobClient(video.FileName);
            using (var stream = video.OpenReadStream()) await blobClient.UploadAsync(stream, overwrite: true);

            QueueClient queueClient = new QueueClient(connectionString, "video-processing");
            await queueClient.CreateIfNotExistsAsync();

            var videoMessage = new VideoMessage { UserId = userId, VideoUrl = blobClient.Uri.ToString() };
            await queueClient.SendMessageAsync(JsonSerializer.Serialize(videoMessage));

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Watch(int id) 
        {
            var video = await _context.Videos.FindAsync(id);

            if (video == null) return NotFound();
            var videoUrl = video.VideoUrl;

            ViewData["VideoUrl"] = videoUrl;

            return View();
        }

        public IActionResult Dashboard() 
        {
            return View();
        }

        public async Task<IActionResult> GetStats() 
        {
            QueueClient videoProcessingQueue = new QueueClient(connectionString, "video-processing");
            await videoProcessingQueue.CreateIfNotExistsAsync();
            QueueProperties videoProcessingProperties = await videoProcessingQueue.GetPropertiesAsync();

            QueueClient errorsQueue = new QueueClient(connectionString, "errors");
            await errorsQueue.CreateIfNotExistsAsync();
            QueueProperties errorsQueueProperties = await errorsQueue.GetPropertiesAsync();

            DashboardViewModel stats = new DashboardViewModel
            {
                VideoCount = await _context.Videos.CountAsync(),
                ProcessedVideoCount = videoProcessingProperties.ApproximateMessagesCount,
                ErrorCount = errorsQueueProperties.ApproximateMessagesCount,
                UserCount = await _context.Users.CountAsync()
            };

            return Json(stats);
        }
    }
}
