namespace CustomerService.Application.Customers.Exceptions;

public sealed class DuplicateCustomerEmailException : Exception
{
    public DuplicateCustomerEmailException(Exception? innerException = null)
        : base("A customer with this email address already exists.", innerException)
    {
    }
}
