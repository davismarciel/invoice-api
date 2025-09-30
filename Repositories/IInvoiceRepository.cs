using invoice-api.Models;

namespace invoice-api.Repositories
{
    public interface IInvoiceRepository
    {
        Task<Invoice?> GetByIdAsync(int id);
        Task<Invoice?> GetByNumberAsync(string numero);
        Task<IEnumerable<Invoice>> GetAllAsync();
        Task<Invoice> CreateAsync(Invoice invoice);
        Task<Invoice> UpdateAsync(Invoice invoice);
        Task<bool> ExistsNumberAsync(string numero);
        Task<string> GenerateNextNumberAsync();
    }
}
