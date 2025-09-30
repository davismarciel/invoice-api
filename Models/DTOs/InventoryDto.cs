namespace invoice-api.Models.DTOs
{
    public class ProductInventoryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Stock { get; set; }
        public bool Exists { get; set; }
    }

    public class ValidateProductRequest
    {
        public int ProductId { get; set; }
    }

    public class ValidateProductResponse
    {
        public bool Exists { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Stock { get; set; }
    }

    public class ProcessStockReductionRequest
    {
        public int InvoiceId { get; set; }
        public List<StockReductionItem> Items { get; set; } = new();
    }

    public class StockReductionItem
    {
        public int ProductId { get; set; }
        public decimal Quantity { get; set; }
    }

    public class ProcessStockReductionResponse
    {
        public bool Success { get; set; }
        public string? FailureReason { get; set; }
        public List<StockReductionResult> Results { get; set; } = new();
    }

    public class StockReductionResult
    {
        public int ProductId { get; set; }
        public bool Success { get; set; }
        public string? FailureReason { get; set; }
        public decimal CurrentStock { get; set; }
    }
}
