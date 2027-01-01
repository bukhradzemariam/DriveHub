
using DriveHub.Data;
using DriveHub.Domain.Entities;
using DriveHub.Domain.Enums;
using DriveHub.Helpers;
using Microsoft.EntityFrameworkCore;

namespace DriveHub.Services;

internal class FavoriteService
{

    private Customer ValidateCurrentCustomer(
        Database db,
        int customerId)
    {
        if (customerId <= 0)
            throw new ArgumentException("Invalid customer ID.");

        var loggedInCustomer = Auth.GetCurrentCustomer();

        if (loggedInCustomer == null)
            throw new UnauthorizedAccessException(
                "You must be logged in.");

        if (loggedInCustomer.Id != customerId)
            throw new UnauthorizedAccessException(
                "You can only manage your own favorites.");

        var customer = db.Customers
            .AsNoTracking()
            .FirstOrDefault(c =>
                c.Id == customerId);

        if (customer == null ||
            !customer.IsActive ||
            !customer.IsEmailVerified)
        {
            throw new UnauthorizedAccessException(
                "Customer is inactive or email is not verified.");
        }

        if (customer.Role != UserRole.User)
            throw new UnauthorizedAccessException(
                "Only users can manage favorites.");

        return customer;
    }


    public void AddFavorite(int customerId, int carId)
    {
        if (customerId <= 0 || carId <= 0)
            throw new ArgumentException(
                "Invalid customer or car ID.");

        using var db = new Database();

        ValidateCurrentCustomer(db, customerId);

        bool carExists = db.Cars.Any(c =>
            c.Id == carId);

        if (!carExists)
            throw new InvalidOperationException(
                "Car was not found.");

        bool alreadyExists = db.Favorites.Any(f =>
            f.CustomerId == customerId &&
            f.CarId == carId);

        if (alreadyExists)
            throw new InvalidOperationException(
                "This car is already in favorites.");

        var favorite = Favorite.Create(
            customerId,
            carId);

        db.Favorites.Add(favorite);
        db.SaveChanges();
    }


    public List<Favorite> GetFavoritesByCustomer(int customerId)
    {
        using var db = new Database();

        ValidateCurrentCustomer(db, customerId);

        return db.Favorites
            .AsNoTracking()
            .Include(f => f.Car)
            .ThenInclude(car => car.CarCategory)
            .Where(f => f.CustomerId == customerId)
            .OrderBy(f => f.Car.Brand)
            .ToList();
    }


    public void RemoveFavorite(int customerId, int carId)
    {
        if (customerId <= 0 || carId <= 0)
            throw new ArgumentException(
                "Invalid customer or car ID.");

        using var db = new Database();

        ValidateCurrentCustomer(db, customerId);

        var favorite = db.Favorites
            .FirstOrDefault(f =>
                f.CustomerId == customerId &&
                f.CarId == carId);

        if (favorite == null)
            throw new InvalidOperationException(
                "Favorite car was not found.");

        db.Favorites.Remove(favorite);
        db.SaveChanges();
    }


    public bool IsFavorite(int customerId, int carId)
    {
        if (customerId <= 0 || carId <= 0)
            throw new ArgumentException(
                "Invalid customer or car ID.");

        using var db = new Database();

        ValidateCurrentCustomer(db, customerId);

        return db.Favorites.Any(f =>
            f.CustomerId == customerId &&
            f.CarId == carId);
    }
}
