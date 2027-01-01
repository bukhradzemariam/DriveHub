
using DriveHub.Data;
using DriveHub.Domain.Entities;
using DriveHub.Domain.Enums;
using DriveHub.Helpers;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;

namespace DriveHub.Services;

internal class CustomerService
{
    private Customer GetActiveCurrentCustomer()
    {
        var currentCustomer = Auth.GetCurrentCustomer();

        if (currentCustomer == null)
            throw new UnauthorizedAccessException(
                "You must be logged in.");

        using var db = new Database();

        var customer = db.Customers.FirstOrDefault(c =>
            c.Id == currentCustomer.Id &&
            c.IsActive &&
            c.IsEmailVerified);

        if (customer == null)
            throw new UnauthorizedAccessException(
                "Your account is inactive, unverified or was not found.");

        return customer;
    }

    private bool CanAccessCustomer(
        Customer currentCustomer,
        Customer targetCustomer)
    {
        if (currentCustomer.Role == UserRole.MainAdmin)
            return true;

        if (currentCustomer.Role == UserRole.Admin)
        {
            return currentCustomer.BranchId != null &&
                   currentCustomer.BranchId == targetCustomer.BranchId;
        }

        return currentCustomer.Role == UserRole.User &&
               currentCustomer.Id == targetCustomer.Id;
    }

    public List<Customer> GetAllCustomers()
    {
        var currentCustomer = GetActiveCurrentCustomer();

        using var db = new Database();

        var query = db.Customers
            .AsNoTracking()
            .AsQueryable();

        if (currentCustomer.Role == UserRole.MainAdmin)
        {
        }
        else if (currentCustomer.Role == UserRole.Admin)
        {
            if (currentCustomer.BranchId == null)
                throw new UnauthorizedAccessException(
                    "Admin does not have an assigned branch.");

            query = query.Where(c =>
                c.BranchId == currentCustomer.BranchId);
        }
        else
        {
            throw new UnauthorizedAccessException(
                "You do not have permission to view all customers.");
        }

        return query
            .OrderBy(c => c.Id)
            .ToList();
    }

    public Customer? GetCustomerById(int id)
    {
        if (id <= 0)
            throw new ArgumentException(
                "Invalid customer ID.");

        var currentCustomer = GetActiveCurrentCustomer();

        using var db = new Database();

        var customer = db.Customers
            .AsNoTracking()
            .FirstOrDefault(c => c.Id == id);

        if (customer == null)
            return null;

        if (!CanAccessCustomer(currentCustomer, customer))
            throw new UnauthorizedAccessException(
                "You do not have permission to view this customer.");

        return customer;
    }

    public void UpdateCustomerProfile(
        int id,
        string fullName,
        string email)
    {
        if (id <= 0)
            throw new ArgumentException(
                "Invalid customer ID.");

        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException(
                "Full name is required.");

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException(
                "Email is required.");

        string normalizedName = fullName.Trim();
        string normalizedEmail = email.Trim().ToLowerInvariant();

        if (normalizedName.Length < 2 ||
            normalizedName.Length > 100)
        {
            throw new ArgumentException(
                "Full name must contain between 2 and 100 characters.");
        }

        try
        {
            var address = new MailAddress(normalizedEmail);

            if (address.Address != normalizedEmail)
                throw new ArgumentException(
                    "Invalid email address.");
        }
        catch (FormatException)
        {
            throw new ArgumentException(
                "Invalid email address.");
        }

        var currentCustomer = GetActiveCurrentCustomer();

        if (currentCustomer.Id != id)
            throw new UnauthorizedAccessException(
                "You can only update your own profile.");

        using var db = new Database();

        var customer = db.Customers.FirstOrDefault(c =>
            c.Id == id &&
            c.IsActive);

        if (customer == null)
            throw new InvalidOperationException(
                "Customer was not found.");

        bool emailExists = db.Customers.Any(c =>
            c.Email == normalizedEmail &&
            c.Id != id);

        if (emailExists)
            throw new InvalidOperationException(
                "Another customer already uses this email.");

        bool emailChanged =
            customer.Email != normalizedEmail;

        customer.UpdateProfile(
            normalizedName,
            normalizedEmail);

        db.SaveChanges();

        if (emailChanged)
        {
            Auth.Logout();
        }
    }


    public void DeleteCustomer(int id)
    {
        if (id <= 0)
            throw new ArgumentException(
                "Invalid customer ID.");

        var currentCustomer = GetActiveCurrentCustomer();

        if (currentCustomer.Role != UserRole.MainAdmin)
            throw new UnauthorizedAccessException(
                "Only MainAdmin can delete customers.");

        using var db = new Database();

        var customer = db.Customers
            .FirstOrDefault(c => c.Id == id);

        if (customer == null)
            throw new InvalidOperationException(
                "Customer was not found.");

        if (customer.Role != UserRole.User)
            throw new InvalidOperationException(
                "Admin and MainAdmin accounts cannot be deleted using this method.");

        bool hasReservations = db.Reservations
            .Any(r => r.CustomerId == id);

        bool hasFavorites = db.Favorites
            .Any(f => f.CustomerId == id);

        bool hasReviews = db.Reviews
            .Any(r => r.CustomerId == id);

        bool hasDriverProfile = db.DriverProfiles
            .Any(d => d.CustomerId == id);

        bool hasPayments = db.Payments
            .Any(p => p.Reservation.CustomerId == id);

        if (hasReservations ||
            hasFavorites ||
            hasReviews ||
            hasDriverProfile ||
            hasPayments)
        {
            throw new InvalidOperationException(
                "Customer has related records and cannot be deleted. Deactivate the account instead.");
        }

        db.Customers.Remove(customer);
        db.SaveChanges();
    }


    public void DeactivateCustomer(int customerId)
    {
        if (customerId <= 0)
            throw new ArgumentException("Invalid customer ID.");

        using var db = new Database();

        var currentCustomer = Auth.GetCurrentCustomer();

        if (currentCustomer == null ||
            currentCustomer.Role != UserRole.MainAdmin)
            throw new UnauthorizedAccessException(
                "Only MainAdmin can deactivate users.");

        var customer = db.Customers.FirstOrDefault(c =>
            c.Id == customerId && c.Role == UserRole.User);

        if (customer == null)
            throw new InvalidOperationException("User not found.");

        if (!customer.IsActive)
            throw new InvalidOperationException("User is already inactive.");


        customer.Deactivate();
        db.SaveChanges();

    }

    public void ActivateCustomer(int customerId)
    {
        if (customerId <= 0)
            throw new ArgumentException("Invalid customer ID.");

        using var db = new Database();

        var currentCustomer = Auth.GetCurrentCustomer();

        if (currentCustomer == null ||
            currentCustomer.Role != UserRole.MainAdmin)
            throw new UnauthorizedAccessException(
                "Only MainAdmin can activate users.");

        var customer = db.Customers.FirstOrDefault(c =>
            c.Id == customerId && c.Role == UserRole.User);

        if (customer == null)
            throw new InvalidOperationException("User not found.");

        if (customer.IsActive)
            throw new InvalidOperationException("User is already active.");

        customer.Activate();
        db.SaveChanges();

    }
    public void ChangePassword(
    int customerId,
    string currentPassword,
    string newPassword,
    string confirmPassword)
    {
        if (customerId <= 0)
            throw new ArgumentException("Invalid customer ID.");

        if (string.IsNullOrWhiteSpace(currentPassword))
            throw new ArgumentException("Current password is required.");

        if (string.IsNullOrWhiteSpace(newPassword))
            throw new ArgumentException("New password is required.");

        if (newPassword.Length < 8 ||
            !newPassword.Any(char.IsUpper) ||
            !newPassword.Any(char.IsLower) ||
            !newPassword.Any(char.IsDigit))
        {
            throw new ArgumentException(
                "Password must contain at least 8 characters, uppercase, lowercase and a number.");
        }

        if (System.Text.Encoding.UTF8.GetByteCount(newPassword) > 72)
            throw new ArgumentException("Password cannot exceed 72 UTF-8 bytes.");

        if (newPassword != confirmPassword)
            throw new ArgumentException("Passwords do not match.");

        var currentCustomer = GetActiveCurrentCustomer();

        if (currentCustomer.Id != customerId)
            throw new UnauthorizedAccessException(
                "You can only change your own password.");

        using var db = new Database();

        var customer = db.Customers.FirstOrDefault(c =>
            c.Id == customerId && c.IsActive);

        if (customer == null)
            throw new InvalidOperationException("Customer was not found.");

        if (!BCrypt.Net.BCrypt.Verify(
            currentPassword,
            customer.PasswordHash))
        {
            throw new InvalidOperationException("Current password is incorrect.");
        }

        string passwordHash =
            BCrypt.Net.BCrypt.HashPassword(newPassword);

        customer.ChangePassword(passwordHash);

        db.SaveChanges();
    }

}
