namespace ProductSystem.Application.Inventory.Exceptions;

public enum InventoryFailureCode
{
    InvalidRequest,
    ProductNotFound,
    ProductInactive,
    InsufficientStock,
    ReservationConflict,
    ReservationNotFound
}
