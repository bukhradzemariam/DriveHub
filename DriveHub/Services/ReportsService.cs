
using DriveHub.Data;
using DriveHub.Domain.Entities;
using DriveHub.Domain.Enums;
using DriveHub.Helpers;
using Microsoft.EntityFrameworkCore;

namespace DriveHub.Services;

internal class ReportsService
{
    private Customer GetCurrentAdmin(Database db)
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

        if (customer.Role != UserRole.Admin &&
            customer.Role != UserRole.MainAdmin)
        {
            throw new UnauthorizedAccessException(
                "Only admins can access reports.");
        }

        if (customer.Role == UserRole.Admin &&
            customer.BranchId == null)
        {
            throw new UnauthorizedAccessException(
                "Admin is not assigned to a branch.");
        }

        return customer;
    }

    public decimal GetTotalRevenue()
    {
        using var db = new Database();

        var customer = GetCurrentAdmin(db);

        var query = db.Payments
            .Where(p => p.Status == PaymentStatus.Successful);

        if (customer.Role == UserRole.Admin)
        {
            query = query.Where(p =>
                p.Reservation.Car.BranchId == customer.BranchId);
        }

        return query.Sum(p => (decimal?)p.Amount) ?? 0m;
    }

    public decimal GetRevenueByPeriod(
        DateTime startDate,
        DateTime endDate)
    {
        startDate = startDate.Date;
        endDate = endDate.Date;

        if (startDate > endDate)
            throw new ArgumentException(
                "Start date cannot be later than end date.");

        using var db = new Database();

        var customer = GetCurrentAdmin(db);

        var query = db.Payments
            .Where(p =>
                p.Status == PaymentStatus.Successful &&
                p.PaymentDate >= startDate &&
                p.PaymentDate < endDate.AddDays(1));

        if (customer.Role == UserRole.Admin)
        {
            query = query.Where(p =>
                p.Reservation.Car.BranchId == customer.BranchId);
        }

        return query.Sum(p => (decimal?)p.Amount) ?? 0m;
    }

    
    public int GetPaymentsCount(PaymentStatus status)
    {
        if (!Enum.IsDefined(typeof(PaymentStatus), status))
            throw new ArgumentException("Invalid payment status.");

        using var db = new Database();

        var customer = GetCurrentAdmin(db);

        var query = db.Payments
            .Where(p => p.Status == status);

        if (customer.Role == UserRole.Admin)
        {
            query = query.Where(p =>
                p.Reservation.Car.BranchId == customer.BranchId);
        }

        return query.Count();
    }

    public int GetSuccessfulPaymentsCount()
    {
        return GetPaymentsCount(PaymentStatus.Successful);
    }

    public int GetFailedPaymentsCount()
    {
        return GetPaymentsCount(PaymentStatus.Failed);
    }

    public decimal GetRefundedAmount()
    {
        using var db = new Database();

        var customer = GetCurrentAdmin(db);

        var query = db.Payments
            .Where(p => p.Status == PaymentStatus.Refunded);

        if (customer.Role == UserRole.Admin)
        {
            query = query.Where(p =>
                p.Reservation.Car.BranchId == customer.BranchId);
        }

        return query.Sum(p => (decimal?)p.Amount) ?? 0m;
    }

    public int GetReservationsCount(ReservationStatus status)
    {
        if (!Enum.IsDefined(typeof(ReservationStatus), status))
            throw new ArgumentException("Invalid reservation status.");

        using var db = new Database();

        var customer = GetCurrentAdmin(db);

        var query = db.Reservations
            .Where(r => r.Status == status);

        if (customer.Role == UserRole.Admin)
        {
            query = query.Where(r =>
                r.Car.BranchId == customer.BranchId);
        }

        return query.Count();
    }

    public decimal GetCompletedReservationsValue()
    {
        using var db = new Database();

        var customer = GetCurrentAdmin(db);

        var query = db.Reservations
            .Where(r => r.Status == ReservationStatus.Completed);

        if (customer.Role == UserRole.Admin)
        {
            query = query.Where(r =>
                r.Car.BranchId == customer.BranchId);
        }

        return query.Sum(r => (decimal?)r.TotalPrice) ?? 0m;
    }
}
