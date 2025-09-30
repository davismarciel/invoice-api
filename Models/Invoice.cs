using System.ComponentModel.DataAnnotations;

namespace invoice-api.Models
{
    public class Invoice
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        public string Numero { get; set; } = string.Empty;
        
        [Required]
        public InvoiceStatus Status { get; set; } = InvoiceStatus.Open;
        
        public DateTime CreationDate { get; set; } = DateTime.UtcNow;
        
        public DateTime? ProcessingDate { get; set; }
        
        public DateTime? ClosingDate { get; set; }
        
        public string? FailureReason { get; set; }
        
        public ErrorType? ErrorType { get; set; }
        
        public virtual ICollection<InvoiceItem> Items { get; set; } = new List<InvoiceItem>();
    }
}
