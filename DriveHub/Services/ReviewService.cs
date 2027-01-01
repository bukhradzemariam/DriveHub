
using DriveHub.Data;
using DriveHub.Domain.Entities;
using DriveHub.Domain.Enums;
using DriveHub.Helpers;
using Microsoft.EntityFrameworkCore;

namespace DriveHub.Services;

internal class ReviewService
{
    private Customer GetCurrentCustomer(Database db, int customerId)
    {
        if (customerId <= 0)
            throw new ArgumentException("Invalid customer ID.");

        int? loggedInCustomerId = Auth.GetCurrentCustomerId();

        if (loggedInCustomerId == null)
            throw new UnauthorizedAccessException(
                "You must be logged in.");

        if (loggedInCustomerId != customerId)
            throw new UnauthorizedAccessException(
                "You can only manage your own reviews.");

        var customer = db.Customers
            .AsNoTracking()
            .FirstOrDefault(c =>
                c.Id == customerId &&
                c.IsActive &&
                c.IsEmailVerified &&
                c.Role == UserRole.User);

        if (customer == null)
        {
            throw new UnauthorizedAccessException(
                "Customer is inactive, unverified, or does not have permission.");
        }

        return customer;
    }

    public void CreateReview(
        int customerId,
        int reservationId,
        int rating,
        string comment)
    {
        if (reservationId <= 0)
            throw new ArgumentException("Invalid reservation ID.");

        using var db = new Database();

        using var transaction = db.Database.BeginTransaction(
            System.Data.IsolationLevel.Serializable);

        GetCurrentCustomer(db, customerId);

        var reservation = db.Reservations
            .FirstOrDefault(r =>
                r.Id == reservationId &&
                r.CustomerId == customerId);

        if (reservation == null)
            throw new InvalidOperationException(
                "Reservation was not found for this customer.");

        if (reservation.Status != ReservationStatus.Completed)
            throw new InvalidOperationException(
                "Only completed reservations can be reviewed.");

        bool reviewExists = db.Reviews
            .Any(r => r.ReservationId == reservationId);

        if (reviewExists)
            throw new InvalidOperationException(
                "This reservation already has a review.");

        var review = Review.Create(
            customerId,
            reservation.CarId,
            reservationId,
            rating,
            comment);

        db.Reviews.Add(review);

        db.SaveChanges();

        transaction.Commit();
    }

    
    public List<Review> GetAllReviews()
    {
        using var db = new Database();

        return db.Reviews
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Car)
            .OrderByDescending(r => r.CreatedAt)
            .ToList();
    }

    public Review? GetReviewById(int reviewId)
    {
        if (reviewId <= 0)
            throw new ArgumentException("Invalid review ID.");

        using var db = new Database();

        return db.Reviews
            .AsNoTracking()
            .Include(r => r.Customer)
            .Include(r => r.Car)
            .FirstOrDefault(r => r.Id == reviewId);
    }

    public List<Review> GetReviewsByCar(int carId)
    {
        if (carId <= 0)
            throw new ArgumentException("Invalid car ID.");

        using var db = new Database();

        bool carExists = db.Cars
            .Any(c => c.Id == carId);

        if (!carExists)
            throw new InvalidOperationException(
                "Car was not found.");

        return db.Reviews
            .AsNoTracking()
            .Include(r => r.Customer)
            .Where(r => r.CarId == carId)
            .OrderByDescending(r => r.CreatedAt)
            .ToList();
    }

   
    public void UpdateReview(
        int reviewId,
        int customerId,
        int rating,
        string comment)
    {
        if (reviewId <= 0)
            throw new ArgumentException("Invalid review ID.");

        using var db = new Database();

        GetCurrentCustomer(db, customerId);

        var review = db.Reviews.FirstOrDefault(r =>
            r.Id == reviewId &&
            r.CustomerId == customerId);

        if (review == null)
            throw new InvalidOperationException(
                "Review was not found for this customer.");

        review.UpdateReview(rating, comment);

        db.SaveChanges();
    }

    public void DeleteReview(int reviewId, int customerId)
    {
        if (reviewId <= 0)
            throw new ArgumentException("Invalid review ID.");

        using var db = new Database();

        GetCurrentCustomer(db, customerId);

        var review = db.Reviews.FirstOrDefault(r =>
            r.Id == reviewId &&
            r.CustomerId == customerId);

        if (review == null)
            throw new InvalidOperationException(
                "Review was not found for this customer.");

        db.Reviews.Remove(review);

        db.SaveChanges();
    }

    public double GetAverageRating(int carId)
    {
        if (carId <= 0)
            throw new ArgumentException("Invalid car ID.");

        using var db = new Database();

        bool carExists = db.Cars.Any(c => c.Id == carId);

        if (!carExists)
            throw new InvalidOperationException("Car was not found.");

        var ratings = db.Reviews
            .Where(r => r.CarId == carId)
            .Select(r => r.Rating)
            .ToList();

        if (ratings.Count == 0)
            return 0;

        return ratings.Average(r => (double)r);
    }
}
