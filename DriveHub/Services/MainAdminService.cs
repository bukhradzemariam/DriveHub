
using DriveHub.Data;
using DriveHub.Domain.Entities;
using DriveHub.Domain.Enums;
using DriveHub.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Net.Mail;
using System.Text;

namespace DriveHub.Services;

internal class MainAdminService
{
    private const string MainAdminFullName = "DriveHub Main Admin";
    private const string MainAdminEmail = "admin@example.com";

    

    private static void ValidateFullName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Full name is required.");

        if (fullName.Trim().Length < 2 ||
            fullName.Trim().Length > 100)
        {
            throw new ArgumentException(
                "Full name must be between 2 and 100 characters.");
        }
    }

    private static string ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.");

        email = email.Trim().ToLowerInvariant();

        if (email.Length > 254)
            throw new ArgumentException(
                "Email cannot exceed 254 characters.");

        try
        {
            var mailAddress = new MailAddress(email);

            if (!string.Equals(
                mailAddress.Address,
                email,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Invalid email format.");
            }
        }
        catch (FormatException)
        {
            throw new ArgumentException("Invalid email format.");
        }

        return email;
    }

    private static void ValidatePassword(
        string password,
        string confirmPassword)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Password is required.");

        if (Encoding.UTF8.GetByteCount(password) > 72)
            throw new ArgumentException(
                "Password cannot exceed 72 UTF-8 bytes.");

        if (password.Length < 8 ||
            !password.Any(char.IsUpper) ||
            !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit))
        {
            throw new ArgumentException(
                "Password must contain at least 8 characters, including uppercase, lowercase and a digit.");
        }

        if (password != confirmPassword)
            throw new ArgumentException("Passwords do not match.");
    }


    private void EnsureMainAdmin(Database db)
    {
        var loggedInCustomer = Auth.GetCurrentCustomer();

        if (loggedInCustomer == null)
        {
            throw new UnauthorizedAccessException(
                "You must be logged in as MainAdmin.");
        }

        bool isMainAdmin = db.Customers.Any(c =>
            c.Id == loggedInCustomer.Id &&
            c.Role == UserRole.MainAdmin &&
            c.IsActive &&
            c.IsEmailVerified);

        if (!isMainAdmin)
        {
            throw new UnauthorizedAccessException(
                "Only an active and verified MainAdmin can perform this action.");
        }
    }


    public void EnsureInitialMainAdminExists()
    {
        using var db = new Database();

        bool mainAdminExists = db.Customers
            .Any(c => c.Role == UserRole.MainAdmin);

        if (mainAdminExists)
            return;

        ValidateFullName(MainAdminFullName);

        string email = ValidateEmail(MainAdminEmail);

        bool emailExists = db.Customers
            .Any(c => c.Email == email);

        if (emailExists)
        {
            throw new InvalidOperationException(
                "The configured MainAdmin email already belongs to another account.");
        }

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<MainAdminService>()
            .Build();

        string? mainAdminPassword =
            configuration["MainAdmin:Password"];

        if (string.IsNullOrWhiteSpace(mainAdminPassword))
        {
            throw new InvalidOperationException(
                "MainAdmin password is missing in User Secrets.");
        }

        ValidatePassword(
            mainAdminPassword,
            mainAdminPassword);

        string passwordHash =
            BCrypt.Net.BCrypt.HashPassword(mainAdminPassword);

        var mainAdmin = Customer.CreateMainAdmin(
            MainAdminFullName,
            email,
            passwordHash);

        db.Customers.Add(mainAdmin);
        db.SaveChanges();

        Console.WriteLine("Initial MainAdmin account created.");
    }


    public Customer CreateInitialMainAdmin(
        string fullName,
        string email,
        string password,
        string confirmPassword)
    {
        ValidateFullName(fullName);

        email = ValidateEmail(email);

        ValidatePassword(password, confirmPassword);

        using var db = new Database();

        bool mainAdminExists = db.Customers
            .Any(c => c.Role == UserRole.MainAdmin);

        if (mainAdminExists)
        {
            throw new InvalidOperationException(
                "A MainAdmin already exists.");
        }

        bool emailExists = db.Customers
            .Any(c => c.Email == email);

        if (emailExists)
        {
            throw new InvalidOperationException(
                "This email is already registered.");
        }

        string passwordHash =
            BCrypt.Net.BCrypt.HashPassword(password);

        var mainAdmin = Customer.CreateMainAdmin(
            fullName.Trim(),
            email,
            passwordHash);

        db.Customers.Add(mainAdmin);
        db.SaveChanges();

        return mainAdmin;
    }


    public Customer CreateAdmin(
        string fullName,
        string email,
        string password,
        string confirmPassword,
        int branchId)
    {
        ValidateFullName(fullName);

        email = ValidateEmail(email);

        ValidatePassword(password, confirmPassword);

        if (branchId <= 0)
            throw new ArgumentException("Invalid branch ID.");

        using var db = new Database();

        EnsureMainAdmin(db);

        bool emailExists = db.Customers
            .Any(c => c.Email == email);

        if (emailExists)
        {
            throw new InvalidOperationException(
                "This email is already registered.");
        }

        bool branchExists = db.Branches
            .Any(b => b.Id == branchId);

        if (!branchExists)
        {
            throw new InvalidOperationException(
                "Branch was not found.");
        }

        string passwordHash =
            BCrypt.Net.BCrypt.HashPassword(password);

        var admin = Customer.CreateAdmin(
            fullName.Trim(),
            email,
            passwordHash,
            branchId);

        db.Customers.Add(admin);
        db.SaveChanges();

        return admin;
    }


    public List<Customer> GetAllAdmins()
    {
        using var db = new Database();

        EnsureMainAdmin(db);

        return db.Customers
            .AsNoTracking()
            .Include(c => c.Branch)
            .Where(c => c.Role == UserRole.Admin)
            .OrderBy(c => c.FullName)
            .ToList();
    }


    public void DeactivateAdmin(int adminId)
    {
        if (adminId <= 0)
            throw new ArgumentException("Invalid admin ID.");

        using var db = new Database();

        EnsureMainAdmin(db);

        var admin = db.Customers.FirstOrDefault(
            c => c.Id == adminId &&
                 c.Role == UserRole.Admin);

        if (admin == null)
            throw new InvalidOperationException(
                "Admin was not found.");

        admin.Deactivate();
        db.SaveChanges();
    }

    

    public void ActivateAdmin(int adminId)
    {
        if (adminId <= 0)
            throw new ArgumentException("Invalid admin ID.");

        using var db = new Database();

        EnsureMainAdmin(db);

        var admin = db.Customers.FirstOrDefault(
            c => c.Id == adminId &&
                 c.Role == UserRole.Admin);

        if (admin == null)
            throw new InvalidOperationException(
                "Admin was not found.");

        admin.Activate();
        db.SaveChanges();
    }
}
