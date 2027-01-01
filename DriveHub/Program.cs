
using DriveHub.Services;
using DriveHub.UI;

var mainAdminService = new MainAdminService();

mainAdminService.EnsureInitialMainAdminExists();

var mainMenu = new MainMenu();
mainMenu.Show();
