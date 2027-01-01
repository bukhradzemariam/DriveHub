
using DriveHub.Data;
using DriveHub.Domain.Entities;
using DriveHub.Domain.Enums;
using DriveHub.Helpers;
using Microsoft.EntityFrameworkCore;

namespace DriveHub.Services;

public class BranchService
{

    private void EnsureMainAdmin(Database db)
    {
        var loggedInCustomer = Auth.GetCurrentCustomer();

        if (loggedInCustomer == null ||
            loggedInCustomer.Role != UserRole.MainAdmin)
        {
            throw new UnauthorizedAccessException(
                "Only MainAdmin can manage branches.");
        }

        var customer = db.Customers
            .AsNoTracking()
            .FirstOrDefault(c =>
                c.Id == loggedInCustomer.Id);

        if (customer == null ||
            customer.Role != UserRole.MainAdmin ||
            !customer.IsActive ||
            !customer.IsEmailVerified)
        {
            throw new UnauthorizedAccessException(
                "MainAdmin account is inactive or not verified.");
        }
    }


    public void CreateBranch(
        string name,
        string address,
        string city,
        string phone)
    {
        using var db = new Database();

        EnsureMainAdmin(db);

        var branch = Branch.Create(
            name,
            address,
            city,
            phone);

        string normalizedName = branch.Name;
        string normalizedCity = branch.City;

        bool alreadyExists = db.Branches.Any(b =>
            b.Name.ToLower() == normalizedName.ToLower() &&
            b.City.ToLower() == normalizedCity.ToLower());

        if (alreadyExists)
        {
            throw new InvalidOperationException(
                "A branch with this name already exists in this city.");
        }

        db.Branches.Add(branch);
        db.SaveChanges();
    }


    public List<Branch> GetAllBranches()
    {
        using var db = new Database();

        EnsureMainAdmin(db);

        return db.Branches
            .AsNoTracking()
            .Include(branch => branch.Cars)
            .OrderBy(branch => branch.Name)
            .ToList();
    }


    public Branch? GetBranchById(int id)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid branch ID.");

        using var db = new Database();

        EnsureMainAdmin(db);

        return db.Branches
            .AsNoTracking()
            .Include(branch => branch.Cars)
            .FirstOrDefault(branch => branch.Id == id);
    }

    

    public void UpdateBranch(
        int id,
        string name,
        string address,
        string city,
        string phone)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid branch ID.");

        using var db = new Database();

        EnsureMainAdmin(db);

        var branch = db.Branches
            .FirstOrDefault(branch => branch.Id == id);

        if (branch == null)
            throw new InvalidOperationException(
                "Branch not found.");

        var temporaryBranch = Branch.Create(
            name,
            address,
            city,
            phone);

        bool alreadyExists = db.Branches.Any(b =>
            b.Id != id &&
            b.Name.ToLower() == temporaryBranch.Name.ToLower() &&
            b.City.ToLower() == temporaryBranch.City.ToLower());

        if (alreadyExists)
        {
            throw new InvalidOperationException(
                "Another branch with this name already exists in this city.");
        }

        branch.UpdateDetails(
            name,
            address,
            city,
            phone);

        db.SaveChanges();
    }


    public void DeleteBranch(int id)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid branch ID.");

        using var db = new Database();

        EnsureMainAdmin(db);

        var branch = db.Branches
            .FirstOrDefault(branch => branch.Id == id);

        if (branch == null)
            throw new InvalidOperationException(
                "Branch not found.");

        bool hasCars = db.Cars.Any(car =>
            car.BranchId == id);

        if (hasCars)
        {
            throw new InvalidOperationException(
                "Branch has cars and cannot be deleted.");
        }

        bool hasCustomers = db.Customers.Any(customer =>
            customer.BranchId == id);

        if (hasCustomers)
        {
            throw new InvalidOperationException(
                "Branch has assigned customers or admins. Reassign them before deleting the branch.");
        }

        db.Branches.Remove(branch);
        db.SaveChanges();
    }
}
