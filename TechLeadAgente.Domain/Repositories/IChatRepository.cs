using TechLeadAgente.Domain.Entities;

namespace TechLeadAgente.Domain.Repositories {
    public interface IChatRepository {
        Task<long> SaveAsync(SessaoChat sessaoChat);
        Task<SessaoChat?> GetByIdAsync(long id);
        Task UpdateAsync(SessaoChat sessaoChat);
        Task<IEnumerable<SessaoChat>> GetAllAsync();
    }
}
