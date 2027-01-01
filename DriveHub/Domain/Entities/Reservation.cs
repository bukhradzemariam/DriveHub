
using DriveHub.Common.Helpers;
using DriveHub.Domain.Enums;

namespace DriveHub.Domain.Entities;

public class Reservation : BaseEntity
{
    public int CustomerId { get; private set; }

    public int CarId { get; private set; }

    public DateTime StartDate { get; private set; }

    public DateTime EndDate { get; private set; }

    public decimal DailyPriceAtBooking { get; private set; }

    public decimal TotalPrice { get; private set; }

    public ReservationStatus Status { get; private set; }

    public Car Car { get; private set; } = null!;

    public Customer Customer { get; private set; } = null!;

    private Reservation() { }

    private Reservation(
        int customerId,
        int carId,
        DateTime startDate,
        DateTime endDate,
        decimal dailyPrice)
    {
        CustomerId = customerId;
        CarId = carId;

        StartDate = startDate.Date;
        EndDate = endDate.Date;

        DailyPriceAtBooking = dailyPrice;

        int rentalDays = (EndDate - StartDate).Days;

        TotalPrice = Math.Round(
            rentalDays * dailyPrice,
            2,
            MidpointRounding.AwayFromZero);

        Status = ReservationStatus.Pending;
    }


    public static Reservation Create(
        int customerId,
        int carId,
        DateTime startDate,
        DateTime endDate,
        decimal dailyPrice)
    {
        if (customerId <= 0)
            throw new ArgumentException(
                "Invalid customer ID.");

        if (carId <= 0)
            throw new ArgumentException(
                "Invalid car ID.");

        if (startDate == default || endDate == default)
            throw new ArgumentException(
                "Invalid reservation dates.");

        if (startDate.Date < DateTime.Today)
            throw new ArgumentException(
                "Start date cannot be in the past.");

        if (endDate.Date <= startDate.Date)
            throw new ArgumentException(
                "End date must be after the start date.");

        if (dailyPrice <= 0 || dailyPrice > 1000000)
            throw new ArgumentException(
                "Daily price must be greater than zero and within the allowed limit.");

        int rentalDays = (endDate.Date - startDate.Date).Days;

        decimal totalPrice = Math.Round(
            rentalDays * dailyPrice,
            2,
            MidpointRounding.AwayFromZero);

        if (totalPrice > 9999999999999999.99m)
            throw new ArgumentException(
                "Total reservation price is too high.");

        return new Reservation(
            customerId,
            carId,
            startDate,
            endDate,
            dailyPrice);
    }


    public void Confirm()
    {
        if (Status != ReservationStatus.Pending)
            throw new InvalidOperationException(
                "Only pending reservations can be confirmed.");

        Status = ReservationStatus.Confirmed;

        MarkAsUpdated();
    }


    public void Cancel()
    {
        if (Status != ReservationStatus.Pending &&
            Status != ReservationStatus.Confirmed)
        {
            throw new InvalidOperationException(
                "Only pending or confirmed reservations can be cancelled.");
        }

        Status = ReservationStatus.Cancelled;

        MarkAsUpdated();
    }


    public void Complete()
    {
        if (Status != ReservationStatus.Confirmed)
            throw new InvalidOperationException(
                "Only confirmed reservations can be completed.");

        if (DateTime.Today < EndDate.Date)
            throw new InvalidOperationException(
                "Reservation cannot be completed before the return date.");

        Status = ReservationStatus.Completed;

        MarkAsUpdated();
    }
}
