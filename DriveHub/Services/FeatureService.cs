
using DriveHub.Data;
using DriveHub.Domain.Entities;
using DriveHub.Domain.Enums;
using DriveHub.Helpers;
using Microsoft.EntityFrameworkCore;

namespace DriveHub.Services;

internal class FeatureService
{

    private Customer EnsureAdmin(Database db)
    {
        var currentUser = Auth.GetCurrentCustomer();

        if (currentUser == null)
            throw new UnauthorizedAccessException(
                "You must be logged in.");

        var customer = db.Customers
            .AsNoTracking()
            .FirstOrDefault(c => c.Id == currentUser.Id);

        if (customer == null ||
            !customer.IsActive ||
            !customer.IsEmailVerified)
        {
            throw new UnauthorizedAccessException(
                "Your account is inactive or not verified.");
        }

        if (customer.Role != UserRole.Admin &&
            customer.Role != UserRole.MainAdmin)
        {
            throw new UnauthorizedAccessException(
                "You do not have permission to manage features.");
        }

        return customer;
    }


    private static void EnsureCarAccess(
        Customer admin,
        Car car)
    {
        if (admin.Role == UserRole.MainAdmin)
            return;

        if (admin.BranchId == null ||
            car.BranchId != admin.BranchId)
        {
            throw new UnauthorizedAccessException(
                "You can only manage cars in your own branch.");
        }
    }

   

    public void CreateFeature(string name)
    {
        using var db = new Database();

        EnsureAdmin(db);

        var feature = Feature.Create(name);

        bool featureExists = db.Features.Any(existing =>
            existing.Name.ToLower() ==
            feature.Name.ToLower());

        if (featureExists)
            throw new InvalidOperationException(
                "This feature already exists.");

        db.Features.Add(feature);
        db.SaveChanges();
    }


    public List<Feature> GetAllFeatures()
    {
        using var db = new Database();

        return db.Features
            .AsNoTracking()
            .Include(feature => feature.Cars)
            .OrderBy(feature => feature.Name)
            .ToList();
    }


    public Feature? GetFeatureById(int id)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid feature ID.");

        using var db = new Database();

        return db.Features
            .AsNoTracking()
            .Include(feature => feature.Cars)
            .FirstOrDefault(feature => feature.Id == id);
    }

    

    public void UpdateFeature(int id, string newName)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid feature ID.");

        using var db = new Database();

        EnsureAdmin(db);

        var feature = db.Features
            .FirstOrDefault(feature => feature.Id == id);

        if (feature == null)
            throw new InvalidOperationException(
                "Feature was not found.");

        var temporaryFeature = Feature.Create(newName);

        bool nameExists = db.Features.Any(existing =>
            existing.Id != id &&
            existing.Name.ToLower() ==
            temporaryFeature.Name.ToLower());

        if (nameExists)
            throw new InvalidOperationException(
                "Another feature already uses this name.");

        feature.UpdateName(newName);

        db.SaveChanges();
    }

    

    public void DeleteFeature(int id)
    {
        if (id <= 0)
            throw new ArgumentException("Invalid feature ID.");

        using var db = new Database();

        EnsureAdmin(db);

        var feature = db.Features
            .Include(feature => feature.Cars)
            .FirstOrDefault(feature => feature.Id == id);

        if (feature == null)
            throw new InvalidOperationException(
                "Feature was not found.");

        if (feature.Cars.Any())
            throw new InvalidOperationException(
                "Cannot delete a feature that is assigned to cars.");

        db.Features.Remove(feature);
        db.SaveChanges();
    }


    public List<Feature> SearchFeatures(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return GetAllFeatures();

        searchTerm = searchTerm.Trim();

        using var db = new Database();

        return db.Features
            .AsNoTracking()
            .Where(feature =>
                feature.Name.Contains(searchTerm))
            .OrderBy(feature => feature.Name)
            .ToList();
    }


    public void AddFeatureToCar(int carId, int featureId)
    {
        if (carId <= 0 || featureId <= 0)
            throw new ArgumentException(
                "Invalid car ID or feature ID.");

        using var db = new Database();

        var admin = EnsureAdmin(db);

        var car = db.Cars
            .Include(car => car.Features)
            .FirstOrDefault(car => car.Id == carId);

        if (car == null)
            throw new InvalidOperationException(
                "Car was not found.");

        EnsureCarAccess(admin, car);

        var feature = db.Features
            .FirstOrDefault(feature => feature.Id == featureId);

        if (feature == null)
            throw new InvalidOperationException(
                "Feature was not found.");

        if (car.Features.Any(f => f.Id == featureId))
            throw new InvalidOperationException(
                "This feature is already assigned to the car.");

        car.Features.Add(feature);

        db.SaveChanges();
    }


    public void RemoveFeatureFromCar(int carId, int featureId)
    {
        if (carId <= 0 || featureId <= 0)
            throw new ArgumentException(
                "Invalid car ID or feature ID.");

        using var db = new Database();

        var admin = EnsureAdmin(db);

        var car = db.Cars
            .Include(car => car.Features)
            .FirstOrDefault(car => car.Id == carId);

        if (car == null)
            throw new InvalidOperationException(
                "Car was not found.");

        EnsureCarAccess(admin, car);

        var feature = car.Features
            .FirstOrDefault(feature => feature.Id == featureId);

        if (feature == null)
            throw new InvalidOperationException(
                "This feature is not assigned to the car.");

        car.Features.Remove(feature);

        db.SaveChanges();
    }


    public List<Feature> GetFeaturesByCar(int carId)
    {
        if (carId <= 0)
            throw new ArgumentException("Invalid car ID.");

        using var db = new Database();

        var car = db.Cars
            .AsNoTracking()
            .Include(car => car.Features)
            .FirstOrDefault(car => car.Id == carId);

        if (car == null)
            throw new InvalidOperationException(
                "Car was not found.");

        return car.Features
            .OrderBy(feature => feature.Name)
            .ToList();
    }
}
