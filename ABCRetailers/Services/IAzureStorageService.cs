using Microsoft.AspNetCore.Http;
using Azure.Data.Tables;

namespace ABCRetailers.Services
{
    public interface IAzureStorageService
    {
        
        Task<List<T>> GetAllEntitiesAsync<T>() where T : class, ITableEntity, new();
        Task<T?> GetEntityAsync<T>(string partitionKey, string rowKey) where T : class, ITableEntity, new();
        Task<T> AddEntityAsync<T>(T entity) where T : class, ITableEntity;
        Task<T> UpdateEntityAsync<T>(T entity) where T : class, ITableEntity;
        Task DeleteEntityAsync<T>(string partitionKey, string rowKey) where T : class, ITableEntity, new();

       
        Task<string> UploadImageAsync(IFormFile file, string containerName);
        Task<string> UploadFileAsync(IFormFile file, string containerName);
        Task DeleteBlobAsync(string blobName, string containerName);

        
        Task SendMessageAsync(string queueName, string message);
        Task<string?> ReceiveMessageAsync(string queueName);

        
        Task SendStockUpdateAsync(string message);
        Task<string?> ReceiveStockUpdateAsync();
        Task<List<string>> PeekStockUpdatesAsync(int maxMessages = 10);

        
        Task<string> UploadToFileShareAsync(IFormFile file, string shareName, string directoryName = "");
        Task<byte[]> DownloadFromFileShareAsync(string shareName, string fileName, string directoryName = "");
        Task<List<string>> ListFilesAsync(string shareName, string directoryName = "");
    }
}