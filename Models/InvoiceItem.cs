using System.ComponentModel.DataAnnotations;

namespace invoice-api.Models
{
    public class InvoiceItem
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        public int InvoiceId { get; set; }
        
        [Required]
        public int ProductId { get; set; }
        
        [Required]
        public string ProductName { get; set; } = string.Empty;
        
        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "A quantidade deve ser maior que zero")]
        public decimal Quantity { get; set; }
        
        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "O preço deve ser maior que zero")]
        public decimal UnitPrice { get; set; }
        
        public decimal TotalValue => Quantity * UnitPrice;
        
        public virtual Invoice Invoice { get; set; } = null!;
    }
}
