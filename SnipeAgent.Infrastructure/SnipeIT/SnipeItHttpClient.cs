using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SnipeAgent.Domain.Interfaces;
using SnipeAgent.Domain.Models;
using System.Net.Http.Json;
using System.Text.Json;

namespace SnipeAgent.Infrastructure.SnipeIT;

public class SnipeItHttpClient : ISnipeItClient
{
    private readonly HttpClient _http;
    private readonly SnipeItConfig _config;
    private readonly ILogger<SnipeItHttpClient> _logger;

    public SnipeItHttpClient(HttpClient http, IOptions<SnipeItConfig> config,
        ILogger<SnipeItHttpClient> logger)
    {
        _http = http;
        _config = config.Value;
        _logger = logger;

        _http.BaseAddress = new Uri(_config.BaseUrl);
        _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {_config.ApiToken}");
        _http.DefaultRequestHeaders.Add("Accept", "application/json");
        _http.Timeout = TimeSpan.FromSeconds(15);
    }

    public async Task<bool> IsServerReachableAsync()
    {
        try
        {
            var res = await _http.GetAsync("/api/v1/hardware?limit=1");
            return res.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<int?> FindAssetByMacAsync(string macAddress)
    {
        try
        {
            var encoded = Uri.EscapeDataString(macAddress);
            var res = await _http.GetAsync($"/api/v1/hardware?search={encoded}&limit=50");
            if (!res.IsSuccessStatusCode) return null;

            var json = await res.Content.ReadFromJsonAsync<JsonElement>();
            var rows = json.GetProperty("rows");

            foreach (var row in rows.EnumerateArray())
            {
                if (row.TryGetProperty("custom_fields", out var cf))
                {
                    foreach (var field in cf.EnumerateObject())
                    {
                        if (field.Value.TryGetProperty("value", out var val))
                        {
                            var fieldVal = val.GetString() ?? "";
                            if (string.Equals(fieldVal, macAddress,
                                StringComparison.OrdinalIgnoreCase))
                                return row.GetProperty("id").GetInt32();
                        }
                    }
                }
            }
        }
        catch (Exception ex) { _logger.LogWarning(ex, "FindAssetByMac failed"); }
        return null;
    }

    public async Task<int?> GetOrCreateLocationAsync(string locationName)
    {
        if (string.IsNullOrWhiteSpace(locationName)) return null;

        try
        {
            // Որոնել գոյություն ունեցող location
            var encoded = Uri.EscapeDataString(locationName);
            var res = await _http.GetAsync($"/api/v1/locations?search={encoded}&limit=50");
            if (res.IsSuccessStatusCode)
            {
                var json = await res.Content.ReadFromJsonAsync<JsonElement>();
                var rows = json.GetProperty("rows");
                foreach (var row in rows.EnumerateArray())
                {
                    if (row.TryGetProperty("name", out var n) &&
                        string.Equals(n.GetString(), locationName,
                            StringComparison.OrdinalIgnoreCase))
                        return row.GetProperty("id").GetInt32();
                }
            }

            // Չկա — ստեղծել նոր location
            var payload = new Dictionary<string, object?> { ["name"] = locationName };
            var createRes = await _http.PostAsJsonAsync("/api/v1/locations", payload);
            if (createRes.IsSuccessStatusCode)
            {
                var created = await createRes.Content.ReadFromJsonAsync<JsonElement>();
                if (created.TryGetProperty("payload", out var p) &&
                    p.TryGetProperty("id", out var idEl))
                    return idEl.GetInt32();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "GetOrCreateLocation failed for {Name}", locationName);
        }

        return null;
    }

    public async Task<bool> CreateAssetAsync(AssetData data)
    {
        try
        {
            var locationId = await GetOrCreateLocationAsync(data.RoomNumber);
            var payload = BuildPayload(data, locationId);
            var res = await _http.PostAsJsonAsync("/api/v1/hardware", payload);
            if (!res.IsSuccessStatusCode)
            {
                var err = await res.Content.ReadAsStringAsync();
                _logger.LogError("[SnipeIT] Create failed {Code}: {Body}", res.StatusCode, err);
                return false;
            }
            _logger.LogInformation("[SnipeIT] Asset created for {Mac}", data.MacAddress);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SnipeIT] Create exception");
            return false;
        }
    }

    public async Task<bool> UpdateAssetAsync(int assetId, AssetData data)
    {
        try
        {
            var locationId = await GetOrCreateLocationAsync(data.RoomNumber);
            var payload = BuildPayload(data, locationId);
            var res = await _http.PutAsJsonAsync($"/api/v1/hardware/{assetId}", payload);
            if (!res.IsSuccessStatusCode)
            {
                var err = await res.Content.ReadAsStringAsync();
                _logger.LogError("[SnipeIT] Update failed {Code}: {Body}", res.StatusCode, err);
                return false;
            }
            _logger.LogInformation("[SnipeIT] Asset {Id} updated", assetId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[SnipeIT] Update exception");
            return false;
        }
    }

    private Dictionary<string, object?> BuildPayload(AssetData data, int? locationId)
    {
        var mac = data.MacAddress.Replace(":", "");
        var macSuffix = mac.Length >= 6 ? mac[^6..] : mac;
        var tag = $"{data.Hostname}-{macSuffix}";
        return new Dictionary<string, object?>
        {
            ["asset_tag"] = tag,
            ["name"] = string.IsNullOrEmpty(data.AssetName)
                                            ? data.Hostname : data.AssetName,
            ["status_id"] = _config.StatusId,
            ["model_id"] = _config.ModelId,
            ["serial"] = data.SerialNumber,
            ["location_id"] = locationId,//
              //_snipeit_last_update_7
            ["_snipeit_last_update_7"] = data.LastStartup.ToString("yyyy-MM-dd HH:mm:ss"),
            [_config.FieldCpu] = data.Cpu,
            [_config.FieldRam] = data.Ram,
            [_config.FieldMac] = data.MacAddress,
            [_config.FieldDisk] = data.Disk,
            [_config.FieldOs] = data.OperatingSystem,
            [_config.FieldIp] = data.IpAddress,
            [_config.FieldLoggedUser] = data.LoggedUser,
        };
    }
}