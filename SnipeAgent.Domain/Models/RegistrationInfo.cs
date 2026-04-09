namespace SnipeAgent.Domain.Models
{
    public class RegistrationInfo
    {
        public string AssetName { get; set; } = string.Empty;
        public string RoomNumber { get; set; } = string.Empty;
        public bool IsRegistered { get; set; } = false;
        public DateTime RegisteredAt { get; set; }
        public string MacAddress { get; set; } = string.Empty;
    }

}
