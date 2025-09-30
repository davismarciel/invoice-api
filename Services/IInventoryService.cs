using invoice-api.Models.DTOs;

namespace invoice-api.Services
{
    public interface IInventoryService
    {
        Task<ValidateProductResponse> ValidateProductAsync(int productId);
        Task<ProcessStockReductionResponse> ProcessStockReductionAsync(ProcessStockReductionRequest request);
    }
}
