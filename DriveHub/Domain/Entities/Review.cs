
using DriveHub.Common.Helpers;

namespace DriveHub.Domain.Entities;

internal class Review : BaseEntity
{
    public int CustomerId { get; private set; }

    public int CarId { get; private set; }

    public int ReservationId { get; private set; }

    public int Rating { get; private set; }

    public string Comment { get; private set; } = string.Empty;

    public Customer Customer { get; private set; } = null!;

    public Car Car { get; private set; } = null!;

    public Reservation Reservation { get; private set; } = null!;

    private Review() { }

    private Review(
        int customerId,
        int carId,
        int reservationId,
        int rating,
        string comment)
    {
        CustomerId = customerId;
        CarId = carId;
        ReservationId = reservationId;
        Rating = rating;
        Comment = comment.Trim();
    }

    private static void ValidateReviewData(int rating, string comment)
    {
        if (rating < 1 || rating > 5)
            throw new ArgumentException(
                "Rating must be between 1 and 5.");

        if (string.IsNullOrWhiteSpace(comment))
            throw new ArgumentException(
                "Review comment is required.");

        if (comment.Trim().Length > 1000)
            throw new ArgumentException(
                "Review comment cannot exceed 1000 characters.");
    }

    public static Review Create(
        int customerId,
        int carId,
        int reservationId,
        int rating,
        string comment)
    {
        if (customerId <= 0)
            throw new ArgumentException("Invalid customer ID.");

        if (carId <= 0)
            throw new ArgumentException("Invalid car ID.");

        if (reservationId <= 0)
            throw new ArgumentException("Invalid reservation ID.");

        ValidateReviewData(rating, comment);

        return new Review(
            customerId,
            carId,
            reservationId,
            rating,
            comment);
    }

    public void UpdateReview(int rating, string comment)
    {
        ValidateReviewData(rating, comment);

        Rating = rating;
        Comment = comment.Trim();

        MarkAsUpdated();
    }
}
