
using DriveHub.Common.Helpers;
using DriveHub.Domain.Enums;
using System.Net.Mail;

namespace DriveHub.Domain.Entities;

public class Customer : BaseEntity
{
    public string FullName { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    public bool IsEmailVerified { get; private set; }

    public bool IsActive { get; private set; }

    public int? BranchId { get; private set; }

    public Branch? Branch { get; private set; }

    public ICollection<Reservation> Reservations { get; private set; }
        = new List<Reservation>();

    public DriverProfile? DriverProfile { get; private set; }

    private Customer() { }

    private Customer(
        string fullName,
        string email,
        string passwordHash)
    {
        FullName = fullName.Trim();
        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash.Trim();

        Role = UserRole.User;
        IsEmailVerified = false;
        IsActive = true;
    }


    private static void ValidateFullName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName) ||
            fullName.Trim().Length < 2 ||
            fullName.Trim().Length > 100)
        {
            throw new ArgumentException(
                "Full name must contain between 2 and 100 characters.");
        }
    }

    private static void ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            email.Trim().Length > 254 ||
            !MailAddress.TryCreate(email.Trim(), out var mailAddress) ||
            mailAddress.Address != email.Trim())
        {
            throw new ArgumentException("Email is invalid.");
        }
    }

    private static void ValidatePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash) ||
            passwordHash.Trim().Length > 255)
        {
            throw new ArgumentException(
                "Password hash is invalid.");
        }
    }


    public static Customer Create(
        string fullName,
        string email,
        string passwordHash)
    {
        ValidateFullName(fullName);
        ValidateEmail(email);
        ValidatePasswordHash(passwordHash);

        return new Customer(
            fullName,
            email,
            passwordHash);
    }


    public void UpdateFullName(string newFullName)
    {
        ValidateFullName(newFullName);

        FullName = newFullName.Trim();

        MarkAsUpdated();
    }


    public void ChangePassword(string newPasswordHash)
    {
        ValidatePasswordHash(newPasswordHash);

        PasswordHash = newPasswordHash.Trim();

        MarkAsUpdated();
    }


    public void UpdateProfile(string fullName, string email)
    {
        ValidateFullName(fullName);
        ValidateEmail(email);

        string normalizedEmail =
            email.Trim().ToLowerInvariant();

        FullName = fullName.Trim();

        if (Email != normalizedEmail)
        {
            Email = normalizedEmail;
            IsEmailVerified = false;
        }

        MarkAsUpdated();
    }


    public void VerifyEmail()
    {
        if (!IsActive)
            throw new InvalidOperationException(
                "Inactive customer cannot verify email.");

        if (IsEmailVerified)
            return;

        IsEmailVerified = true;

        MarkAsUpdated();
    }


    public void Deactivate()
    {
        if (!IsActive)
            return;

        IsActive = false;

        MarkAsUpdated();
    }


    public void Activate()
    {
        if (IsActive)
            return;

        IsActive = true;

        MarkAsUpdated();
    }

    

    public static Customer CreateMainAdmin(
        string fullName,
        string email,
        string passwordHash)
    {
        var customer = Create(
            fullName,
            email,
            passwordHash);

        customer.Role = UserRole.MainAdmin;
        customer.IsEmailVerified = true;

        return customer;
    }


    public static Customer CreateAdmin(
        string fullName,
        string email,
        string passwordHash,
        int branchId)
    {
        if (branchId <= 0)
            throw new ArgumentException(
                "Invalid branch ID.");

        var customer = Create(
            fullName,
            email,
            passwordHash);

        customer.Role = UserRole.Admin;
        customer.IsEmailVerified = true;
        customer.BranchId = branchId;

        return customer;
    }


}
