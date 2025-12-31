using GuestBook_Data;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Blob;
using Microsoft.WindowsAzure.Storage.Queue;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;

namespace GuestBook_WorkerRole
{
    public class WorkerRole : Microsoft.WindowsAzure.ServiceRuntime.RoleEntryPoint
    {
        private CloudQueue queue;
        private CloudBlobContainer container;
        private volatile bool shouldStop = false;

        public override bool OnStart()
        {
            // Increase connection limit
            System.Net.ServicePointManager.DefaultConnectionLimit = 12;

            // Initialize storage
            var storageAccount = CloudStorageAccount.Parse("UseDevelopmentStorage=true");

            var blobClient = storageAccount.CreateCloudBlobClient();
            container = blobClient.GetContainerReference("guestbookpics");
            container.CreateIfNotExists();

            var queueClient = storageAccount.CreateCloudQueueClient();
            queue = queueClient.GetQueueReference("guestthumbs");
            queue.CreateIfNotExists();

            return base.OnStart();
        }

        public override void Run()
        {
            Trace.TraceInformation("Worker role started");

            while (!shouldStop)
            {
                try
                {
                    // Get message from queue
                    var message = queue.GetMessage();

                    if (message != null)
                    {
                        ProcessMessage(message.AsString);
                        queue.DeleteMessage(message);
                    }
                    else
                    {
                        Thread.Sleep(1000); // Wait if no messages
                    }
                }
                catch (Exception ex)
                {
                    Trace.TraceError($"Error processing message: {ex.Message}");
                    Thread.Sleep(5000);
                }
            }
        }

        private void ProcessMessage(string message)
        {
            var parts = message.Split(',');
            if (parts.Length != 3) return;

            string imageUrl = parts[0];
            string partitionKey = parts[1];
            string rowKey = parts[2];

            Trace.TraceInformation($"Processing image: {imageUrl}");

            // Download original image
            Uri blobUri = new Uri(imageUrl);
            string blobName = blobUri.Segments[blobUri.Segments.Length - 1];

            CloudBlockBlob inputBlob = container.GetBlockBlobReference(blobName);

            // Create thumbnail blob name
            string thumbName = $"thumb_{blobName}";
            CloudBlockBlob outputBlob = container.GetBlockBlobReference(thumbName);

            // Process image
            using (MemoryStream inputStream = new MemoryStream())
            using (MemoryStream outputStream = new MemoryStream())
            {
                inputBlob.DownloadToStream(inputStream);
                inputStream.Position = 0;

                CreateThumbnail(inputStream, outputStream, 128, 128);
                outputStream.Position = 0;

                outputBlob.Properties.ContentType = "image/jpeg";
                outputBlob.UploadFromStream(outputStream);
            }

            // Update table with thumbnail URL
            var context = new GuestBookDataContext();
            context.UpdateThumbnail(partitionKey, rowKey, outputBlob.Uri.ToString());

            Trace.TraceInformation($"Created thumbnail: {outputBlob.Uri}");
        }

        private void CreateThumbnail(Stream input, Stream output, int maxWidth, int maxHeight)
        {
            using (Bitmap original = new Bitmap(input))
            {
                int newWidth, newHeight;

                if (original.Width > original.Height)
                {
                    newWidth = maxWidth;
                    newHeight = (int)(original.Height * ((float)maxWidth / original.Width));
                }
                else
                {
                    newHeight = maxHeight;
                    newWidth = (int)(original.Width * ((float)maxHeight / original.Height));
                }

                using (Bitmap thumbnail = new Bitmap(newWidth, newHeight))
                using (Graphics graphics = Graphics.FromImage(thumbnail))
                {
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

                    graphics.DrawImage(original, 0, 0, newWidth, newHeight);
                    thumbnail.Save(output, ImageFormat.Jpeg);
                }
            }
        }

        public override void OnStop()
        {
            shouldStop = true;
            base.OnStop();
        }
    }
}