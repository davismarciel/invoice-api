using Microsoft.AspNetCore.Mvc;
using invoice-api.Models;
using invoice-api.Models.DTOs;
using invoice-api.Services;

namespace invoice-api.Controllers
{
    [ApiController]
    [Route("api/saga")]
    public class SagaController : ControllerBase
    {
        private readonly ISagaService _sagaService;
        private readonly IInvoiceService _invoiceService;
        private readonly ILogger<SagaController> _logger;

        public SagaController(
            ISagaService sagaService,
            IInvoiceService invoiceService,
            ILogger<SagaController> logger)
        {
            _sagaService = sagaService;
            _invoiceService = invoiceService;
            _logger = logger;
        }

        [HttpPost("{id}/demonstrate")]
        public async Task<ActionResult> DemonstrateSaga(int id)
        {
            try
            {
                var invoice = await _invoiceService.GetInvoiceAsync(id);
                if (invoice == null)
                {
                    return NotFound(new { message = "Nota fiscal não encontrada" });
                }

                if (invoice.Status != InvoiceStatus.Open)
                {
                    return BadRequest(new { message = "Apenas notas fiscais abertas podem ser processadas" });
                }

                var steps = new List<SagaStepDefinition>
                {
                    new()
                    {
                        Name = "ValidateStock",
                        Action = async () =>
                        {
                            _logger.LogInformation("Validando estoque para nota {Id}", id);
                            await Task.Delay(1000);
                            return true;
                        }
                    },
                    new()
                    {
                        Name = "ReduceStock",
                        Action = async () =>
                        {
                            _logger.LogInformation("Baixando estoque para nota {Id}", id);
                            await Task.Delay(1500);
                            
                            if (Random.Shared.Next(1, 101) <= 30)
                            {
                                throw new InvalidOperationException("Falha simulada na baixa de estoque");
                            }
                            
                            return true;
                        }
                    },
                    new()
                    {
                        Name = "UpdateStatus",
                        Action = async () =>
                        {
                            _logger.LogInformation("Atualizando status da nota {Id}", id);
                            await _invoiceService.StartProcessingAsync(id);
                            return true;
                        }
                    }
                };

                var saga = await _sagaService.ExecuteSagaAsync(id, steps);

                return Ok(new
                {
                    message = "Saga executada",
                    saga = new
                    {
                        invoiceId = saga.InvoiceId,
                        status = saga.Status.ToString(),
                        errorMessage = saga.ErrorMessage,
                        completedAt = saga.CompletedAt
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao demonstrar saga para nota {Id}", id);
                return StatusCode(500, new { message = "Erro interno do servidor" });
            }
        }

        [HttpPost("{id}/simulate-failure/{stepName}")]
        public async Task<ActionResult> SimulateFailure(int id, string stepName)
        {
            try
            {
                await _sagaService.SimulateFailureAsync(id, stepName);
                
                return Ok(new
                {
                    message = $"Falha simulada no step {stepName}",
                    invoiceId = id,
                    stepName = stepName
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao simular falha para nota {Id}, step {StepName}", id, stepName);
                return StatusCode(500, new { message = "Erro interno do servidor" });
            }
        }

        [HttpPost("retry-failed")]
        public async Task<ActionResult> RetryFailedSteps()
        {
            try
            {
                var success = await _sagaService.RetryFailedStepsAsync();
                
                return Ok(new
                {
                    message = success ? "Retry executado com sucesso" : "Alguns retries falharam",
                    success = success
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao executar retry de steps falhados");
                return StatusCode(500, new { message = "Erro interno do servidor" });
            }
        }

        [HttpPost("{id}/compensate")]
        public async Task<ActionResult> CompensateSaga(int id)
        {
            try
            {
                var success = await _sagaService.CompensateSagaAsync(id);
                
                return Ok(new
                {
                    message = success ? "Compensação executada com sucesso" : "Algumas compensações falharam",
                    invoiceId = id,
                    success = success
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao compensar saga para nota {Id}", id);
                return StatusCode(500, new { message = "Erro interno do servidor" });
            }
        }

        [HttpGet("{id}/steps")]
        public async Task<ActionResult<SagaResultDto>> GetSagaSteps(int id)
        {
            try
            {
                var steps = await _sagaService.GetSagaStepsAsync(id);
                
                return Ok(new SagaResultDto {
                    SagaId = id.ToString(),
                    NotaFiscalId = id,
                    Status = "Completed",
                    CreatedAt = DateTime.UtcNow,
                    CompletedAt = DateTime.UtcNow,
                    ErrorMessage = null,
                    Steps = steps.Select(s => new SagaStepResultDto {
                        StepName = s.StepName,
                        Status = s.Status.ToString(),
                        ErrorMessage = s.ErrorMessage,
                        RetryCount = s.RetryCount
                    }).ToList()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao obter steps da saga para nota {Id}", id);
                return StatusCode(500, new { message = "Erro interno do servidor" });
            }
        }
    }
}
