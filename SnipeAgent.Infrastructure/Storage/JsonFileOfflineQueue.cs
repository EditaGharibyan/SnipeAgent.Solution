using Microsoft.Extensions.Logging;
using SnipeAgent.Domain.Interfaces;
using SnipeAgent.Domain.Models;
using System.Text.Json;

namespace SnipeAgent.Infrastructure.Storage
{

    public class JsonFileOfflineQueue : IOfflineQueue
    {
        private const string QueueFile = @"C:\ProgramData\SnipeAgent\offline_queue.json";
        private readonly ILogger<JsonFileOfflineQueue> _logger;
        private readonly SemaphoreSlim _semaphore = new(1, 1);

        private static readonly JsonSerializerOptions _json = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public JsonFileOfflineQueue(ILogger<JsonFileOfflineQueue> logger)
        {
            _logger = logger;
            Directory.CreateDirectory(Path.GetDirectoryName(QueueFile)!);
        }

        public async Task EnqueueAsync(AssetData data)
        {
            await _semaphore.WaitAsync();
            try
            {
                var list = await LoadListAsync();
                list.RemoveAll(x => x.MacAddress == data.MacAddress);
                list.Add(data);
                await SaveListAsync(list);
                _logger.LogInformation("[OfflineQueue] Enqueued {Mac}", data.MacAddress);
            }
            finally { _semaphore.Release(); }
        }

        public async Task<IEnumerable<AssetData>> GetPendingAsync()
        {
            await _semaphore.WaitAsync();
            try { return await LoadListAsync(); }
            finally { _semaphore.Release(); }
        }

        public async Task MarkSentAsync(AssetData data)
        {
            await _semaphore.WaitAsync();
            try
            {
                var list = await LoadListAsync();
                list.RemoveAll(x => x.MacAddress == data.MacAddress);
                await SaveListAsync(list);
            }
            finally { _semaphore.Release(); }
        }

        public async Task<bool> HasPendingAsync()
        {
            var list = await GetPendingAsync();
            return list.Any();
        }

        private async Task<List<AssetData>> LoadListAsync()
        {
            if (!File.Exists(QueueFile)) return new();
            try
            {
                var text = await File.ReadAllTextAsync(QueueFile);
                return JsonSerializer.Deserialize<List<AssetData>>(text, _json) ?? new();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to read offline queue");
                return new();
            }
        }

        private async Task SaveListAsync(List<AssetData> list)
        {
            var text = JsonSerializer.Serialize(list, _json);
            await File.WriteAllTextAsync(QueueFile, text);
        }
    }
}
