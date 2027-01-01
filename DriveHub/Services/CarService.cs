
using DriveHub.Data;
using DriveHub.Domain.Entities;
using DriveHub.Domain.Enums;
using DriveHub.Helpers;
using Microsoft.EntityFrameworkCore;

namespace DriveHub.Services;

internal class CarService
{
   

    private int? GetAdminBranchId()
    {
        var customer = Auth.GetCurrentCustomer();

        if (customer == null)
            return null;

        using var db = new Database();

        var currentCustomer = db.Customers
            .AsNoTracking()
            .FirstOrDefault(c =>
                c.Id == customer.Id &&
                c.IsActive);

        if (currentCustomer == null)
            throw new UnauthorizedAccessException(
                "Your account is inactive or does not exist.");

        if (currentCustomer.Role == UserRole.User)
            return null;

        if (currentCustomer.Role == UserRole.MainAdmin)
        {
            if (!currentCustomer.IsEmailVerified)
                throw new UnauthorizedAccessException(
                    "Email verification is required.");

            return null;
        }

        if (currentCustomer.Role == UserRole.Admin)
        {
            if (!currentCustomer.IsEmailVerified)
                throw new UnauthorizedAccessException(
                    "Email verification is required.");

            if (currentCustomer.BranchId == null)
                throw new UnauthorizedAccessException(
                    "Admin does not have an assigned branch.");

            return currentCustomer.BranchId;
        }

        throw new UnauthorizedAccessException(
            "Access denied.");
    }


    private int? EnsureManagementAccess()
    {
        var customer = Auth.GetCurrentCustomer();

        if (customer == null)
            throw new UnauthorizedAccessException(
                "You must be logged in.");

        using var db = new Database();

        var currentCustomer = db.Customers
            .AsNoTracking()
            .FirstOrDefault(c =>
                c.Id == customer.Id);

        if (currentCustomer == null ||
            !currentCustomer.IsActive ||
            !currentCustomer.IsEmailVerified)
        {
            throw new UnauthorizedAccessException(
                "Your account is inactive or email is not verified.");
        }

        if (currentCustomer.Role == UserRole.MainAdmin)
            return null;

        if (currentCustomer.Role != UserRole.Admin)
            throw new UnauthorizedAccessException(
                "Only Admin and MainAdmin can manage cars.");

        if (currentCustomer.BranchId == null)
            throw new UnauthorizedAccessException(
                "Admin does not have an assigned branch.");

        return currentCustomer.BranchId;
    }


    public void CreateCar(
        string brand,
        string model,
        int year,
        string licensePlate,
        decimal dailyPrice,
        int carCategoryId,
        int branchId)
    {
        int? adminBranchId = EnsureManagementAccess();

        if (carCategoryId <= 0)
            throw new ArgumentException(
                "Invalid category ID.");

        if (branchId <= 0)
            throw new ArgumentException(
                "Invalid branch ID.");

        if (adminBranchId.HasValue &&
            branchId != adminBranchId.Value)
        {
            throw new UnauthorizedAccessException(
                "You can only add cars to your own branch.");
        }

        using var db = new Database();

        bool categoryExists = db.CarCategories
            .Any(category => category.Id == carCategoryId);

        if (!categoryExists)
            throw new InvalidOperationException(
                "Car category was not found.");

        bool branchExists = db.Branches
            .Any(branch => branch.Id == branchId);

        if (!branchExists)
            throw new InvalidOperationException(
                "Branch was not found.");

        var car = Car.Create(
            brand,
            model,
            year,
            licensePlate,
            dailyPrice,
            carCategoryId,
            branchId);

        string normalizedPlate = car.LicensePlate;

        bool plateExists = db.Cars.Any(existingCar =>
            existingCar.LicensePlate.ToUpper() ==
            normalizedPlate.ToUpper());

        if (plateExists)
            throw new InvalidOperationException(
                "A car with this license plate already exists.");

        db.Cars.Add(car);
        db.SaveChanges();
    }


    public List<Car> GetAllCars()
    {
        int? branchId = GetAdminBranchId();

        using var db = new Database();

        var query = db.Cars
            .AsNoTracking()
            .Include(car => car.CarCategory)
            .Include(car => car.Branch)
            .AsQueryable();

        if (branchId.HasValue)
        {
            query = query.Where(car =>
                car.BranchId == branchId.Value);
        }

        return query
            .OrderBy(car => car.Brand)
            .ThenBy(car => car.Model)
            .ToList();
    }


    public Car? GetCarById(int id)
    {
        if (id <= 0)
            throw new ArgumentException(
                "Invalid car ID.");

        int? branchId = GetAdminBranchId();

        using var db = new Database();

        var query = db.Cars
            .AsNoTracking()
            .Include(car => car.CarCategory)
            .Include(car => car.Branch)
            .AsQueryable();

        if (branchId.HasValue)
        {
            query = query.Where(car =>
                car.BranchId == branchId.Value);
        }

        return query.FirstOrDefault(car =>
            car.Id == id);
    }


    public void UpdateCar(
        int id,
        string brand,
        string model,
        int year,
        string licensePlate,
        decimal dailyPrice,
        int carCategoryId,
        int branchId)
    {
        if (id <= 0)
            throw new ArgumentException(
                "Invalid car ID.");

        int? adminBranchId = EnsureManagementAccess();

        if (carCategoryId <= 0)
            throw new ArgumentException(
                "Invalid category ID.");

        if (branchId <= 0)
            throw new ArgumentException(
                "Invalid branch ID.");

        using var db = new Database();

        var car = db.Cars
            .FirstOrDefault(car => car.Id == id);

        if (car == null)
            throw new InvalidOperationException(
                "Car was not found.");

        if (adminBranchId.HasValue &&
            car.BranchId != adminBranchId.Value)
        {
            throw new UnauthorizedAccessException(
                "You cannot update cars from another branch.");
        }

        if (adminBranchId.HasValue &&
            branchId != adminBranchId.Value)
        {
            throw new UnauthorizedAccessException(
                "You cannot move a car to another branch.");
        }

        bool categoryExists = db.CarCategories
            .Any(category => category.Id == carCategoryId);

        if (!categoryExists)
            throw new InvalidOperationException(
                "Car category was not found.");

        bool branchExists = db.Branches
            .Any(branch => branch.Id == branchId);

        if (!branchExists)
            throw new InvalidOperationException(
                "Branch was not found.");

        car.UpdateDetails(
            brand,
            model,
            year,
            licensePlate,
            dailyPrice,
            carCategoryId,
            branchId);

        bool plateExists = db.Cars.Any(existingCar =>
            existingCar.Id != id &&
            existingCar.LicensePlate.ToUpper() ==
            car.LicensePlate.ToUpper());

        if (plateExists)
            throw new InvalidOperationException(
                "Another car already uses this license plate.");

        db.SaveChanges();
    }


    public void DeleteCar(int id)
    {
        if (id <= 0)
            throw new ArgumentException(
                "Invalid car ID.");

        int? adminBranchId = EnsureManagementAccess();

        using var db = new Database();

        var car = db.Cars
            .FirstOrDefault(car => car.Id == id);

        if (car == null)
            throw new InvalidOperationException(
                "Car was not found.");

        if (adminBranchId.HasValue &&
            car.BranchId != adminBranchId.Value)
        {
            throw new UnauthorizedAccessException(
                "You cannot delete cars from another branch.");
        }

        bool hasReservations = db.Reservations
            .Any(reservation => reservation.CarId == id);

        if (hasReservations)
            throw new InvalidOperationException(
                "Car has reservations and cannot be deleted.");

        bool hasFavorites = db.Favorites
            .Any(favorite => favorite.CarId == id);

        if (hasFavorites)
            throw new InvalidOperationException(
                "Car is in customers' favorites and cannot be deleted.");

        bool hasReviews = db.Reviews
            .Any(review => review.CarId == id);

        if (hasReviews)
            throw new InvalidOperationException(
                "Car has reviews and cannot be deleted.");

        bool hasFeatures = db.Entry(car)
            .Collection(c => c.Features)
            .Query()
            .Any();

        if (hasFeatures)
            throw new InvalidOperationException(
                "Remove the car's features before deleting the car.");

        db.Cars.Remove(car);
        db.SaveChanges();
    }


    public List<Car> SearchCars(string searchTerm)
    {
        int? branchId = GetAdminBranchId();

        using var db = new Database();

        var query = db.Cars
            .AsNoTracking()
            .Include(car => car.CarCategory)
            .Include(car => car.Branch)
            .AsQueryable();

        if (branchId.HasValue)
        {
            query = query.Where(car =>
                car.BranchId == branchId.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            searchTerm = searchTerm.Trim();

            query = query.Where(car =>
                EF.Functions.Like(
                    car.Brand, $"%{searchTerm}%") ||

                EF.Functions.Like(
                    car.Model, $"%{searchTerm}%") ||

                EF.Functions.Like(
                    car.Year.ToString(), $"%{searchTerm}%") ||

                EF.Functions.Like(
                    car.LicensePlate, $"%{searchTerm}%"));
        }

        return query
            .OrderBy(car => car.Brand)
            .ThenBy(car => car.Model)
            .ToList();
    }


    public List<Car> FilterCarsByPrice(
        decimal minPrice,
        decimal maxPrice)
    {
        if (minPrice < 0 || maxPrice < minPrice)
            throw new ArgumentException(
                "Invalid price range.");

        int? branchId = GetAdminBranchId();

        using var db = new Database();

        var query = db.Cars
            .AsNoTracking()
            .Include(car => car.CarCategory)
            .Include(car => car.Branch)
            .Where(car =>
                car.DailyPrice >= minPrice &&
                car.DailyPrice <= maxPrice);

        if (branchId.HasValue)
        {
            query = query.Where(car =>
                car.BranchId == branchId.Value);
        }

        return query
            .OrderBy(car => car.DailyPrice)
            .ToList();
    }


    public List<Car> SortCarsByPrice(
        bool descending = false)
    {
        int? branchId = GetAdminBranchId();

        using var db = new Database();

        var query = db.Cars
            .AsNoTracking()
            .Include(car => car.CarCategory)
            .Include(car => car.Branch)
            .AsQueryable();

        if (branchId.HasValue)
        {
            query = query.Where(car =>
                car.BranchId == branchId.Value);
        }

        if (descending)
        {
            return query
                .OrderByDescending(car => car.DailyPrice)
                .ToList();
        }

        return query
            .OrderBy(car => car.DailyPrice)
            .ToList();
    }


    public int CountCars()
    {
        int? branchId = GetAdminBranchId();

        using var db = new Database();

        var query = db.Cars.AsQueryable();

        if (branchId.HasValue)
        {
            query = query.Where(car =>
                car.BranchId == branchId.Value);
        }

        return query.Count();
    }


    public List<Car> GetAvailableCars(
        DateTime startDate,
        DateTime endDate)
    {
        if (startDate.Date < DateTime.Today)
            throw new ArgumentException(
                "Start date cannot be in the past.");

        if (endDate.Date <= startDate.Date)
            throw new ArgumentException(
                "End date must be after start date.");

        startDate = startDate.Date;
        endDate = endDate.Date;

        int? branchId = GetAdminBranchId();

        using var db = new Database();

        var query = db.Cars
            .AsNoTracking()
            .Include(car => car.CarCategory)
            .Include(car => car.Branch)
            .Where(car => !car.Reservations.Any(reservation =>
                reservation.Status != ReservationStatus.Cancelled &&
                reservation.Status != ReservationStatus.Completed &&
                reservation.StartDate < endDate &&
                reservation.EndDate > startDate));

        if (branchId.HasValue)
        {
            query = query.Where(car =>
                car.BranchId == branchId.Value);
        }

        return query
            .OrderBy(car => car.DailyPrice)
            .ToList();
    }
}
