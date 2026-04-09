using SnipeAgent.Domain.Models;

namespace SnipeAgent.Domain.Interfaces
{
    public interface IOfflineQueue
    {
        Task EnqueueAsync(AssetData data);
        Task<IEnumerable<AssetData>> GetPendingAsync();
        Task MarkSentAsync(AssetData data);
        Task<bool> HasPendingAsync();
    }

}
