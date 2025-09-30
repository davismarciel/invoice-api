namespace invoice-api.Models.DTOs;

public class SagaStepResultDto
{
    public string StepName { get; set; }
    public string Status { get; set; }
    public string? ErrorMessage { get; set; }
    public int RetryCount { get; set; }
}