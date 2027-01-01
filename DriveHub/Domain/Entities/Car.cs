
using DriveHub.Common.Helpers;

namespace DriveHub.Domain.Entities;

public class Car : BaseEntity
{
    public string Brand { get; private set; } = string.Empty;

    public string Model { get; private set; } = string.Empty;

    public int Year { get; private set; }

    public string LicensePlate { get; private set; } = string.Empty;

    public decimal DailyPrice { get; private set; }

    public int CarCategoryId { get; private set; }

    public CarCategory CarCategory { get; private set; } = null!;

    public int BranchId { get; private set; }

    public Branch Branch { get; private set; } = null!;

    public ICollection<Reservation> Reservations { get; private set; }
        = new List<Reservation>();

    public ICollection<Feature> Features { get; private set; }
        = new List<Feature>();

    private Car() { }

  

    private static void ValidateCarData(
        string brand,
        string model,
        int year,
        string licensePlate,
        decimal dailyPrice,
        int carCategoryId,
        int branchId)
    {
        if (string.IsNullOrWhiteSpace(brand))
            throw new ArgumentException("Brand is required.");

        if (brand.Trim().Length > 50)
            throw new ArgumentException(
                "Brand cannot exceed 50 characters.");

        if (string.IsNullOrWhiteSpace(model))
            throw new ArgumentException("Model is required.");

        if (model.Trim().Length > 50)
            throw new ArgumentException(
                "Model cannot exceed 50 characters.");

        if (year < 1900 || year > DateTime.UtcNow.Year + 1)
            throw new ArgumentException("Year is invalid.");

        if (string.IsNullOrWhiteSpace(licensePlate))
            throw new ArgumentException("License plate is required.");

        if (licensePlate.Trim().Length > 20)
            throw new ArgumentException(
                "License plate cannot exceed 20 characters.");

        if (dailyPrice <= 0 ||
            dailyPrice > 1000000 ||
            decimal.Round(dailyPrice, 2) != dailyPrice)
        {
            throw new ArgumentException(
                "Daily price must be greater than zero, within the allowed limit and have at most 2 decimal places.");
        }

        if (carCategoryId <= 0)
            throw new ArgumentException(
                "Category ID must be greater than zero.");

        if (branchId <= 0)
            throw new ArgumentException(
                "Branch ID must be greater than zero.");
    }


    public static Car Create(
        string brand,
        string model,
        int year,
        string licensePlate,
        decimal dailyPrice,
        int carCategoryId,
        int branchId)
    {
        ValidateCarData(
            brand,
            model,
            year,
            licensePlate,
            dailyPrice,
            carCategoryId,
            branchId);

        return new Car
        {
            Brand = brand.Trim(),
            Model = model.Trim(),
            Year = year,
            LicensePlate = licensePlate.Trim().ToUpperInvariant(),
            DailyPrice = dailyPrice,
            CarCategoryId = carCategoryId,
            BranchId = branchId
        };
    }


    public void UpdateDetails(
        string brand,
        string model,
        int year,
        string licensePlate,
        decimal dailyPrice,
        int carCategoryId,
        int branchId)
    {
        ValidateCarData(
            brand,
            model,
            year,
            licensePlate,
            dailyPrice,
            carCategoryId,
            branchId);

        Brand = brand.Trim();
        Model = model.Trim();
        Year = year;
        LicensePlate = licensePlate.Trim().ToUpperInvariant();
        DailyPrice = dailyPrice;
        CarCategoryId = carCategoryId;
        BranchId = branchId;

        MarkAsUpdated();
    }
}
