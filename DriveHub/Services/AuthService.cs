
using System.Collections.Concurrent;
using System.Text;
using System.Net.Mail;
using DriveHub.Data;
using DriveHub.Domain.Entities;
using DriveHub.Helpers;

namespace DriveHub.Services;

internal class AuthService
{
    private readonly SmtpService _smtpService = new();

    private static readonly TimeSpan VerificationCodeLifetime =
        TimeSpan.FromMinutes(5);

    private static readonly TimeSpan ResendCooldown =
        TimeSpan.FromSeconds(60);

    private const int MaxVerificationAttempts = 5;

    private sealed record VerificationCodeInfo(
        string Code,
        DateTime ExpiresAt,
        DateTime SentAt,
        int Attempts);

    private static readonly ConcurrentDictionary<
        string, VerificationCodeInfo> VerificationCodes = new();

    private static readonly ConcurrentDictionary<
        string, object> EmailLocks = new();


    public Customer Register(
        string fullName,
        string email,
        string password,
        string confirmPassword)
    {
        fullName = fullName?.Trim() ?? "";
        email = NormalizeEmail(email);

        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Full name is required.");

        if (fullName.Length < 2 || fullName.Length > 100)
            throw new ArgumentException(
                "Full name must contain between 2 and 100 characters.");

        ValidateEmail(email);
        ValidatePassword(password);

        if (password != confirmPassword)
            throw new ArgumentException("Passwords do not match.");

        using var db = new Database();

        bool emailExists = db.Customers.Any(c =>
            c.Email == email);

        if (emailExists)
            throw new InvalidOperationException(
                "This email is already registered.");

        string passwordHash =
            BCrypt.Net.BCrypt.HashPassword(password);

        var customer = Customer.Create(
            fullName,
            email,
            passwordHash);

        db.Customers.Add(customer);
        db.SaveChanges();

        try
        {
            SendNewVerificationCode(email);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Account created, but verification email could not be sent. " +
                "Use Resend verification code.",
                ex);
        }

        return customer;
    }


    private static void ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.");

        if (email.Length > 254)
            throw new ArgumentException(
                "Email cannot exceed 254 characters.");

        if (!MailAddress.TryCreate(email, out var address) ||
            !string.Equals(
                address.Address,
                email,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Invalid email address.");
        }
    }


    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException("Password is required.");

        if (Encoding.UTF8.GetByteCount(password) > 72)
            throw new ArgumentException(
                "Password cannot exceed 72 UTF-8 bytes.");

        if (password.Length < 8)
            throw new ArgumentException(
                "Password must contain at least 8 characters.");

        if (!password.Any(char.IsUpper))
            throw new ArgumentException(
                "Password must contain at least one uppercase letter.");

        if (!password.Any(char.IsLower))
            throw new ArgumentException(
                "Password must contain at least one lowercase letter.");

        if (!password.Any(char.IsDigit))
            throw new ArgumentException(
                "Password must contain at least one number.");
    }


    private static string NormalizeEmail(string? email)
    {
        return email?.Trim().ToLowerInvariant() ?? "";
    }


    private void SendNewVerificationCode(string email)
    {
        email = NormalizeEmail(email);
        ValidateEmail(email);

        object emailLock = EmailLocks.GetOrAdd(
            email,
            _ => new object());

        lock (emailLock)
        {
            if (VerificationCodes.TryGetValue(
                email, out var oldCode))
            {
                if (DateTime.UtcNow - oldCode.SentAt <
                    ResendCooldown)
                {
                    throw new InvalidOperationException(
                        "Please wait before requesting another verification code.");
                }
            }

            string code =
                _smtpService.SendVerificationCode(email);

            var codeInfo = new VerificationCodeInfo(
                code,
                DateTime.UtcNow.Add(VerificationCodeLifetime),
                DateTime.UtcNow,
                0);

            VerificationCodes[email] = codeInfo;
        }
    }


    public void ResendVerificationCode(string email)
    {
        email = NormalizeEmail(email);

        ValidateEmail(email);

        using var db = new Database();

        var customer = db.Customers.FirstOrDefault(c =>
            c.Email == email);

        if (customer == null)
            throw new InvalidOperationException(
                "Customer was not found.");

        if (!customer.IsActive)
            throw new InvalidOperationException(
                "This account is inactive.");

        if (customer.IsEmailVerified)
            throw new InvalidOperationException(
                "This email is already verified.");

        SendNewVerificationCode(email);
    }


    public void VerifyEmailCode(string email, string code)
    {
        email = NormalizeEmail(email);
        code = code?.Trim() ?? "";

        ValidateEmail(email);

        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException(
                "Verification code is required.");

        if (code.Length != 6 || !code.All(char.IsDigit))
            throw new ArgumentException(
                "Verification code must contain 6 digits.");

        object emailLock = EmailLocks.GetOrAdd(
            email,
            _ => new object());

        lock (emailLock)
        {
            using var db = new Database();

            var customer = db.Customers.FirstOrDefault(c =>
                c.Email == email);

            if (customer == null)
                throw new InvalidOperationException(
                    "Customer was not found.");

            if (!customer.IsActive)
                throw new InvalidOperationException(
                    "This account is inactive.");

            if (customer.IsEmailVerified)
                throw new InvalidOperationException(
                    "This email is already verified.");

            if (!VerificationCodes.TryGetValue(
                email, out var savedCode))
            {
                throw new InvalidOperationException(
                    "No active verification code. Request a new code.");
            }

            if (DateTime.UtcNow >= savedCode.ExpiresAt)
            {
                VerificationCodes.TryRemove(email, out _);

                throw new InvalidOperationException(
                    "Verification code has expired. Request a new code.");
            }

            if (savedCode.Attempts >= MaxVerificationAttempts)
            {
                VerificationCodes.TryRemove(email, out _);

                throw new InvalidOperationException(
                    "Too many incorrect attempts. Request a new code.");
            }

            if (savedCode.Code != code)
            {
                var updatedCode = savedCode with
                {
                    Attempts = savedCode.Attempts + 1
                };

                if (updatedCode.Attempts >= MaxVerificationAttempts)
                {
                    VerificationCodes.TryRemove(email, out _);

                    throw new InvalidOperationException(
                        "Too many incorrect attempts. Request a new code.");
                }

                VerificationCodes[email] = updatedCode;

                throw new InvalidOperationException(
                    "Invalid verification code.");
            }

            customer.VerifyEmail();

            db.SaveChanges();

            VerificationCodes.TryRemove(email, out _);
        }
    }


    public Customer Login(string email, string password)
    {
        email = NormalizeEmail(email);

        ValidateEmail(email);

        if (string.IsNullOrWhiteSpace(password))
            throw new ArgumentException(
                "Password is required.");

        using var db = new Database();

        var customer = db.Customers.FirstOrDefault(c =>
            c.Email == email);

        if (customer == null ||
            !BCrypt.Net.BCrypt.Verify(
                password,
                customer.PasswordHash))
        {
            throw new InvalidOperationException(
                "Invalid email or password.");
        }

        if (!customer.IsActive)
            throw new InvalidOperationException(
                "This account is inactive.");

        if (!customer.IsEmailVerified)
            throw new InvalidOperationException(
                "Please verify your email first.");

        Auth.Login(customer);

        return customer;
    }


    public void Logout()
    {
        Auth.Logout();
    }
}
