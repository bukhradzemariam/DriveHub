
using DriveHub.Common.Helpers;

namespace DriveHub.Domain.Entities;

public class DriverProfile : BaseEntity
{
    public int CustomerId { get; private set; }

    public string LicenseNumber { get; private set; } = string.Empty;

    public DateTime LicenseIssuedAt { get; private set; }

    public Customer Customer { get; private set; } = null!;

    private DriverProfile() { }

    private DriverProfile(
        int customerId,
        string licenseNumber,
        DateTime licenseIssuedAt)
    {
        CustomerId = customerId;
        LicenseNumber = licenseNumber.Trim();
        LicenseIssuedAt = licenseIssuedAt.Date;
    }


    public static DriverProfile Create(
        int customerId,
        string licenseNumber,
        DateTime licenseIssuedAt)
    {
        if (customerId <= 0)
            throw new ArgumentException(
                "Invalid customer ID.");

        ValidateLicenseNumber(licenseNumber);
        ValidateLicenseDate(licenseIssuedAt);

        return new DriverProfile(
            customerId,
            licenseNumber,
            licenseIssuedAt);
    }


    public void UpdateDetails(
        string licenseNumber,
        DateTime licenseIssuedAt)
    {
        ValidateLicenseNumber(licenseNumber);
        ValidateLicenseDate(licenseIssuedAt);

        LicenseNumber = licenseNumber.Trim();
        LicenseIssuedAt = licenseIssuedAt.Date;

        MarkAsUpdated();
    }


    private static void ValidateLicenseNumber(string licenseNumber)
    {
        if (string.IsNullOrWhiteSpace(licenseNumber))
            throw new ArgumentException(
                "License number is required.");

        if (licenseNumber.Trim().Length > 50)
            throw new ArgumentException(
                "License number cannot exceed 50 characters.");
    }


    private static void ValidateLicenseDate(DateTime licenseIssuedAt)
    {
        if (licenseIssuedAt == default ||
            licenseIssuedAt.Date > DateTime.UtcNow.Date)
        {
            throw new ArgumentException(
                "Invalid license issue date.");
        }
    }
}
