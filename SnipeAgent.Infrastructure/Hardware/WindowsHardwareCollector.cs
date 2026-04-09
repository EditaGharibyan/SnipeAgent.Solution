using Microsoft.Extensions.Logging;
using SnipeAgent.Domain.Interfaces;
using SnipeAgent.Domain.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace SnipeAgent.Infrastructure.Hardware
{
    public class WindowsHardwareCollector : IHardwareCollector
    {
        private readonly ILogger<WindowsHardwareCollector> _logger;

        public WindowsHardwareCollector(ILogger<WindowsHardwareCollector> logger)
        {
            _logger = logger;
        }

        public async Task<AssetData> CollectAsync()
        {
            _logger.LogInformation("[Hardware] Collecting system data...");

            var data = new AssetData
            {
                LastStartup = DateTime.Now,
                Hostname = GetHostname(),
                SerialNumber = GetSerialNumber(),
                Cpu = GetCpu(),
                Ram = GetRam(),
                Disk = GetDisk(),
                OperatingSystem = GetOs(),
                IpAddress = GetIpAddress(),
                MacAddress = GetMacAddress(),
                LoggedUser = GetLoggedUser(),
                ConnectedDevices = await GetConnectedDevicesAsync(),
                CollectedAt = DateTime.UtcNow
            };

            _logger.LogInformation("[Hardware] Done: {Host} / {Mac}", data.Hostname, data.MacAddress);
            return data;
        }

        private string GetHostname() => Environment.MachineName;

        private string GetSerialNumber()
        {
            try
            {
                using var query = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BIOS");
                foreach (ManagementObject obj in query.Get())
                    return obj["SerialNumber"]?.ToString()?.Trim() ?? "UNKNOWN";
            }
            catch (Exception ex) { _logger.LogWarning(ex, "SerialNumber read failed"); }
            return "UNKNOWN";
        }

        private string GetCpu()
        {
            try
            {
                using var query = new ManagementObjectSearcher(
                    "SELECT Name, NumberOfCores, MaxClockSpeed FROM Win32_Processor");
                foreach (ManagementObject obj in query.Get())
                {
                    var name = obj["Name"]?.ToString()?.Trim() ?? "";
                    var cores = obj["NumberOfCores"]?.ToString() ?? "?";
                    var mhz = obj["MaxClockSpeed"]?.ToString() ?? "?";
                    return $"{name} ({cores} cores @ {mhz} MHz)";
                }
            }
            catch (Exception ex) { _logger.LogWarning(ex, "CPU read failed"); }
            return "Unknown";
        }

        private string GetRam()
        {
            try
            {
                using var query = new ManagementObjectSearcher(
                    "SELECT TotalVisibleMemorySize FROM Win32_OperatingSystem");
                foreach (ManagementObject obj in query.Get())
                {
                    var kb = Convert.ToInt64(obj["TotalVisibleMemorySize"]);
                    return $"{kb / 1024.0 / 1024.0:F1} GB";
                }
            }
            catch (Exception ex) { _logger.LogWarning(ex, "RAM read failed"); }
            return "Unknown";
        }

        private string GetDisk()
        {
            try
            {
                var disks = new List<string>();
                using var query = new ManagementObjectSearcher(
                    "SELECT Model, Size FROM Win32_DiskDrive");
                foreach (ManagementObject obj in query.Get())
                {
                    var model = obj["Model"]?.ToString()?.Trim() ?? "Unknown";
                    var sizeB = Convert.ToInt64(obj["Size"] ?? 0L);
                    var sizeGb = sizeB / 1024.0 / 1024.0 / 1024.0;
                    disks.Add($"{model} ({sizeGb:F0} GB)");
                }
                return string.Join("; ", disks);
            }
            catch (Exception ex) { _logger.LogWarning(ex, "Disk read failed"); }
            return "Unknown";
        }

        private string GetOs()
        {
            try
            {
                using var query = new ManagementObjectSearcher(
                    "SELECT Caption, Version FROM Win32_OperatingSystem");
                foreach (ManagementObject obj in query.Get())
                    return $"{obj["Caption"]} ({obj["Version"]})";
            }
            catch (Exception ex) { _logger.LogWarning(ex, "OS read failed"); }
            return $"{Environment.OSVersion}";
        }

        private string GetIpAddress()
        {
            try
            {
                using var socket = new Socket(
                    AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                socket.Connect("8.8.8.8", 80);
                return (socket.LocalEndPoint as IPEndPoint)?.Address.ToString() ?? "Unknown";
            }
            catch { return "Unknown"; }
        }

        private string GetMacAddress()
        {
            try
            {
                var nic = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == OperationalStatus.Up
                             && n.NetworkInterfaceType != NetworkInterfaceType.Loopback
                             && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel
                             && n.GetPhysicalAddress().ToString() != "")
                    .OrderByDescending(n => n.Speed)
                    .FirstOrDefault();

                if (nic != null)
                {
                    var bytes = nic.GetPhysicalAddress().GetAddressBytes();
                    return string.Join(":", bytes.Select(b => b.ToString("X2")));
                }
            }
            catch (Exception ex) { _logger.LogWarning(ex, "MAC read failed"); }
            return "00:00:00:00:00:00";
        }

        private string GetLoggedUser() => Environment.UserName;

        private async Task<List<ConnectedDevice>> GetConnectedDevicesAsync()
        {
            var devices = new List<ConnectedDevice>();
            await Task.Run(() =>
            {
                try { devices.AddRange(GetPrinters()); } catch { }
                try { devices.AddRange(GetMonitors()); } catch { }
                try { devices.AddRange(GetUsbDevices()); } catch { }
            });
            return devices;
        }

        private IEnumerable<ConnectedDevice> GetPrinters()
        {
            using var query = new ManagementObjectSearcher(
                "SELECT Name, DeviceID FROM Win32_Printer WHERE WorkOffline=FALSE");
            foreach (ManagementObject obj in query.Get())
                yield return new ConnectedDevice
                {
                    Name = obj["Name"]?.ToString() ?? "",
                    DeviceId = obj["DeviceID"]?.ToString() ?? "",
                    DeviceType = "Printer"
                };
        }

        private IEnumerable<ConnectedDevice> GetMonitors()
        {
            using var query = new ManagementObjectSearcher(
                "SELECT Name, DeviceID FROM Win32_DesktopMonitor");
            foreach (ManagementObject obj in query.Get())
                yield return new ConnectedDevice
                {
                    Name = obj["Name"]?.ToString() ?? "",
                    DeviceId = obj["DeviceID"]?.ToString() ?? "",
                    DeviceType = "Monitor"
                };
        }

        private IEnumerable<ConnectedDevice> GetUsbDevices()
        {
            using var query = new ManagementObjectSearcher(
                "SELECT Name, DeviceID, Manufacturer FROM Win32_PnPEntity WHERE DeviceID LIKE 'USB%'");
            foreach (ManagementObject obj in query.Get())
            {
                var name = obj["Name"]?.ToString() ?? "";
                if (string.IsNullOrWhiteSpace(name)) continue;
                yield return new ConnectedDevice
                {
                    Name = name,
                    DeviceId = obj["DeviceID"]?.ToString() ?? "",
                    Manufacturer = obj["Manufacturer"]?.ToString() ?? "",
                    DeviceType = "USB"
                };
            }
        }
    }

}
