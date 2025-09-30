using invoice-api.Models;

namespace invoice-api.Services
{
    public interface ISagaService
    {
        Task<SagaOrchestrator> ExecuteSagaAsync(int invoiceId, List<SagaStepDefinition> steps);
        Task<bool> RetryFailedStepsAsync();
        Task<bool> CompensateSagaAsync(int invoiceId);
        Task<List<SagaStep>> GetSagaStepsAsync(int invoiceId);
        Task SimulateFailureAsync(int invoiceId, string stepName);
    }
}
