using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using invoice-api.Models.DTOs;
using Polly;
using Polly.Extensions.Http;
using System.Net;

namespace invoice-api.Services
{
    public class InventoryService : IInventoryService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<InventoryService> _logger;
        private readonly IAsyncPolicy<HttpResponseMessage> _retryPolicy;

        public InventoryService(HttpClient httpClient, ILogger<InventoryService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            
            _retryPolicy = Policy
                .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
                .Or<HttpRequestException>()
                .WaitAndRetryAsync(
                    retryCount: 3,
                    sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                    onRetry: (outcome, timespan, retryCount, context) =>
                    {
                        _logger.LogWarning("Tentativa {RetryCount} falhou. Tentando novamente em {Delay}ms", 
                            retryCount, timespan.TotalMilliseconds);
                    })
                .WrapAsync(
                    Policy
                        .HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
                        .Or<HttpRequestException>()
                        .CircuitBreakerAsync(
                            handledEventsAllowedBeforeBreaking: 3,
                            durationOfBreak: TimeSpan.FromSeconds(30),
                            onBreak: (exception, duration) =>
                            {
                                _logger.LogError("Circuit breaker aberto por {Duration} segundos", duration.TotalSeconds);
                            },
                            onReset: () =>
                            {
                                _logger.LogInformation("Circuit breaker fechado");
                            }
                        )
                );
        }

        public async Task<ValidateProductResponse> ValidateProductAsync(int productId)
        {
            try
            {
                _logger.LogInformation("Validando produto {ProductId}", productId);

                var response = await _retryPolicy.ExecuteAsync(async () =>
                {
                    return await _httpClient.GetAsync($"api/v1/products/{productId}");
                });

                if (response.IsSuccessStatusCode)
                {
                    var content = await response.Content.ReadAsStringAsync();
                    var product = JsonConvert.DeserializeObject<ProductInventoryDto>(content);
                    
                    return new ValidateProductResponse
                    {
                        Exists = product != null,
                        Name = product?.Name ?? string.Empty,
                        Stock = product?.Stock ?? 0
                    };
                }

                _logger.LogError("Erro ao validar produto {ProductId}: {StatusCode}", productId, response.StatusCode);
                return new ValidateProductResponse { Exists = false };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao validar produto {ProductId}", productId);
                return new ValidateProductResponse { Exists = false };
            }
        }

        public async Task<ProcessStockReductionResponse> ProcessStockReductionAsync(ProcessStockReductionRequest request)
        {
            try
            {
                _logger.LogInformation("Processando baixa de estoque para nota {InvoiceId}", request.InvoiceId);

                var inventoryRequest = new
                {
                    items = request.Items.Select(item => new
                    {
                        product_id = item.ProductId,
                        quantity = (int)item.Quantity
                    })
                };
                
                var json = JsonConvert.SerializeObject(inventoryRequest);
                var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

                var response = await _retryPolicy.ExecuteAsync(async () =>
                {
                    return await _httpClient.PostAsync("api/v1/inventory/reduce", content);
                });

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();
                    var result = JsonConvert.DeserializeObject<ProcessStockReductionResponse>(responseContent);
                    return result ?? new ProcessStockReductionResponse { Success = false, FailureReason = "Resposta inválida do serviço" };
                }

                _logger.LogError("Erro ao processar baixa de estoque: {StatusCode}", response.StatusCode);
                return new ProcessStockReductionResponse 
                { 
                    Success = false, 
                    FailureReason = $"Erro de comunicação: {response.StatusCode}" 
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar baixa de estoque para nota {InvoiceId}", request.InvoiceId);
                return new ProcessStockReductionResponse 
                { 
                    Success = false, 
                    FailureReason = "Erro de comunicação com o serviço de estoque" 
                };
            }
        }
    }
}
