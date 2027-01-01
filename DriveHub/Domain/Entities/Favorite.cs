
using DriveHub.Common.Helpers;

namespace DriveHub.Domain.Entities;

internal class Favorite : BaseEntity
{
    public int CustomerId { get; private set; }

    public Customer Customer { get; private set; } = null!;

    public int CarId { get; private set; }

    public Car Car { get; private set; } = null!;

    private Favorite() { }

    private Favorite(int customerId, int carId)
    {
        CustomerId = customerId;
        CarId = carId;
    }

    public static Favorite Create(int customerId, int carId)
    {
        if (customerId <= 0)
            throw new ArgumentException("Invalid customer ID.");

        if (carId <= 0)
            throw new ArgumentException("Invalid car ID.");

        return new Favorite(customerId, carId);
    }
}
