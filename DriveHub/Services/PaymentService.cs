
using System.Data;
using DriveHub.Data;
using DriveHub.Domain.Entities;
using DriveHub.Domain.Enums;
using DriveHub.Helpers;
using Microsoft.EntityFrameworkCore;

namespace DriveHub.Services;

internal class PaymentService
{
    private const decimal MaxPaymentAmount = 9999999999999999.99m;

    private Customer GetCurrentActiveCustomer(Database db)
    {
        int? customerId = Auth.GetCurrentCustomerId();

        if (customerId == null || customerId <= 0)
            throw new UnauthorizedAccessException(
                "You must be logged in.");

        var customer = db.Customers
            .AsNoTracking()
            .FirstOrDefault(c =>
                c.Id == customerId &&
                c.IsActive &&
                c.IsEmailVerified);

        if (customer == null)
            throw new UnauthorizedAccessException(
                "Your account is inactive or email is not verified.");

        return customer;
    }

    private void EnsurePaymentAccess(
        Customer customer,
        Payment payment)
    {
        if (customer.Role == UserRole.MainAdmin)
            return;

        if (customer.Role == UserRole.Admin)
        {
            if (customer.BranchId == null)
                throw new UnauthorizedAccessException(
                    "Admin is not assigned to a branch.");

            if (payment.Reservation.Car.BranchId != customer.BranchId)
                throw new UnauthorizedAccessException(
                    "You cannot access payments from another branch.");

            return;
        }

        if (customer.Role == UserRole.User &&
            payment.Reservation.CustomerId == customer.Id)
            return;

        throw new UnauthorizedAccessException(
            "You do not have permission to access this payment.");
    }

    private void EnsureAdminAccess(Customer customer)
    {
        if (customer.Role != UserRole.Admin &&
            customer.Role != UserRole.MainAdmin)
        {
            throw new UnauthorizedAccessException(
                "Only admins can manage payment statuses.");
        }

        if (customer.Role == UserRole.Admin &&
            customer.BranchId == null)
        {
            throw new UnauthorizedAccessException(
                "Admin is not assigned to a branch.");
        }
    }

    public void CreatePayment(
        int reservationId,
        decimal amount,
        PaymentMethod method)
    {
        if (reservationId <= 0)
            throw new ArgumentException("Invalid reservation ID.");

        if (amount <= 0 ||
            amount > MaxPaymentAmount ||
            decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentException(
                "Payment amount must be positive and have at most 2 decimal places.");
        }

        if (!Enum.IsDefined(typeof(PaymentMethod), method))
            throw new ArgumentException("Invalid payment method.");

        using var db = new Database();

        using var transaction = db.Database.BeginTransaction(
            IsolationLevel.Serializable);

        var customer = GetCurrentActiveCustomer(db);

        if (customer.Role != UserRole.User)
            throw new UnauthorizedAccessException(
                "Only customers can create payments.");

        var reservation = db.Reservations
            .FirstOrDefault(r => r.Id == reservationId);

        if (reservation == null)
            throw new InvalidOperationException(
                "Reservation was not found.");

        if (reservation.CustomerId != customer.Id)
            throw new UnauthorizedAccessException(
                "You cannot pay for another customer's reservation.");

        if (reservation.Status != ReservationStatus.Confirmed)
            throw new InvalidOperationException(
                "Payment is allowed only for confirmed reservations.");

        if (amount != reservation.TotalPrice)
            throw new ArgumentException(
                "Payment amount must match the reservation total.");

        bool paymentAlreadyExists = db.Payments.Any(p =>
            p.ReservationId == reservationId &&
            (p.Status == PaymentStatus.Pending ||
             p.Status == PaymentStatus.Successful));

        if (paymentAlreadyExists)
            throw new InvalidOperationException(
                "A pending or successful payment already exists for this reservation.");

        var payment = Payment.Create(
            reservationId,
            amount,
            method);

        db.Payments.Add(payment);

        db.SaveChanges();

        transaction.Commit();
    }

    public List<Payment> GetAllPayments()
    {
        using var db = new Database();

        var customer = GetCurrentActiveCustomer(db);

        EnsureAdminAccess(customer);

        var query = db.Payments
            .AsNoTracking()
            .Include(p => p.Reservation)
                .ThenInclude(r => r.Customer)
            .Include(p => p.Reservation)
                .ThenInclude(r => r.Car)
            .AsQueryable();

        if (customer.Role == UserRole.Admin)
        {
            query = query.Where(p =>
                p.Reservation.Car.BranchId == customer.BranchId);
        }

        return query
            .OrderByDescending(p => p.CreatedAt)
            .ToList();
    }

    public Payment? GetPaymentById(int paymentId)
    {
        if (paymentId <= 0)
            throw new ArgumentException("Invalid payment ID.");

        using var db = new Database();

        var customer = GetCurrentActiveCustomer(db);

        var payment = db.Payments
            .AsNoTracking()
            .Include(p => p.Reservation)
                .ThenInclude(r => r.Car)
            .FirstOrDefault(p => p.Id == paymentId);

        if (payment == null)
            return null;

        EnsurePaymentAccess(customer, payment);

        return payment;
    }

    public List<Payment> GetPaymentsByReservation(int reservationId)
    {
        if (reservationId <= 0)
            throw new ArgumentException("Invalid reservation ID.");

        using var db = new Database();

        var customer = GetCurrentActiveCustomer(db);

        var payments = db.Payments
            .AsNoTracking()
            .Include(p => p.Reservation)
                .ThenInclude(r => r.Car)
            .Where(p => p.ReservationId == reservationId)
            .OrderByDescending(p => p.CreatedAt)
            .ToList();

        if (payments.Count == 0)
        {
            var reservation = db.Reservations
                .AsNoTracking()
                .Include(r => r.Car)
                .FirstOrDefault(r => r.Id == reservationId);

            if (reservation == null)
                throw new InvalidOperationException(
                    "Reservation was not found.");

            if (customer.Role == UserRole.User &&
                reservation.CustomerId == customer.Id)
                return new List<Payment>();

            if (customer.Role == UserRole.MainAdmin)
                return new List<Payment>();

            if (customer.Role == UserRole.Admin &&
                customer.BranchId == reservation.Car.BranchId)
                return new List<Payment>();

            throw new UnauthorizedAccessException(
                "You cannot access payments for this reservation.");
        }

        foreach (var payment in payments)
            EnsurePaymentAccess(customer, payment);

        return payments;
    }

  
    public void CompletePayment(
        int paymentId,
        string? transactionReference = null)
    {
        if (paymentId <= 0)
            throw new ArgumentException("Invalid payment ID.");

        using var db = new Database();

        using var transaction = db.Database.BeginTransaction(
            IsolationLevel.Serializable);

        var customer = GetCurrentActiveCustomer(db);

        EnsureAdminAccess(customer);

        var payment = db.Payments
            .Include(p => p.Reservation)
                .ThenInclude(r => r.Car)
            .FirstOrDefault(p => p.Id == paymentId);

        if (payment == null)
            throw new InvalidOperationException(
                "Payment was not found.");

        EnsurePaymentAccess(customer, payment);

        if (payment.Status != PaymentStatus.Pending)
            throw new InvalidOperationException(
                "Only pending payments can be completed.");

        if (payment.Reservation.Status != ReservationStatus.Confirmed)
            throw new InvalidOperationException(
                "Payment cannot be completed because the reservation is not confirmed.");

        bool anotherPaymentSucceeded = db.Payments.Any(p =>
            p.ReservationId == payment.ReservationId &&
            p.Id != payment.Id &&
            p.Status == PaymentStatus.Successful);

        if (anotherPaymentSucceeded)
            throw new InvalidOperationException(
                "Another successful payment already exists for this reservation.");

        payment.Complete(transactionReference);

        db.SaveChanges();

        transaction.Commit();
    }

    public void FailPayment(int paymentId)
    {
        if (paymentId <= 0)
            throw new ArgumentException("Invalid payment ID.");

        using var db = new Database();

        using var transaction = db.Database.BeginTransaction(
            IsolationLevel.Serializable);

        var customer = GetCurrentActiveCustomer(db);

        EnsureAdminAccess(customer);

        var payment = db.Payments
            .Include(p => p.Reservation)
                .ThenInclude(r => r.Car)
            .FirstOrDefault(p => p.Id == paymentId);

        if (payment == null)
            throw new InvalidOperationException(
                "Payment was not found.");

        EnsurePaymentAccess(customer, payment);

        if (payment.Status != PaymentStatus.Pending)
            throw new InvalidOperationException(
                "Only pending payments can be marked as failed.");

        payment.Fail();

        db.SaveChanges();

        transaction.Commit();
    }

    public void RefundPayment(int paymentId)
    {
        if (paymentId <= 0)
            throw new ArgumentException("Invalid payment ID.");

        using var db = new Database();

        using var transaction = db.Database.BeginTransaction(
            IsolationLevel.Serializable);

        var customer = GetCurrentActiveCustomer(db);

        EnsureAdminAccess(customer);

        var payment = db.Payments
            .Include(p => p.Reservation)
                .ThenInclude(r => r.Car)
            .FirstOrDefault(p => p.Id == paymentId);

        if (payment == null)
            throw new InvalidOperationException(
                "Payment was not found.");

        EnsurePaymentAccess(customer, payment);

        if (payment.Status != PaymentStatus.Successful)
            throw new InvalidOperationException(
                "Only successful payments can be refunded.");

        payment.Refund();

        db.SaveChanges();

        transaction.Commit();
    }
}
