namespace ProductSystem.Application.Inventory.Exceptions;

public sealed class InventoryException(InventoryFailureCode failureCode)
    : Exception(failureCode.ToString())
{
    public InventoryFailureCode FailureCode { get; } = failureCode;
}
