using Microsoft.Extensions.Logging;
using invoice-api.Models;
using invoice-api.Models.DTOs;
using invoice-api.Repositories;

namespace invoice-api.Services
{
    public class InvoiceService : IInvoiceService
    {
        private readonly IInvoiceRepository _repository;
        private readonly IInventoryService _inventoryService;
        private readonly ILogger<InvoiceService> _logger;

        public NotaFiscalService(
            IInvoiceRepository repository,
            IInventoryService inventoryService,
            ILogger<InvoiceService> logger)
        {
            _repository = repository;
            _inventoryService = inventoryService;
            _logger = logger;
        }

        public async Task<InvoiceDto> CreateInvoiceAsync(CreateInvoiceDto dto)
        {
            _logger.LogInformation("Criando nova nota fiscal");

            var numero = await _repository.GenerateNextNumberAsync();
            var invoice = new Invoice
            {
                Number = numero,
                Status = InvoiceStatus.Open,
                CreationDate = DateTime.UtcNow
            };

            foreach (var itemDto in dto.Items)
            {
                var validation = await _inventoryService.ValidateProductAsync(itemDto.ProductId);
                
                if (!validation.Exists)
                {
                    throw new InvalidOperationException($"Produto {itemDto.ProductId} não encontrado no estoque");
                }

                var item = new InvoiceItem
                {
                    ProductId = itemDto.ProductId,
                    ProductName = validation.Name,
                    Quantity = itemDto.Quantity,
                    UnitPrice = itemDto.UnitPrice
                };

                invoice.Items.Add(item);
            }

            var createdInvoice = await _repository.CreateAsync(invoice);
            _logger.LogInformation("Nota fiscal {Numero} criada com sucesso", createdInvoice.Number);

            return MapToDto(createdInvoice);
        }

        public async Task<InvoiceDto?> GetInvoiceAsync(int id)
        {
            var invoice = await _repository.GetByIdAsync(id);
            return invoice != null ? MapToDto(invoice) : null;
        }

        public async Task<InvoiceDto?> GetInvoiceByNumberAsync(string numero)
        {
            var invoice = await _repository.GetByNumberAsync(numero);
            return invoice != null ? MapToDto(invoice) : null;
        }

        public async Task<IEnumerable<InvoiceDto>> GetAllInvoicesAsync()
        {
            var invoices = await _repository.GetAllAsync();
            return invoices.Select(MapToDto);
        }

        public async Task<InvoiceDto> AddItemAsync(int invoiceId, AddItemDto itemDto)
        {
            var invoice = await _repository.GetByIdAsync(invoiceId);
            if (invoice == null)
            {
                throw new ArgumentException("Nota fiscal não encontrada");
            }

            if (invoice.Status != InvoiceStatus.Open)
            {
                throw new InvalidOperationException("Não é possível adicionar itens a uma nota fiscal que não está aberta");
            }

            var validation = await _inventoryService.ValidateProductAsync(itemDto.ProductId);
            
            if (!validation.Exists)
            {
                throw new InvalidOperationException($"Produto {itemDto.ProductId} não encontrado no estoque");
            }

            var item = new InvoiceItem
            {
                InvoiceId = invoiceId,
                ProductId = itemDto.ProductId,
                ProductName = validation.Name,
                Quantity = itemDto.Quantity,
                UnitPrice = itemDto.UnitPrice
            };

            invoice.Items.Add(item);
            await _repository.UpdateAsync(invoice);

            _logger.LogInformation("Item adicionado à nota fiscal {Numero}", invoice.Number);
            return MapToDto(invoice);
        }

        public async Task<InvoiceDto> StartProcessingAsync(int invoiceId)
        {
            var invoice = await _repository.GetByIdAsync(invoiceId);
            if (invoice == null)
            {
                throw new ArgumentException("Nota fiscal não encontrada");
            }

            if (invoice.Status != InvoiceStatus.Open)
            {
                throw new InvalidOperationException("Apenas notas fiscais abertas podem ser processadas");
            }

            if (!invoice.Items.Any())
            {
                throw new InvalidOperationException("Não é possível processar uma nota fiscal sem itens");
            }

            invoice.Status = InvoiceStatus.Processing;
            invoice.ProcessingDate = DateTime.UtcNow;
            await _repository.UpdateAsync(invoice);

            _logger.LogInformation("Processo de impressão iniciado para nota fiscal {Numero}", invoice.Number);

            var request = new ProcessStockReductionRequest
            {
                InvoiceId = invoiceId,
                Items = invoice.Items.Select(i => new StockReductionItem
                {
                    ProductId = i.ProductId,
                    Quantity = i.Quantity
                }).ToList()
            };

            var response = await _inventoryService.ProcessStockReductionAsync(request);
            return await ProcessInventoryResponseAsync(invoiceId, response);
        }

        public async Task<InvoiceDto> ProcessInventoryResponseAsync(int invoiceId, ProcessStockReductionResponse response)
        {
            var invoice = await _repository.GetByIdAsync(invoiceId);
            if (invoice == null)
            {
                throw new ArgumentException("Nota fiscal não encontrada");
            }

            if (response.Success)
            {
                invoice.Status = InvoiceStatus.Closed;
                invoice.ClosingDate = DateTime.UtcNow;
                invoice.FailureReason = null;
                invoice.ErrorType = null;
                
                _logger.LogInformation("Nota fiscal {Numero} fechada com sucesso", invoice.Number);
            }
            else
            {
                invoice.Status = InvoiceStatus.Failed;
                invoice.FailureReason = response.FailureReason;
                invoice.ErrorType = ErrorType.InsufficientStock;
                
                _logger.LogWarning("Falha ao processar nota fiscal {Numero}: {Motivo}", invoice.Number, response.FailureReason);
            }

            await _repository.UpdateAsync(invoice);
            return MapToDto(invoice);
        }

        private static InvoiceDto MapToDto(Invoice invoice)
        {
            return new InvoiceDto
            {
                Id = invoice.Id,
                Number = invoice.Number,
                Status = invoice.Status,
                CreationDate = invoice.CreationDate,
                ProcessingDate = invoice.ProcessingDate,
                ClosingDate = invoice.ClosingDate,
                FailureReason = invoice.FailureReason,
                ErrorType = invoice.ErrorType,
                Items = invoice.Items.Select(i => new InvoiceItemDto
                {
                    Id = i.Id,
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    TotalValue = i.TotalValue
                }).ToList()
            };
        }
    }
}
