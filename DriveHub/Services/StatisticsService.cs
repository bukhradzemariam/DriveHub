
using DriveHub.Data;
using DriveHub.Domain.Entities;
using DriveHub.Domain.Enums;
using DriveHub.Helpers;
using Microsoft.EntityFrameworkCore;

namespace DriveHub.Services;

internal class StatisticsService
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
                "Only admins can access statistics.");
        }

        if (customer.Role == UserRole.Admin &&
            customer.BranchId == null)
        {
            throw new UnauthorizedAccessException(
                "Admin is not assigned to a branch.");
        }

        return customer;
    }

    
    public int GetTotalCars()
    {
        using var db = new Database();

        var customer = GetCurrentAdmin(db);

        var query = db.Cars.AsQueryable();

        if (customer.Role == UserRole.Admin)
        {
            query = query.Where(c =>
                c.BranchId == customer.BranchId);
        }

        return query.Count();
    }

 
    public int GetTotalCustomers()
    {
        using var db = new Database();

        var customer = GetCurrentAdmin(db);

        var query = db.Customers
            .Where(c => c.Role == UserRole.User);

        if (customer.Role == UserRole.Admin)
        {
            query = query.Where(c =>
                c.Reservations.Any(r =>
                    r.Car.BranchId == customer.BranchId));
        }

        return query.Count();
    }

    public int GetTotalAdmins()
    {
        using var db = new Database();

        var customer = GetCurrentAdmin(db);

        var query = db.Customers
            .Where(c =>
                c.Role == UserRole.Admin ||
                c.Role == UserRole.MainAdmin);

        if (customer.Role == UserRole.Admin)
        {
            query = query.Where(c =>
                c.BranchId == customer.BranchId);
        }

        return query.Count();
    }

    public int GetTotalReservations()
    {
        using var db = new Database();

        var customer = GetCurrentAdmin(db);

        var query = db.Reservations.AsQueryable();

        if (customer.Role == UserRole.Admin)
        {
            query = query.Where(r =>
                r.Car.BranchId == customer.BranchId);
        }

        return query.Count();
    }

    public int GetActiveReservations()
    {
        using var db = new Database();

        var customer = GetCurrentAdmin(db);

        var today = DateTime.Today;

        var query = db.Reservations.Where(r =>
            r.Status == ReservationStatus.Confirmed &&
            r.StartDate <= today &&
            r.EndDate > today);

        if (customer.Role == UserRole.Admin)
        {
            query = query.Where(r =>
                r.Car.BranchId == customer.BranchId);
        }

        return query.Count();
    }

    public int GetCancelledReservations()
    {
        using var db = new Database();

        var customer = GetCurrentAdmin(db);

        var query = db.Reservations.Where(r =>
            r.Status == ReservationStatus.Cancelled);

        if (customer.Role == UserRole.Admin)
        {
            query = query.Where(r =>
                r.Car.BranchId == customer.BranchId);
        }

        return query.Count();
    }

    public int GetCompletedReservations()
    {
        using var db = new Database();

        var customer = GetCurrentAdmin(db);

        var query = db.Reservations.Where(r =>
            r.Status == ReservationStatus.Completed);

        if (customer.Role == UserRole.Admin)
        {
            query = query.Where(r =>
                r.Car.BranchId == customer.BranchId);
        }

        return query.Count();
    }

    public decimal GetTotalRevenue()
    {
        using var db = new Database();

        var customer = GetCurrentAdmin(db);

        var query = db.Payments.Where(p =>
            p.Status == PaymentStatus.Successful);

        if (customer.Role == UserRole.Admin)
        {
            query = query.Where(p =>
                p.Reservation.Car.BranchId == customer.BranchId);
        }

        return query.Sum(p => (decimal?)p.Amount) ?? 0m;
    }
}
