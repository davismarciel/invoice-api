using System.ComponentModel.DataAnnotations;
using invoice-api.Models;

namespace invoice-api.Models.DTOs
{
    public class InvoiceDto
    {
        public int Id { get; set; }
        public string Numero { get; set; } = string.Empty;
        public InvoiceStatus Status { get; set; }
        public DateTime CreationDate { get; set; }
        public DateTime? ProcessingDate { get; set; }
        public DateTime? ClosingDate { get; set; }
        public string? FailureReason { get; set; }
        public ErrorType? ErrorType { get; set; }
        public List<InvoiceItemDto> Items { get; set; } = new();
        public decimal TotalValue => Items.Sum(i => i.TotalValue);
    }

    public class InvoiceItemDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalValue { get; set; }
    }

    public class CreateInvoiceDto
    {
        public List<AddItemDto> Items { get; set; } = new();
    }

    public class AddItemDto
    {
        [Required]
        public int ProductId { get; set; }
        
        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "A quantidade deve ser maior que zero")]
        public decimal Quantity { get; set; }
        
        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "O preço deve ser maior que zero")]
        public decimal UnitPrice { get; set; }
    }
}
