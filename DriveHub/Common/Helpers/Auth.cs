
using DriveHub.Domain.Entities;
using DriveHub.Domain.Enums;

namespace DriveHub.Helpers;

internal static class Auth
{
    private static Customer? _loggedInCustomer;

    public static Customer? Get()
    {
        return _loggedInCustomer;
    }

    public static int? GetCurrentCustomerId()
    {
        return _loggedInCustomer?.Id;
    }

    public static Customer? GetCurrentCustomer()
    {
        return _loggedInCustomer;
    }

    public static void Login(Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);

        if (!customer.IsActive)
            throw new InvalidOperationException(
                "Inactive customers cannot log in.");

        if (!customer.IsEmailVerified)
            throw new InvalidOperationException(
                "Email verification is required.");

        _loggedInCustomer = customer;
    }

    public static void Logout()
    {
        _loggedInCustomer = null;
    }

    public static bool IsLoggedIn()
    {
        return _loggedInCustomer?.IsActive == true
            && _loggedInCustomer.IsEmailVerified;
    }

    public static bool IsActive()
    {
        return _loggedInCustomer?.IsActive == true;
    }

    public static bool IsAdmin()
    {
        return _loggedInCustomer?.Role == UserRole.Admin
            || _loggedInCustomer?.Role == UserRole.MainAdmin;
    }

    public static bool IsMainAdmin()
    {
        return _loggedInCustomer?.Role == UserRole.MainAdmin;
    }

    public static bool IsUser()
    {
        return _loggedInCustomer?.Role == UserRole.User;
    }

    public static bool HasRole(UserRole role)
    {
        return _loggedInCustomer?.Role == role;
    }
}
