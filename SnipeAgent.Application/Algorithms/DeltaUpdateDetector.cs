using SnipeAgent.Domain.Models;

namespace SnipeAgent.Application.Algorithms
{
    public class DeltaUpdateDetector
    {
        public Dictionary<string, object?> GetChangedFields(AssetData? previous, AssetData current)
        {
            if (previous == null)
                return GetAllFields(current);

            var changes = new Dictionary<string, object?>();

            CheckField(changes, "hostname", previous.Hostname, current.Hostname);
            CheckField(changes, "cpu", previous.Cpu, current.Cpu);
            CheckField(changes, "ram", previous.Ram, current.Ram);
            CheckField(changes, "disk", previous.Disk, current.Disk);
            CheckField(changes, "os", previous.OperatingSystem, current.OperatingSystem);
            CheckField(changes, "ip_address", previous.IpAddress, current.IpAddress);
            CheckField(changes, "last_update",
                previous.LastStartup.ToString("yyyy-MM-dd HH:mm:ss"),
                current.LastStartup.ToString("yyyy-MM-dd HH:mm:ss")); 
            CheckField(changes, "mac_address", previous.MacAddress, current.MacAddress);
            changes["last_sync"] = current.CollectedAt.ToString("O");
            return changes;
        }

        public bool HasChanges(AssetData? previous, AssetData current)
            => GetChangedFields(previous, current).Count >= 1;

        private static void CheckField(Dictionary<string, object?> changes,
            string fieldName, string? oldVal, string? newVal)
        {
            if (oldVal != newVal)
                changes[fieldName] = newVal;
        }

        private static Dictionary<string, object?> GetAllFields(AssetData data) => new()
        {
            ["hostname"] = data.Hostname,
            ["cpu"] = data.Cpu,
            ["ram"] = data.Ram,
            ["disk"] = data.Disk,
            ["os"] = data.OperatingSystem,
            ["ip_address"] = data.IpAddress,
            ["mac_address"] = data.MacAddress,
            ["last_update"] = data.LastStartup.ToString("yyyy-MM-dd HH:mm:ss"),
            ["last_sync"] = data.CollectedAt.ToString("O"),
        };
    }
}
