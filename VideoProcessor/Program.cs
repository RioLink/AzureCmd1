using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using AzureCmd1.Models;
using FFMpegCore;
using Microsoft.EntityFrameworkCore;
using Practicas_Azure.Data;
using System;
using System.Text.Json;

namespace VideoProcessor
{
    class Program
    {
        static string connectionString = "AZURE_STORAGE_CONNECTION";

        public static async Task Main(string[] args)
        {
            var options = new DbContextOptionsBuilder<AzureDbContext>().UseSqlServer("Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=AzureDb;Integrated Security=True;Connect Timeout=30;Encrypt=True;TrustServerCertificate=False;ApplicationIntent=ReadWrite;MultiSubnetFailover=False").Options;
            GlobalFFOptions.Configure(options => { options.BinaryFolder = Path.Combine(Directory.GetCurrentDirectory(), "ffmpeg"); });

            QueueClient taskQueue = new QueueClient(connectionString, "video-processing");
            await taskQueue.CreateIfNotExistsAsync();

            QueueClient errorQueue = new QueueClient(connectionString, "errors");
            await errorQueue.CreateIfNotExistsAsync();

            while (true)
            {
                var message = (await taskQueue.ReceiveMessageAsync()).Value;

                if (message != null && !string.IsNullOrWhiteSpace(message.Body.ToString()))
                {
                    try
                    {
                        await ProcessVideo(message, options);

                        Console.WriteLine("Video was processed.");

                        await taskQueue.DeleteMessageAsync(message.MessageId, message.PopReceipt);
                    }
                    catch (Exception ex)
                    {
                       string errorMessage = "Error: " + ex.Message;
                       Console.WriteLine(errorMessage);
                       await errorQueue.SendMessageAsync(errorMessage); 
                    }
                }

                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }

        public static async Task ProcessVideo(QueueMessage message, DbContextOptions<AzureDbContext> options)
        {
            using (AzureDbContext context = new AzureDbContext(options)) 
            {
                var tempFile = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".mp4");

                try
                {
                    VideoMessage videoMessage = JsonSerializer.Deserialize<VideoMessage>(message.Body)!;
                    var userId = videoMessage.UserId;
                    var videoUrl = videoMessage.VideoUrl;

                    using (var http = new HttpClient())
                    using (var stream = await http.GetStreamAsync(videoUrl))
                    using (var fileStream = File.Create(tempFile))
                    {
                        await stream.CopyToAsync(fileStream);
                    }

                    var videoInfo = await Task.Run(() => FFProbe.Analyse(tempFile));

                    Video newVideo = new Video()
                    {
                        Title = Path.GetFileNameWithoutExtension(videoUrl),
                        Size = new FileInfo(tempFile).Length,
                        Duration = videoInfo.Duration,
                        VideoUrl = videoUrl,
                        CoverUrl = await GenerateCover(tempFile),
                        UserId = userId
                    };

                    context.Videos.Add(newVideo);
                    await context.SaveChangesAsync();
                }
                finally
                {
                    if (File.Exists(tempFile)) File.Delete(tempFile);
                }
            }
        }

        public static async Task<string> GenerateCover(string videoPath)
        {
            BlobContainerClient container = new BlobContainerClient(connectionString, "covers");
            await container.CreateIfNotExistsAsync(publicAccessType: PublicAccessType.BlobContainer);

            var coverPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".jpg");

            try
            {
                await FFMpegArguments.FromFileInput(videoPath).OutputToFile(coverPath, overwrite: true, options => options.Seek(TimeSpan.FromSeconds(1)).WithFrameOutputCount(1)).ProcessAsynchronously();

                var fileName = Path.GetFileName(coverPath);
                BlobClient client = container.GetBlobClient(fileName);
                await client.UploadAsync(coverPath, overwrite: true);

                Console.WriteLine("Cover: " + client.Uri.ToString());

                return client.Uri.ToString();
            }
            finally
            {
                if (File.Exists(coverPath)) File.Delete(coverPath);
            }
        }
    }
}