using Microsoft.AspNetCore.Mvc;
using invoice-api.Models.DTOs;
using invoice-api.Services;

namespace invoice-api.Controllers
{
    [ApiController]
    [Route("api/invoice")]
    public class InvoiceController : ControllerBase
    {
        private readonly IInvoiceService _invoiceService;
        private readonly ILogger<InvoiceController> _logger;

        public InvoiceController(IInvoiceService invoiceService, ILogger<InvoiceController> logger)
        {
            _invoiceService = invoiceService;
            _logger = logger;
        }

        [HttpPost]
        public async Task<ActionResult<InvoiceDto>> CreateInvoice([FromBody] CreateInvoiceDto dto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var invoice = await _invoiceService.CreateInvoiceAsync(dto);
                return CreatedAtAction(nameof(GetInvoice), new { id = invoice.Id }, invoice);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Erro de validação ao criar nota fiscal");
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro interno ao criar nota fiscal");
                return StatusCode(500, new { message = "Erro interno do servidor" });
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<InvoiceDto>> GetInvoice(int id)
        {
            try
            {
                var invoice = await _invoiceService.GetInvoiceAsync(id);
                if (invoice == null)
                {
                    return NotFound(new { message = "Nota fiscal não encontrada" });
                }

                return Ok(invoice);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao obter nota fiscal {Id}", id);
                return StatusCode(500, new { message = "Erro interno do servidor" });
            }
        }

        [HttpGet("number/{numero}")]
        public async Task<ActionResult<InvoiceDto>> GetInvoiceByNumber(string numero)
        {
            try
            {
                var invoice = await _invoiceService.GetInvoiceByNumberAsync(numero);
                if (invoice == null)
                {
                    return NotFound(new { message = "Nota fiscal não encontrada" });
                }

                return Ok(invoice);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao obter nota fiscal {Numero}", numero);
                return StatusCode(500, new { message = "Erro interno do servidor" });
            }
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<InvoiceDto>>> GetAllInvoices()
        {
            try
            {
                var invoices = await _invoiceService.GetAllInvoicesAsync();
                return Ok(invoices);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao obter todas as notas fiscais");
                return StatusCode(500, new { message = "Erro interno do servidor" });
            }
        }

        [HttpPost("{id}/items")]
        public async Task<ActionResult<InvoiceDto>> AddItem(int id, [FromBody] AddItemDto itemDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var invoice = await _invoiceService.AddItemAsync(id, itemDto);
                return Ok(invoice);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Nota fiscal não encontrada: {Id}", id);
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Erro de validação ao adicionar item à nota fiscal {Id}", id);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro interno ao adicionar item à nota fiscal {Id}", id);
                return StatusCode(500, new { message = "Erro interno do servidor" });
            }
        }

        [HttpPost("{id}/process")]
        public async Task<ActionResult<InvoiceDto>> StartProcessing(int id)
        {
            try
            {
                var invoice = await _invoiceService.StartProcessingAsync(id);
                return Ok(invoice);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Nota fiscal não encontrada: {Id}", id);
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Erro de validação ao processar nota fiscal {Id}", id);
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro interno ao processar nota fiscal {Id}", id);
                return StatusCode(500, new { message = "Erro interno do servidor" });
            }
        }
    }
}
