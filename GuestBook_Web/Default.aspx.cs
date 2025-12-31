using GuestBook_Data;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Blob;
using Microsoft.WindowsAzure.Storage.Queue;
using System;
using System.Web.UI;

namespace GuestBook_Web
{
    public partial class Default : Page
    {
        private static CloudBlobContainer container;
        private static CloudQueue queue;
        private static bool initialized = false;
        private static object lockObj = new object();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                InitializeStorage();
                BindData();
            }
        }

        private void InitializeStorage()
        {
            if (initialized) return;

            lock (lockObj)
            {
                if (initialized) return;

                var storageAccount = CloudStorageAccount.Parse("UseDevelopmentStorage=true");

                // Blob container
                var blobClient = storageAccount.CreateCloudBlobClient();
                container = blobClient.GetContainerReference("guestbookpics");
                container.CreateIfNotExists();
                container.SetPermissions(new BlobContainerPermissions
                {
                    PublicAccess = BlobContainerPublicAccessType.Blob
                });

                // Queue
                var queueClient = storageAccount.CreateCloudQueueClient();
                queue = queueClient.GetQueueReference("guestthumbs");
                queue.CreateIfNotExists();

                initialized = true;
            }
        }

        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            if (fileUpload.HasFile)
            {
                InitializeStorage();

                // Upload image to blob
                string blobName = $"image_{Guid.NewGuid()}{System.IO.Path.GetExtension(fileUpload.FileName)}";
                CloudBlockBlob blob = container.GetBlockBlobReference(blobName);
                blob.Properties.ContentType = fileUpload.PostedFile.ContentType;
                blob.UploadFromStream(fileUpload.FileContent);

                // Create entry
                var entry = new GuestBookEntry
                {
                    GuestName = txtName.Text,
                    Message = txtMessage.Text,
                    PhotoUrl = blob.Uri.ToString(),
                    ThumbnailUrl = blob.Uri.ToString() // Initially same
                };

                // Save to table
                var context = new GuestBookDataContext();
                context.AddEntry(entry);

                // Queue message for worker role
                string message = $"{blob.Uri},{entry.PartitionKey},{entry.RowKey}";
                queue.AddMessage(new CloudQueueMessage(message));

                // Clear form
                txtName.Text = "";
                txtMessage.Text = "";

                BindData();
            }
        }

        private void BindData()
        {
            var context = new GuestBookDataContext();
            dataList.DataSource = context.GetEntries().ToList();
            dataList.DataBind();
        }
    }
}