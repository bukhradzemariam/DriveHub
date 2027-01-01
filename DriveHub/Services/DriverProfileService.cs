
using DriveHub.Data;
using DriveHub.Domain.Entities;
using DriveHub.Domain.Enums;
using DriveHub.Helpers;
using Microsoft.EntityFrameworkCore;

namespace DriveHub.Services;

internal class DriverProfileService
{

    private Customer GetCurrentCustomerFromDatabase()
    {
        var currentCustomer = Auth.GetCurrentCustomer();

        if (currentCustomer == null)
            throw new UnauthorizedAccessException(
                "You must be logged in.");

        using var db = new Database();

        var customer = db.Customers
            .AsNoTracking()
            .FirstOrDefault(c =>
                c.Id == currentCustomer.Id &&
                c.IsActive);

        if (customer == null)
            throw new UnauthorizedAccessException(
                "Your account is inactive or was not found.");

        return customer;
    }

    

    private void ValidateCurrentUser(int customerId)
    {
        if (customerId <= 0)
            throw new ArgumentException("Invalid customer ID.");

        var currentCustomer = GetCurrentCustomerFromDatabase();

        if (currentCustomer.Role != UserRole.User ||
            currentCustomer.Id != customerId)
        {
            throw new UnauthorizedAccessException(
                "You can only manage your own driver profile.");
        }

        if (!currentCustomer.IsEmailVerified)
            throw new UnauthorizedAccessException(
                "Email verification is required.");
    }


    private int? GetAdminBranchId()
    {
        var customer = GetCurrentCustomerFromDatabase();

        if (customer.Role == UserRole.MainAdmin)
            return null;

        if (customer.Role != UserRole.Admin)
            throw new UnauthorizedAccessException(
                "Only admins can access driver profiles.");

        if (customer.BranchId == null)
            throw new UnauthorizedAccessException(
                "Admin does not have an assigned branch.");

        return customer.BranchId;
    }


    private IQueryable<DriverProfile> GetAccessibleProfiles(
        Database db,
        int? branchId)
    {
        var query = db.DriverProfiles
            .Include(profile => profile.Customer)
            .AsQueryable();

        if (branchId.HasValue)
        {
            query = query.Where(profile =>
                profile.Customer.Reservations.Any(reservation =>
                    reservation.Car.BranchId == branchId.Value));
        }

        return query;
    }

    

    public void CreateDriverProfile(
        int customerId,
        string licenseNumber,
        DateTime licenseIssuedAt)
    {
        ValidateCurrentUser(customerId);

        using var db = new Database();

        bool profileExists = db.DriverProfiles
            .Any(profile => profile.CustomerId == customerId);

        if (profileExists)
            throw new InvalidOperationException(
                "This customer already has a driver profile.");

        string normalizedLicense = licenseNumber?.Trim()
            ?? string.Empty;

        bool licenseExists = db.DriverProfiles.Any(profile =>
            profile.LicenseNumber.ToLower() ==
            normalizedLicense.ToLower());

        if (licenseExists)
            throw new InvalidOperationException(
                "This license number is already registered.");

        var profile = DriverProfile.Create(
            customerId,
            normalizedLicense,
            licenseIssuedAt);

        db.DriverProfiles.Add(profile);
        db.SaveChanges();
    }


    public List<DriverProfile> GetAllDriverProfiles()
    {
        int? branchId = GetAdminBranchId();

        using var db = new Database();

        return GetAccessibleProfiles(db, branchId)
            .AsNoTracking()
            .OrderBy(profile => profile.Id)
            .ToList();
    }


    public DriverProfile? GetDriverProfileById(int id)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid profile ID.");

        int? branchId = GetAdminBranchId();

        using var db = new Database();

        return GetAccessibleProfiles(db, branchId)
            .AsNoTracking()
            .FirstOrDefault(profile => profile.Id == id);
    }


    public DriverProfile? GetDriverProfileByCustomerId(
        int customerId)
    {
        if (customerId <= 0)
            throw new ArgumentException("Invalid customer ID.");

        var currentCustomer = GetCurrentCustomerFromDatabase();

        if (currentCustomer.Role == UserRole.User)
        {
            ValidateCurrentUser(customerId);

            using var db = new Database();

            return db.DriverProfiles
                .AsNoTracking()
                .Include(profile => profile.Customer)
                .FirstOrDefault(profile =>
                    profile.CustomerId == customerId);
        }

        int? branchId = GetAdminBranchId();

        using var context = new Database();

        return GetAccessibleProfiles(context, branchId)
            .AsNoTracking()
            .FirstOrDefault(profile =>
                profile.CustomerId == customerId);
    }


    public void UpdateDriverProfile(
        int customerId,
        string licenseNumber,
        DateTime licenseIssuedAt)
    {
        ValidateCurrentUser(customerId);

        using var db = new Database();

        var profile = db.DriverProfiles
            .FirstOrDefault(profile =>
                profile.CustomerId == customerId);

        if (profile == null)
            throw new InvalidOperationException(
                "Driver profile was not found.");

        string normalizedLicense = licenseNumber?.Trim()
            ?? string.Empty;

        bool licenseExists = db.DriverProfiles.Any(existingProfile =>
            existingProfile.LicenseNumber.ToLower() ==
                normalizedLicense.ToLower() &&
            existingProfile.CustomerId != customerId);

        if (licenseExists)
            throw new InvalidOperationException(
                "Another driver already uses this license number.");

        profile.UpdateDetails(
            normalizedLicense,
            licenseIssuedAt);

        db.SaveChanges();
    }


    public void DeleteDriverProfile(int customerId)
    {
        ValidateCurrentUser(customerId);

        using var db = new Database();

        var profile = db.DriverProfiles
            .FirstOrDefault(profile =>
                profile.CustomerId == customerId);

        if (profile == null)
            throw new InvalidOperationException(
                "Driver profile was not found.");

        db.DriverProfiles.Remove(profile);

        db.SaveChanges();
    }
}
