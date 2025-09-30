namespace invoice-api.Models
{
    public enum InvoiceStatus
    {
        Open = 1,
        Processing = 2,
        Closed = 3,
        Failed = 4
    }

    public enum ErrorType
    {
        ProductNotFound = 1,
        InsufficientStock = 2,
        ServiceUnavailable = 3,
        CommunicationError = 4,
        InternalError = 5
    }
}
