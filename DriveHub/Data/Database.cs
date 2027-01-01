
using DriveHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DriveHub.Data;

internal class Database : DbContext
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<CarCategory> CarCategories => Set<CarCategory>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<DriverProfile> DriverProfiles => Set<DriverProfile>();
    public DbSet<Feature> Features => Set<Feature>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Branch> Branches => Set<Branch>();

    protected override void OnConfiguring(
        DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlServer(
                @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=DriveHubDb;Integrated Security=True;Connect Timeout=30;Encrypt=True;Trust Server Certificate=True;Application Intent=ReadWrite;Multi Subnet Failover=False;Command Timeout=30");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ONE-TO-ONE: Customer - DriverProfile

        modelBuilder.Entity<Customer>()
            .HasOne(c => c.DriverProfile)
            .WithOne(d => d.Customer)
            .HasForeignKey<DriverProfile>(d => d.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DriverProfile>()
            .HasIndex(d => d.CustomerId)
            .IsUnique();

        // ONE-TO-MANY: CarCategory - Car

        modelBuilder.Entity<CarCategory>()
            .HasMany(category => category.Cars)
            .WithOne(car => car.CarCategory)
            .HasForeignKey(car => car.CarCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // MANY-TO-MANY: Car - Feature

        modelBuilder.Entity<Car>()
            .HasMany(car => car.Features)
            .WithMany(feature => feature.Cars);

        // ONE-TO-MANY: Customer - Reservation

        modelBuilder.Entity<Customer>()
            .HasMany(customer => customer.Reservations)
            .WithOne(reservation => reservation.Customer)
            .HasForeignKey(reservation => reservation.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        // ONE-TO-MANY: Car - Reservation

        modelBuilder.Entity<Car>()
            .HasMany(car => car.Reservations)
            .WithOne(reservation => reservation.Car)
            .HasForeignKey(reservation => reservation.CarId)
            .OnDelete(DeleteBehavior.Restrict);

        // ONE-TO-MANY: Reservation - Payment

        modelBuilder.Entity<Reservation>()
            .HasMany<Payment>()
            .WithOne(payment => payment.Reservation)
            .HasForeignKey(payment => payment.ReservationId)
            .OnDelete(DeleteBehavior.Restrict);

        // PAYMENT UNIQUE INDEX
        // Pending = 0, Successful = 1

        modelBuilder.Entity<Payment>()
            .HasIndex(payment => payment.ReservationId)
            .IsUnique()
            .HasFilter("[Status] IN (0, 1)");

        // REVIEW RELATIONSHIPS

        modelBuilder.Entity<Review>()
            .HasOne(review => review.Customer)
            .WithMany()
            .HasForeignKey(review => review.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Review>()
            .HasOne(review => review.Car)
            .WithMany()
            .HasForeignKey(review => review.CarId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Review>()
            .HasOne(review => review.Reservation)
            .WithMany()
            .HasForeignKey(review => review.ReservationId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Review>()
            .HasIndex(review => review.ReservationId)
            .IsUnique();

        // MONEY PRECISION

        modelBuilder.Entity<Car>()
            .Property(car => car.DailyPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Payment>()
            .Property(payment => payment.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Reservation>()
            .Property(reservation => reservation.DailyPriceAtBooking)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Reservation>()
            .Property(reservation => reservation.TotalPrice)
            .HasPrecision(18, 2);

        // FAVORITE RELATIONSHIPS

        modelBuilder.Entity<Favorite>()
            .HasOne(favorite => favorite.Customer)
            .WithMany()
            .HasForeignKey(favorite => favorite.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Favorite>()
            .HasOne(favorite => favorite.Car)
            .WithMany()
            .HasForeignKey(favorite => favorite.CarId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Favorite>()
            .HasIndex(favorite => new
            {
                favorite.CustomerId,
                favorite.CarId
            })
            .IsUnique();

        // CUSTOMER EMAIL UNIQUE INDEX

        modelBuilder.Entity<Customer>()
            .HasIndex(customer => customer.Email)
            .IsUnique();

        modelBuilder.Entity<Customer>()
            .Property(customer => customer.Id)
            .UseIdentityColumn();

        // CAR LICENSE PLATE UNIQUE INDEX

        modelBuilder.Entity<Car>()
            .HasIndex(car => car.LicensePlate)
            .IsUnique();

        // CAR CATEGORY NAME UNIQUE INDEX

        modelBuilder.Entity<CarCategory>()
            .HasIndex(category => category.Name)
            .IsUnique();

        // FEATURE NAME UNIQUE INDEX

        modelBuilder.Entity<Feature>()
            .HasIndex(feature => feature.Name)
            .IsUnique();

        // BRANCH RELATIONSHIPS

        modelBuilder.Entity<Branch>()
            .HasMany(branch => branch.Cars)
            .WithOne(car => car.Branch)
            .HasForeignKey(car => car.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Customer>()
            .HasOne(customer => customer.Branch)
            .WithMany()
            .HasForeignKey(customer => customer.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        // BRANCH NAME + CITY UNIQUE INDEX

        modelBuilder.Entity<Branch>()
            .HasIndex(branch => new
            {
                branch.Name,
                branch.City
            })
            .IsUnique();
    }
}
