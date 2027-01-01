
using DriveHub.Services;
using DriveHub.Helpers;
using DriveHub.Domain.Enums;
using DriveHub.Common.Helpers;

namespace DriveHub.UI;

internal class MainMenu
{
    private readonly AuthMenu _authMenu = new();
    private readonly CustomerUI _customerUI = new();
    private readonly AdminUi _adminUI = new();
    private readonly MainAdminUI _mainAdminUI = new();

    public void Show()
    {
        while (true)
        {
            Console.Clear();

            Console.WriteLine("================================");
            Console.WriteLine("          DRIVEHUB");
            Console.WriteLine("================================");
            Console.WriteLine("1. Register");
            Console.WriteLine("2. Verify email");
            Console.WriteLine("3. Login");
            Console.WriteLine("0. Exit");
            Console.WriteLine("================================");

            try
            {
                string choice = ConsoleHelpers.GetData("Choose");

                switch (choice)
                {
                    case "1":
                        _authMenu.Register();
                        break;

                    case "2":
                        _authMenu.VerifyEmail();
                        break;

                    case "3":
                        _authMenu.Login();

                        if (Auth.IsLoggedIn())
                        {
                            OpenRoleMenu();
                        }

                        break;

                    case "0":
                        Console.WriteLine("Goodbye!");
                        return;

                    default:
                        ConsoleHelpers.ShowError("Invalid choice.");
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

    private void OpenRoleMenu()
    {
        var customer = Auth.GetCurrentCustomer();

        if (customer == null)
            return;

        switch (customer.Role)
        {
            case UserRole.MainAdmin:
                _mainAdminUI.Show();
                break;

            case UserRole.Admin:
                _adminUI.Show();
                break;

            case UserRole.User:
                _customerUI.Show();
                break;

            default:
                ConsoleHelpers.ShowError("Unknown user role.");
                break;
        }
    }
}
