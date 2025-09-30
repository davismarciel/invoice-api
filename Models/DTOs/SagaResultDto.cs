using System.Text.Json.Serialization;

namespace invoice-api.Models.DTOs;

public class SagaResultDto
{
    [JsonPropertyName("sagaId")]
    public string SagaId { get; set; }

    [JsonPropertyName("InvoiceId")]
    public int InvoiceId { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("completedAt")]
    public DateTime? CompletedAt { get; set; }

    [JsonPropertyName("errorMessage")]
    public string? ErrorMessage { get; set; }

    [JsonPropertyName("steps")]
    public List<SagaStepResultDto> Steps { get; set; } = new();
}