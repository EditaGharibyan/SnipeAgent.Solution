using SnipeAgent.Domain.Models;

namespace SnipeAgent.Domain.Interfaces
{
    public interface ISnipeItClient
    {
        Task<int?> FindAssetByMacAsync(string macAddress);
        Task<bool> CreateAssetAsync(AssetData data);
        Task<bool> UpdateAssetAsync(int assetId, AssetData data);
        Task<bool> IsServerReachableAsync();
        Task<int?> GetOrCreateLocationAsync(string locationName);
    }

}
