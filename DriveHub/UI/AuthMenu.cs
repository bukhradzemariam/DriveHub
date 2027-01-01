
using DriveHub.Services;
using DriveHub.Common.Helpers;

namespace DriveHub.UI;

internal class AuthMenu
{
    private readonly AuthService _authService = new();


    public void Register()
    {
        Console.Clear();
        Console.WriteLine("===== REGISTRATION =====");

        try
        {
            string fullName = ConsoleHelpers
                .GetData("Full name")
                .Trim();

            string email = NormalizeEmail(
                ConsoleHelpers.GetData("Email"));

            string password =
                ConsoleHelpers.GetData("Password");

            string confirmPassword =
                ConsoleHelpers.GetData("Confirm password");

            var customer = _authService.Register(
                fullName,
                email,
                password,
                confirmPassword);

            ConsoleHelpers.ShowSuccess(
                $"Registration successful!\n" +
                $"Verification code sent to: {customer.Email}");

            VerifyEmailForCustomer(customer.Email);
        }
        catch (Exception ex)
        {
            ConsoleHelpers.ShowError(ex.Message);
            ConsoleHelpers.Pause();
        }
    }


    private void VerifyEmailForCustomer(string email)
    {
        email = NormalizeEmail(email);

        while (true)
        {
            Console.Clear();

            Console.WriteLine("===== EMAIL VERIFICATION =====");
            Console.WriteLine($"Email: {email}");
            Console.WriteLine();

            Console.WriteLine("1. Enter verification code");
            Console.WriteLine("2. Resend verification code");
            Console.WriteLine("0. Back");

            try
            {
                string choice =
                    ConsoleHelpers.GetData("Choose");

                switch (choice)
                {
                    case "1":
                        {
                            string code = ConsoleHelpers
                                .GetData("Verification code")
                                .Trim();

                            _authService.VerifyEmailCode(
                                email,
                                code);

                            ConsoleHelpers.ShowSuccess(
                                "Email verified successfully! You can now log in.");

                            ConsoleHelpers.Pause();

                            return;
                        }

                    case "2":
                        {
                            _authService.ResendVerificationCode(email);

                            ConsoleHelpers.ShowSuccess(
                                "A new verification code has been sent.");

                            break;
                        }

                    case "0":
                        return;

                    default:
                        ConsoleHelpers.ShowError(
                            "Invalid choice.");

                        break;
                }
            }
            catch (Exception ex)
            {
                ConsoleHelpers.ShowError(ex.Message);
            }

            ConsoleHelpers.Pause();
        }
    }


    public void VerifyEmail()
    {
        Console.Clear();

        Console.WriteLine("===== EMAIL VERIFICATION =====");

        try
        {
            string email = NormalizeEmail(
                ConsoleHelpers.GetData("Email"));

            VerifyEmailForCustomer(email);
        }
        catch (Exception ex)
        {
            ConsoleHelpers.ShowError(ex.Message);
            ConsoleHelpers.Pause();
        }
    }

    

    public void Login()
    {
        Console.Clear();

        Console.WriteLine("===== LOGIN =====");

        try
        {
            string email = NormalizeEmail(
                ConsoleHelpers.GetData("Email"));

            string password =
                ConsoleHelpers.GetData("Password");

            var customer = _authService.Login(
                email,
                password);

            ConsoleHelpers.ShowSuccess(
                $"Welcome, {customer.FullName}!\n" +
                $"Role: {customer.Role}\n" +
                "Login successful!");

            ConsoleHelpers.Pause();
        }
        catch (Exception ex)
        {
            ConsoleHelpers.ShowError(ex.Message);
            ConsoleHelpers.Pause();
        }
    }


    private static string NormalizeEmail(string email)
    {
        return email?.Trim().ToLowerInvariant() ?? "";
    }
}
