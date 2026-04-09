using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SnipeAgent.Infrastructure.SnipeIT
{
    public class SnipeItConfig
    {
        public string BaseUrl { get; set; } = string.Empty;
        public string ApiToken { get; set; } = string.Empty;
        public int ModelId { get; set; } = 1;
        public int StatusId { get; set; } = 2;
        public string FieldCpu { get; set; } = "_snipeit_cpu_3";
        public string FieldRam { get; set; } = "_snipeit_ram_2";
        public string FieldMac { get; set; } = "_snipeit_mac_address_1";
        public string FieldDisk { get; set; } = "_snipeit_disk_4";
        public string FieldOs { get; set; } = "_snipeit_os_5";
        public string FieldIp { get; set; } = "_snipeit_ip_6";
        public string FieldLoggedUser { get; set; } = "_snipeit_last_startup_7";
        public string FieldRoom { get; set; } = "_snipeit_room_8";
    }
}
