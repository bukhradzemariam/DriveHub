
using DriveHub.Services;
using DriveHub.Common.Helpers;
using DriveHub.Domain.Entities;

namespace DriveHub.UI;

internal class BranchUI
{
    private readonly BranchService _branchService = new();

    public void Show()
    {
        while (true)
        {
            Console.Clear();

            Console.WriteLine("================================");
            Console.WriteLine("       BRANCH MANAGEMENT");
            Console.WriteLine("================================");
            Console.WriteLine("1. View all branches");
            Console.WriteLine("2. Get branch by ID");
            Console.WriteLine("3. Add branch");
            Console.WriteLine("4. Update branch");
            Console.WriteLine("5. Delete branch");
            Console.WriteLine("0. Back");
            Console.WriteLine("================================");

            string choice = ConsoleHelpers.GetData("Choose");

            try
            {
                switch (choice)
                {
                    case "1":
                        GetAllBranches();
                        break;

                    case "2":
                        GetBranchById();
                        break;

                    case "3":
                        CreateBranch();
                        break;

                    case "4":
                        UpdateBranch();
                        break;

                    case "5":
                        DeleteBranch();
                        break;

                    case "0":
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

    private void GetAllBranches()
    {
        Console.Clear();

        Console.WriteLine("===== ALL BRANCHES =====");

        var branches = _branchService.GetAllBranches();

        if (branches.Count == 0)
        {
            Console.WriteLine("No branches found.");
            return;
        }

        foreach (var branch in branches)
        {
            DisplayBranch(branch);
        }
    }

    private void GetBranchById()
    {
        Console.Clear();

        Console.WriteLine("===== GET BRANCH BY ID =====");

        int id = ConsoleHelpers.GetInt("Branch ID");

        var branch = _branchService.GetBranchById(id);

        if (branch == null)
        {
            ConsoleHelpers.ShowError("Branch not found.");
            return;
        }

        DisplayBranch(branch);
    }

    private void CreateBranch()
    {
        Console.Clear();

        Console.WriteLine("===== ADD BRANCH =====");

        string name = ConsoleHelpers.GetData("Branch name");
        string address = ConsoleHelpers.GetData("Address");
        string city = ConsoleHelpers.GetData("City");
        string phone = ConsoleHelpers.GetData("Phone");

        _branchService.CreateBranch(
            name,
            address,
            city,
            phone);

        ConsoleHelpers.ShowSuccess(
            "Branch created successfully.");
    }

    private void UpdateBranch()
    {
        Console.Clear();

        Console.WriteLine("===== UPDATE BRANCH =====");

        int id = ConsoleHelpers.GetInt("Branch ID");

        var branch = _branchService.GetBranchById(id);

        if (branch == null)
        {
            ConsoleHelpers.ShowError("Branch not found.");
            return;
        }

        Console.WriteLine("\nCurrent branch information:");
        DisplayBranch(branch);

        Console.WriteLine("\nEnter new information:");

        string name = ConsoleHelpers.GetData("New name");
        string address = ConsoleHelpers.GetData("New address");
        string city = ConsoleHelpers.GetData("New city");
        string phone = ConsoleHelpers.GetData("New phone");

        _branchService.UpdateBranch(
            id,
            name,
            address,
            city,
            phone);

        ConsoleHelpers.ShowSuccess(
            "Branch updated successfully.");
    }

    private void DeleteBranch()
    {
        Console.Clear();

        Console.WriteLine("===== DELETE BRANCH =====");

        int id = ConsoleHelpers.GetInt("Branch ID");

        var branch = _branchService.GetBranchById(id);

        if (branch == null)
        {
            ConsoleHelpers.ShowError("Branch not found.");
            return;
        }

        DisplayBranch(branch);

        string confirmation = ConsoleHelpers.GetData(
            "Type YES to confirm deletion");

        if (!confirmation.Equals(
            "YES",
            StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Deletion cancelled.");
            return;
        }

        _branchService.DeleteBranch(id);

        ConsoleHelpers.ShowSuccess(
            "Branch deleted successfully.");
    }

    private static void DisplayBranch(Branch branch)
    {
        Console.WriteLine("\n--------------------------------");
        Console.WriteLine($"ID: {branch.Id}");
        Console.WriteLine($"Name: {branch.Name}");
        Console.WriteLine($"Address: {branch.Address}");
        Console.WriteLine($"City: {branch.City}");
        Console.WriteLine($"Phone: {branch.Phone}");
        Console.WriteLine("--------------------------------");
    }
}
