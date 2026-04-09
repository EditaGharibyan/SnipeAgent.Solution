using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SnipeAgent.Domain.Models
{
    public class AssetData
    {
        public DateTime LastStartup { get; set; } = DateTime.Now;
        public string SerialNumber { get; set; } = string.Empty;
        public string Hostname { get; set; } = string.Empty;
        public string AssetName { get; set; } = string.Empty;
        public string RoomNumber { get; set; } = string.Empty;
        public string Cpu { get; set; } = string.Empty;
        public string Ram { get; set; } = string.Empty;
        public string Disk { get; set; } = string.Empty;
        public string OperatingSystem { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public string MacAddress { get; set; } = string.Empty;
        public string LoggedUser { get; set; } = string.Empty;
        public DateTime CollectedAt { get; set; } = DateTime.UtcNow;
        public List<ConnectedDevice> ConnectedDevices { get; set; } = new();
    }

}
