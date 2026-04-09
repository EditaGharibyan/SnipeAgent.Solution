using Microsoft.Extensions.Logging;
using SnipeAgent.Application.Algorithms;
using SnipeAgent.Domain.Interfaces;
using SnipeAgent.Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SnipeAgent.Application.Services
{
    public class AgentService
    {
        private readonly IHardwareCollector _hardware;
        private readonly ISnipeItClient _snipeIt;
        private readonly IOfflineQueue _queue;
        private readonly IRegistrationStore _registrationStore;
        private readonly ILogger<AgentService> _logger;

        private readonly LruCache<string, int> _assetIdCache;
        private readonly LruCache<string, AssetData> _dataCache;
        private readonly BloomFilter _knownMacs;
        private readonly DeltaUpdateDetector _delta;

        public AgentService(
            IHardwareCollector hardware,
            ISnipeItClient snipeIt,
            IOfflineQueue queue,
            IRegistrationStore registrationStore,
            ILogger<AgentService> logger)
        {
            _hardware = hardware;
            _snipeIt = snipeIt;
            _queue = queue;
            _registrationStore = registrationStore;
            _logger = logger;

            _assetIdCache = new LruCache<string, int>(capacity: 1000);
            _dataCache = new LruCache<string, AssetData>(capacity: 100);
            _knownMacs = new BloomFilter(expectedItems: 1000);
            _delta = new DeltaUpdateDetector();
        }

        public async Task RunSyncAsync(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("[AgentService] Sync started at {Time}", DateTime.Now);
            try
            {
                var current = await _hardware.CollectAsync();

                var reg = await _registrationStore.LoadAsync();
                if (reg != null)
                {
                    current.AssetName = reg.AssetName;
                    current.RoomNumber = reg.RoomNumber;
                }

                if (await _snipeIt.IsServerReachableAsync())
                {
                    await FlushOfflineQueueAsync(cancellationToken);
                    await SyncAssetAsync(current, cancellationToken);
                }
                else
                {
                    _logger.LogWarning("[AgentService] Server unreachable — queuing offline");
                    await _queue.EnqueueAsync(current);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[AgentService] Sync failed");
            }
        }

        private async Task SyncAssetAsync(AssetData current, CancellationToken cancellationToken)
        {
            var mac = current.MacAddress;
            bool probablyExists = _knownMacs.MightContain(mac);
            int? assetId = null;

            if (probablyExists)
            {
                if (!_assetIdCache.TryGet(mac, out int cachedId))
                {
                    assetId = await _snipeIt.FindAssetByMacAsync(mac);
                    if (assetId.HasValue)
                        _assetIdCache.Set(mac, assetId.Value);
                }
                else
                {
                    assetId = cachedId;
                }
            }

            if (assetId.HasValue)
            {
                _dataCache.TryGet(mac, out var previous);
                if (_delta.HasChanges(previous, current))
                {
                    _logger.LogInformation("[AgentService] Updating asset {Id}", assetId);
                    await _snipeIt.UpdateAssetAsync(assetId.Value, current);
                    _dataCache.Set(mac, current);
                }
                else
                {
                    _logger.LogInformation("[AgentService] No changes for {Mac}", mac);
                }
            }
            else
            {
                _logger.LogInformation("[AgentService] Creating new asset for {Mac}", mac);
                bool created = await _snipeIt.CreateAssetAsync(current);
                if (created)
                {
                    _knownMacs.Add(mac);
                    var newId = await _snipeIt.FindAssetByMacAsync(mac);
                    if (newId.HasValue)
                        _assetIdCache.Set(mac, newId.Value);
                    _dataCache.Set(mac, current);
                }
            }
        }

        private async Task FlushOfflineQueueAsync(CancellationToken cancellationToken)
        {
            if (!await _queue.HasPendingAsync()) return;
            _logger.LogInformation("[AgentService] Flushing offline queue...");
            var pending = await _queue.GetPendingAsync();
            foreach (var asset in pending)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await SyncAssetAsync(asset, cancellationToken);
                await _queue.MarkSentAsync(asset);
            }
        }
    }
}
