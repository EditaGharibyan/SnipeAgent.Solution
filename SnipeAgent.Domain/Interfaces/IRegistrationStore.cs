using SnipeAgent.Domain.Models;

namespace SnipeAgent.Domain.Interfaces
{
    public interface IRegistrationStore
    {
        Task<RegistrationInfo?> LoadAsync();
        Task SaveAsync(RegistrationInfo info);
        bool Exists();
    }

}
