// GuestBookDataContext.cs
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Table;
using System.Linq;

namespace GuestBook_Data
{
    public class GuestBookDataContext
    {
        private CloudTable table;

        public GuestBookDataContext()
        {
            var storageAccount = CloudStorageAccount.Parse("UseDevelopmentStorage=true");
            var tableClient = storageAccount.CreateCloudTableClient();
            table = tableClient.GetTableReference("GuestBookEntry");
            table.CreateIfNotExists();
        }

        public IQueryable<GuestBookEntry> GetEntries()
        {
            return table.CreateQuery<GuestBookEntry>().AsQueryable();
        }

        public void AddEntry(GuestBookEntry entry)
        {
            TableOperation insert = TableOperation.Insert(entry);
            table.Execute(insert);
        }

        public void UpdateThumbnail(string partitionKey, string rowKey, string thumbnailUrl)
        {
            TableOperation retrieve = TableOperation.Retrieve<GuestBookEntry>(partitionKey, rowKey);
            TableResult result = table.Execute(retrieve);

            if (result.Result != null)
            {
                GuestBookEntry entry = (GuestBookEntry)result.Result;
                entry.ThumbnailUrl = thumbnailUrl;

                TableOperation update = TableOperation.Replace(entry);
                table.Execute(update);
            }
        }
    }
}