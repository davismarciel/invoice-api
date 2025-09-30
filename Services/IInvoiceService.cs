using invoice-api.Models;
using invoice-api.Models.DTOs;

namespace invoice-api.Services
{
    public interface IInvoiceService
    {
        Task<InvoiceDto> CreateInvoiceAsync(CreateInvoiceDto dto);
        Task<InvoiceDto?> GetInvoiceAsync(int id);
        Task<InvoiceDto?> GetInvoiceByNumberAsync(string numero);
        Task<IEnumerable<InvoiceDto>> GetAllInvoicesAsync();
        Task<InvoiceDto> AddItemAsync(int invoiceId, AddItemDto itemDto);
        Task<InvoiceDto> StartProcessingAsync(int invoiceId);
        Task<InvoiceDto> ProcessInventoryResponseAsync(int invoiceId, ProcessStockReductionResponse response);
    }
}
