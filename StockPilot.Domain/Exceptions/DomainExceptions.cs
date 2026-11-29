namespace StockPilot.Domain.Exceptions;

/// <summary>Base for all domain exceptions. These map to 400 Bad Request.</summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
    public DomainException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>Thrown when a stock deduction would cause negative inventory.</summary>
public class InsufficientStockException : DomainException
{
    public int ProductId { get; }
    public int WarehouseId { get; }
    public decimal AvailableQuantity { get; }
    public decimal RequestedQuantity { get; }

    public InsufficientStockException(int productId, int warehouseId, decimal available, decimal requested)
        : base($"Insufficient stock for product {productId} in warehouse {warehouseId}. Available: {available}, Requested: {requested}")
    {
        ProductId = productId;
        WarehouseId = warehouseId;
        AvailableQuantity = available;
        RequestedQuantity = requested;
    }
}

/// <summary>Thrown when an operation is attempted that has already been processed (idempotency guard).</summary>
public class DuplicateOperationException : DomainException
{
    public DuplicateOperationException(string operation, string referenceId)
        : base($"Operation '{operation}' has already been processed for reference '{referenceId}'. Duplicate processing prevented.") { }
}

/// <summary>Thrown when a business rule is violated.</summary>
public class BusinessRuleViolationException : DomainException
{
    public BusinessRuleViolationException(string rule, string details)
        : base($"Business rule violated: {rule}. {details}") { }
}
