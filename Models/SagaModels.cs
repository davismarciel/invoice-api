using System.ComponentModel.DataAnnotations;

namespace invoice-api.Models
{
    public class SagaStep
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        public int InvoiceId { get; set; }
        
        [Required]
        public string StepName { get; set; } = string.Empty;
        
        [Required]
        public SagaStepStatus Status { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime? CompletedAt { get; set; }
        
        public string? ErrorMessage { get; set; }
        
        public int RetryCount { get; set; } = 0;
        
        public DateTime? NextRetryAt { get; set; }
        
        public string? Data { get; set; }
        
        public virtual Invoice Invoice { get; set; } = null!;
    }

    public enum SagaStepStatus
    {
        Pending = 1,
        InProgress = 2,
        Completed = 3,
        Failed = 4,
        Compensated = 5
    }

    public class SagaOrchestrator
    {
        public int InvoiceId { get; set; }
        public List<SagaStepDefinition> Steps { get; set; } = new();
        public SagaStatus Status { get; set; } = SagaStatus.Pending;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedAt { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class SagaStepDefinition
    {
        public string Name { get; set; } = string.Empty;
        public Func<Task<bool>> Action { get; set; } = null!;
        public Func<Task>? Compensation { get; set; }
        public int MaxRetries { get; set; } = 3;
        public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(5);
    }

    public enum SagaStatus
    {
        Pending = 1,
        InProgress = 2,
        Completed = 3,
        Failed = 4,
        Compensating = 5,
        Compensated = 6
    }
}
