
using System.Data;
using DriveHub.Data;
using DriveHub.Domain.Entities;
using DriveHub.Domain.Enums;
using DriveHub.Helpers;
using Microsoft.EntityFrameworkCore;

namespace DriveHub.Services;

internal class ReservationService
{
    private readonly SmtpService _smtpService;

    public ReservationService()
    {
        _smtpService = new SmtpService();
    }


    private int? GetAdminBranchId()
    {
        var currentCustomer = Auth.GetCurrentCustomer();

        if (currentCustomer == null)
            throw new UnauthorizedAccessException(
                "You must be logged in.");

        using var db = new Database();

        var admin = db.Customers
            .AsNoTracking()
            .FirstOrDefault(c =>
                c.Id == currentCustomer.Id &&
                c.IsActive &&
                c.IsEmailVerified);

        if (admin == null)
            throw new UnauthorizedAccessException(
                "Your account is inactive or email is not verified.");

        if (admin.Role == UserRole.MainAdmin)
            return null;

        if (admin.Role != UserRole.Admin)
            throw new UnauthorizedAccessException(
                "Access denied. Admin privileges are required.");

        if (admin.BranchId == null)
            throw new UnauthorizedAccessException(
                "Admin does not have an assigned branch.");

        return admin.BranchId;
    }


    private Customer GetCurrentUser(
        Database db,
        int customerId)
    {
        if (customerId <= 0)
            throw new ArgumentException(
                "Invalid customer ID.");

        var currentCustomer = Auth.GetCurrentCustomer();

        if (currentCustomer == null)
            throw new UnauthorizedAccessException(
                "You must be logged in.");

        if (currentCustomer.Role != UserRole.User ||
            currentCustomer.Id != customerId)
        {
            throw new UnauthorizedAccessException(
                "You can only manage your own reservations.");
        }

        var customer = db.Customers
            .AsNoTracking()
            .FirstOrDefault(c =>
                c.Id == customerId &&
                c.IsActive &&
                c.IsEmailVerified &&
                c.Role == UserRole.User);

        if (customer == null)
            throw new UnauthorizedAccessException(
                "Customer was not found, is inactive, or has not verified their email.");

        return customer;
    }


    public void CreateReservation(
        int customerId,
        int carId,
        DateTime startDate,
        DateTime endDate)
    {
        if (customerId <= 0 || carId <= 0)
            throw new ArgumentException(
                "Invalid customer or car ID.");

        startDate = startDate.Date;
        endDate = endDate.Date;

        if (startDate < DateTime.Today)
            throw new ArgumentException(
                "Start date cannot be in the past.");

        if (endDate <= startDate)
            throw new ArgumentException(
                "End date must be after start date.");

        using var db = new Database();

        using var transaction = db.Database.BeginTransaction(
            IsolationLevel.Serializable);

        GetCurrentUser(db, customerId);

        var car = db.Cars
            .AsNoTracking()
            .FirstOrDefault(c => c.Id == carId);

        if (car == null)
            throw new InvalidOperationException(
                "Car was not found.");

        bool isUnavailable = db.Reservations.Any(r =>
            r.CarId == carId &&
            r.Status != ReservationStatus.Cancelled &&
            r.Status != ReservationStatus.Completed &&
            startDate < r.EndDate &&
            endDate > r.StartDate);

        if (isUnavailable)
            throw new InvalidOperationException(
                "Car is already reserved for these dates.");

        var reservation = Reservation.Create(
            customerId,
            carId,
            startDate,
            endDate,
            car.DailyPrice);

        db.Reservations.Add(reservation);

        db.SaveChanges();

        transaction.Commit();
    }


    public List<Reservation> GetReservationsByCustomer(
        int customerId)
    {
        if (customerId <= 0)
            throw new ArgumentException(
                "Invalid customer ID.");

        using var db = new Database();

        GetCurrentUser(db, customerId);

        return db.Reservations
            .AsNoTracking()
            .Include(r => r.Car)
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.StartDate)
            .ToList();
    }


    public void ConfirmReservation(int reservationId)
    {
        if (reservationId <= 0)
            throw new ArgumentException(
                "Invalid reservation ID.");

        int? branchId = GetAdminBranchId();

        using var db = new Database();

        using var transaction = db.Database.BeginTransaction(
            IsolationLevel.Serializable);

        var reservation = db.Reservations
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .FirstOrDefault(r => r.Id == reservationId);

        if (reservation == null)
            throw new InvalidOperationException(
                "Reservation was not found.");

        if (branchId.HasValue &&
            reservation.Car.BranchId != branchId.Value)
        {
            throw new UnauthorizedAccessException(
                "You cannot confirm reservations from another branch.");
        }

        if (reservation.Status != ReservationStatus.Pending)
            throw new InvalidOperationException(
                "Only pending reservations can be confirmed.");

        bool hasConflict = db.Reservations.Any(r =>
            r.Id != reservationId &&
            r.CarId == reservation.CarId &&
            r.Status != ReservationStatus.Cancelled &&
            r.Status != ReservationStatus.Completed &&
            reservation.StartDate < r.EndDate &&
            reservation.EndDate > r.StartDate);

        if (hasConflict)
            throw new InvalidOperationException(
                "Cannot confirm this reservation because the car is already reserved for overlapping dates.");

        reservation.Confirm();

        db.SaveChanges();

        string carName =
            $"{reservation.Car.Brand} {reservation.Car.Model}";

        string customerEmail = reservation.Customer.Email;
        string customerName = reservation.Customer.FullName;
        DateTime start = reservation.StartDate;
        DateTime end = reservation.EndDate;
        decimal totalPrice = reservation.TotalPrice;

        transaction.Commit();


        try
        {
            _smtpService.SendReservationConfirmation(
                customerEmail,
                customerName,
                carName,
                start,
                end,
                totalPrice);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Reservation was confirmed successfully, but the confirmation email could not be sent.",
                ex);
        }
    }



    public void CompleteReservation(int reservationId)
    {
        if (reservationId <= 0)
            throw new ArgumentException(
                "Invalid reservation ID.");

        int? branchId = GetAdminBranchId();

        using var db = new Database();

        var reservation = db.Reservations
            .Include(r => r.Car)
            .FirstOrDefault(r => r.Id == reservationId);

        if (reservation == null)
            throw new InvalidOperationException(
                "Reservation was not found.");

        if (branchId.HasValue &&
            reservation.Car.BranchId != branchId.Value)
        {
            throw new UnauthorizedAccessException(
                "You cannot complete reservations from another branch.");
        }

        if (reservation.Status != ReservationStatus.Confirmed)
            throw new InvalidOperationException(
                "Only confirmed reservations can be completed.");

        if (DateTime.Today < reservation.EndDate.Date)
            throw new InvalidOperationException(
                "Reservation cannot be completed before the return date.");

        bool hasSuccessfulPayment = db.Payments.Any(p =>
            p.ReservationId == reservationId &&
            p.Status == PaymentStatus.Successful);

        if (!hasSuccessfulPayment)
            throw new InvalidOperationException(
                "Reservation cannot be completed without successful payment.");

        reservation.Complete();

        db.SaveChanges();
    }


    public void CancelReservation(
        int reservationId,
        int customerId)
    {
        if (reservationId <= 0 || customerId <= 0)
            throw new ArgumentException(
                "Invalid reservation or customer ID.");

        using var db = new Database();

        using var transaction = db.Database.BeginTransaction(
            IsolationLevel.Serializable);

        GetCurrentUser(db, customerId);

        var reservation = db.Reservations
            .FirstOrDefault(r =>
                r.Id == reservationId &&
                r.CustomerId == customerId);

        if (reservation == null)
            throw new InvalidOperationException(
                "Reservation was not found.");

        bool hasSuccessfulPayment = db.Payments.Any(p =>
            p.ReservationId == reservationId &&
            p.Status == PaymentStatus.Successful);

        if (hasSuccessfulPayment)
            throw new InvalidOperationException(
                "This reservation has a successful payment. Refund the payment before cancelling the reservation.");

        bool hasPendingPayment = db.Payments.Any(p =>
            p.ReservationId == reservationId &&
            p.Status == PaymentStatus.Pending);

        if (hasPendingPayment)
            throw new InvalidOperationException(
                "This reservation has a pending payment. Fail or resolve the payment before cancelling the reservation.");

        reservation.Cancel();

        db.SaveChanges();

        transaction.Commit();
    }

  

    public List<Reservation> GetAllReservations()
    {
        int? branchId = GetAdminBranchId();

        using var db = new Database();

        var query = db.Reservations
            .AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .AsQueryable();

        if (branchId.HasValue)
        {
            query = query.Where(r =>
                r.Car.BranchId == branchId.Value);
        }

        return query
            .OrderByDescending(r => r.CreatedAt)
            .ToList();
    }


    public Reservation? GetReservationById(int reservationId)
    {
        if (reservationId <= 0)
            throw new ArgumentException(
                "Invalid reservation ID.");

        int? branchId = GetAdminBranchId();

        using var db = new Database();

        var query = db.Reservations
            .AsNoTracking()
            .Include(r => r.Car)
            .Include(r => r.Customer)
            .AsQueryable();

        if (branchId.HasValue)
        {
            query = query.Where(r =>
                r.Car.BranchId == branchId.Value);
        }

        return query.FirstOrDefault(r =>
            r.Id == reservationId);
    }
}
