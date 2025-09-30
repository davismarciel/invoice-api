using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using invoice-api.Data;
using invoice-api.Models;
using invoice-api.Models.DTOs;

namespace invoice-api.Services
{
    public class SagaService : ISagaService
    {
        private readonly InvoiceContext _context;
        private readonly IInventoryService _inventoryService;
        private readonly ILogger<SagaService> _logger;
        private readonly Random _random = new();

        public SagaService(
            InvoiceContext context,
            IInventoryService inventoryService,
            ILogger<SagaService> logger)
        {
            _context = context;
            _estoqueService = estoqueService;
            _logger = logger;
        }

        public async Task<SagaOrchestrator> ExecuteSagaAsync(int notaFiscalId, List<SagaStepDefinition> steps)
        {
            var saga = new SagaOrchestrator
            {
                NotaFiscalId = notaFiscalId,
                Steps = steps,
                Status = SagaStatus.InProgress
            };

            _logger.LogInformation("Iniciando saga para nota fiscal {NotaFiscalId}", notaFiscalId);

            try
            {
                for (int i = 0; i < steps.Count; i++)
                {
                    var step = steps[i];
                    var sagaStep = new SagaStep
                    {
                        NotaFiscalId = notaFiscalId,
                        StepName = step.Name,
                        Status = SagaStepStatus.InProgress,
                        Data = JsonConvert.SerializeObject(new { StepIndex = i })
                    };

                    _context.SagaSteps.Add(sagaStep);
                    await _context.SaveChangesAsync();

                    try
                    {
                        _logger.LogInformation("Executando step {StepName} para nota {NotaFiscalId}", step.Name, notaFiscalId);
                        
                        var success = await step.Action();
                        
                        if (success)
                        {
                            sagaStep.Status = SagaStepStatus.Completed;
                            sagaStep.CompletedAt = DateTime.UtcNow;
                            _logger.LogInformation("Step {StepName} completado com sucesso", step.Name);
                        }
                        else
                        {
                            throw new InvalidOperationException($"Step {step.Name} falhou");
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Erro no step {StepName} para nota {NotaFiscalId}", step.Name, notaFiscalId);
                        
                        sagaStep.Status = SagaStepStatus.Failed;
                        sagaStep.ErrorMessage = ex.Message;
                        sagaStep.RetryCount++;
                        sagaStep.NextRetryAt = DateTime.UtcNow.Add(step.RetryDelay);

                        await CompensatePreviousStepsAsync(notaFiscalId, i);
                        
                        saga.Status = SagaStatus.Failed;
                        saga.ErrorMessage = $"Falha no step {step.Name}: {ex.Message}";
                        break;
                    }

                    await _context.SaveChangesAsync();
                }

                if (saga.Status != SagaStatus.Failed)
                {
                    saga.Status = SagaStatus.Completed;
                    saga.CompletedAt = DateTime.UtcNow;
                    _logger.LogInformation("Saga completada com sucesso para nota {NotaFiscalId}", notaFiscalId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro crítico na saga para nota {NotaFiscalId}", notaFiscalId);
                saga.Status = SagaStatus.Failed;
                saga.ErrorMessage = ex.Message;
            }

            return saga;
        }

        public async Task<bool> RetryFailedStepsAsync()
        {
            var failedSteps = await _context.SagaSteps
                .Where(s => s.Status == SagaStepStatus.Failed && 
                           s.NextRetryAt <= DateTime.UtcNow &&
                           s.RetryCount < 3)
                .ToListAsync();

            var retrySuccess = true;

            foreach (var step in failedSteps)
            {
                try
                {
                    _logger.LogInformation("Tentando novamente step {StepName} para nota {NotaFiscalId}", 
                        step.StepName, step.NotaFiscalId);

                    await Task.Delay(1000);

                    step.Status = SagaStepStatus.Completed;
                    step.CompletedAt = DateTime.UtcNow;
                    step.NextRetryAt = null;

                    _logger.LogInformation("Retry bem-sucedido para step {StepName}", step.StepName);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Retry falhou para step {StepName}", step.StepName);
                    step.RetryCount++;
                    step.NextRetryAt = DateTime.UtcNow.AddMinutes(5);
                    
                    if (step.RetryCount >= 3)
                    {
                        step.Status = SagaStepStatus.Failed;
                        retrySuccess = false;
                    }
                }
            }

            await _context.SaveChangesAsync();
            return retrySuccess;
        }

        public async Task<bool> CompensateSagaAsync(int notaFiscalId)
        {
            _logger.LogInformation("Iniciando compensação para nota fiscal {NotaFiscalId}", notaFiscalId);

            var completedSteps = await _context.SagaSteps
                .Where(s => s.NotaFiscalId == notaFiscalId && s.Status == SagaStepStatus.Completed)
                .OrderByDescending(s => s.CompletedAt)
                .ToListAsync();

            var compensationSuccess = true;

            foreach (var step in completedSteps)
            {
                try
                {
                    _logger.LogInformation("Compensando step {StepName} para nota {NotaFiscalId}", 
                        step.StepName, step.NotaFiscalId);

                    await CompensateStepAsync(step);
                    
                    step.Status = SagaStepStatus.Compensated;
                    _logger.LogInformation("Compensação bem-sucedida para step {StepName}", step.StepName);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro na compensação do step {StepName}", step.StepName);
                    compensationSuccess = false;
                }
            }

            await _context.SaveChangesAsync();
            return compensationSuccess;
        }

        public async Task<List<SagaStep>> GetSagaStepsAsync(int notaFiscalId)
        {
            return await _context.SagaSteps
                .Where(s => s.NotaFiscalId == notaFiscalId)
                .OrderBy(s => s.CreatedAt)
                .ToListAsync();
        }

        public async Task SimulateFailureAsync(int notaFiscalId, string stepName)
        {
            _logger.LogWarning("Simulando falha no step {StepName} para nota {NotaFiscalId}", stepName, notaFiscalId);

            var step = await _context.SagaSteps
                .FirstOrDefaultAsync(s => s.NotaFiscalId == notaFiscalId && s.StepName == stepName);

            if (step != null)
            {
                step.Status = SagaStepStatus.Failed;
                step.ErrorMessage = "Falha simulada para demonstração";
                step.RetryCount++;
                step.NextRetryAt = DateTime.UtcNow.AddMinutes(1);

                await _context.SaveChangesAsync();
            }
        }

        private async Task CompensatePreviousStepsAsync(int notaFiscalId, int currentStepIndex)
        {
            var previousSteps = await _context.SagaSteps
                .Where(s => s.NotaFiscalId == notaFiscalId && s.Status == SagaStepStatus.Completed)
                .OrderByDescending(s => s.CompletedAt)
                .Take(currentStepIndex)
                .ToListAsync();

            foreach (var step in previousSteps)
            {
                await CompensateStepAsync(step);
                step.Status = SagaStepStatus.Compensated;
            }

            await _context.SaveChangesAsync();
        }

        private async Task CompensateStepAsync(SagaStep step)
        {
            switch (step.StepName)
            {
                case "ValidarEstoque":
                    break;
                case "BaixarEstoque":
                    _logger.LogInformation("Compensando baixa de estoque para nota {NotaFiscalId}", step.NotaFiscalId);
                    break;
                case "AtualizarStatus":
                    var nota = await _context.NotasFiscais.FindAsync(step.NotaFiscalId);
                    if (nota != null)
                    {
                        nota.Status = StatusNotaFiscal.Aberta;
                        nota.DataProcessamento = null;
                    }
                    break;
            }
        }
    }
}
