using Microsoft.Extensions.Logging;
using SnipeAgent.Domain.Interfaces;
using SnipeAgent.Domain.Models;
using System.Text.Json;

namespace SnipeAgent.Infrastructure.Storage
{
    public class JsonRegistrationStore : IRegistrationStore
    {
        private const string RegFile = @"C:\ProgramData\SnipeAgent\registration.json";
        private readonly ILogger<JsonRegistrationStore> _logger;

        private static readonly JsonSerializerOptions _json = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public JsonRegistrationStore(ILogger<JsonRegistrationStore> logger)
        {
            _logger = logger;
            Directory.CreateDirectory(Path.GetDirectoryName(RegFile)!);
        }

        public bool Exists() => File.Exists(RegFile);

        public async Task<RegistrationInfo?> LoadAsync()
        {
            if (!File.Exists(RegFile)) return null;
            try
            {
                var text = await File.ReadAllTextAsync(RegFile);
                return JsonSerializer.Deserialize<RegistrationInfo>(text, _json);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to load registration");
                return null;
            }
        }

        public async Task SaveAsync(RegistrationInfo info)
        {
            var text = JsonSerializer.Serialize(info, _json);
            await File.WriteAllTextAsync(RegFile, text);
            _logger.LogInformation("[Registration] Saved: {Name}, Room {Room}",
                info.AssetName, info.RoomNumber);
        }
    }
}
