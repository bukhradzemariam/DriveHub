
using DriveHub.Services;
using DriveHub.Helpers;
using DriveHub.Common.Helpers;
using DriveHub.Domain.Enums;
using DriveHub.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace DriveHub.UI;

internal class AdminUi
{
    private readonly CarService _carService = new();
    private readonly AuthService _authService = new();
    private readonly ReservationService _reservationService = new();
    private readonly PaymentService _paymentService = new();

    public void Show()
    {
        while (Auth.IsLoggedIn())
        {
            Console.Clear();

            var customer = Auth.GetCurrentCustomer();

            if (customer == null || customer.Role != UserRole.Admin)
            {
                ConsoleHelpers.ShowError("Access denied.");
                return;
            }

            if (customer.BranchId == null)
            {
                ConsoleHelpers.ShowError(
                    "Your account is not assigned to a branch.");
                return;
            }

            Console.WriteLine("================================");
            Console.WriteLine("         DRIVEHUB ADMIN");
            Console.WriteLine("================================");
            Console.WriteLine($"Welcome, {customer.FullName}!");
            Console.WriteLine($"Branch ID: {customer.BranchId}");
            Console.WriteLine();
            Console.WriteLine("1. View all cars");
            Console.WriteLine("2. Search cars");
            Console.WriteLine("3. Add car");
            Console.WriteLine("4. Update car");
            Console.WriteLine("5. Delete car");
            Console.WriteLine("6. Filter cars by price");
            Console.WriteLine("7. Sort cars by price");
            Console.WriteLine("8. Search available cars by date");
            Console.WriteLine("9. View reservations");
            Console.WriteLine("10. Confirm reservation");
            Console.WriteLine("11. Complete reservation");
            Console.WriteLine("12. View all payments");
            Console.WriteLine("13. View payment by ID");
            Console.WriteLine("14. Complete payment");
            Console.WriteLine("15. Fail payment");
            Console.WriteLine("16. Refund payment");
            Console.WriteLine("17. View all users");
            Console.WriteLine("18. Logout");
            Console.WriteLine("0. Exit");
           
            Console.WriteLine("================================");

            try
            {
                string choice = ConsoleHelpers.GetData("Choose");

                switch (choice)
                {
                    case "1":
                        ViewAllCars();
                        break;

                    case "2":
                        SearchCars();
                        break;

                    case "3":
                        AddCar();
                        break;

                    case "4":
                        UpdateCar();
                        break;

                    case "5":
                        DeleteCar();
                        break;

                    case "6":
                        FilterCarsByPrice();
                        break;

                    case "7":
                        SortCarsByPrice();
                        break;

                    case "8":
                        SearchAvailableCars();
                        break;

                    case "9":
                        ViewReservations();
                        break;

                    case "10":
                        ConfirmReservation();
                        break;

                    case "11":
                        CompleteReservation();
                        break;

                    case "12":
                        ViewAllPayments();
                        break;

                    case "13":
                        ViewPaymentById();
                        break;

                    case "14":
                        CompletePayment();
                        break;

                    case "15":
                        FailPayment();
                        break;

                    case "16":
                        RefundPayment();
                        break;

                    case "17":
                        ViewAllUsers();
                        break;

                    case "18":
                        _authService.Logout();



                        ConsoleHelpers.ShowSuccess(
                            "Logged out successfully.");

                        return;

                    case "0":
                        Environment.Exit(0);
                        break;

                    default:
                        ConsoleHelpers.ShowError("Invalid choice.");
                        break;
                }
            }
            catch (Exception ex)
            {
                ConsoleHelpers.ShowError(ex.Message);
            }

            ConsoleHelpers.Pause();
        }
    }

    private void ViewAllCars()
    {
        Console.Clear();
        Console.WriteLine("===== MY BRANCH CARS =====");

        var cars = _carService.GetAllCars();

        if (cars.Count == 0)
        {
            Console.WriteLine("No cars found.");
            return;
        }

        foreach (var car in cars)
        {
            Console.WriteLine(
                $"ID: {car.Id} | " +
                $"{car.Brand} {car.Model} | " +
                $"Year: {car.Year} | " +
                $"Plate: {car.LicensePlate} | " +
                $"Price: {car.DailyPrice:F2} GEL/day");
        }
    }


    private void SearchCars()
    {
        Console.Clear();
        Console.WriteLine("===== SEARCH CARS =====");

        string search = ConsoleHelpers.GetData("Brand or model");

        var cars = _carService.SearchCars(search);

        if (cars.Count == 0)
        {
            Console.WriteLine("No cars found.");
            return;
        }

        foreach (var car in cars)
        {
            Console.WriteLine(
                $"ID: {car.Id} | " +
                $"{car.Brand} {car.Model} | " +
                $"{car.Year} | " +
                $"{car.DailyPrice:F2} GEL/day");
        }
    }


    private void AddCar()
    {
        Console.Clear();
        Console.WriteLine("===== ADD CAR =====");

        var customer = Auth.GetCurrentCustomer();

        if (customer?.BranchId == null)
            throw new UnauthorizedAccessException(
                "Admin branch was not found.");

        using var db = new Database();

        var categories = db.CarCategories
            .AsNoTracking()
            .ToList();

        if (categories.Count == 0)
        {
            Console.WriteLine(
                "No car categories found. Contact MainAdmin.");
            return;
        }

        Console.WriteLine("\n===== CAR CATEGORIES =====");

        foreach (var category in categories)
        {
            Console.WriteLine(
                $"{category.Id}. {category.Name}");
        }

        string brand = ConsoleHelpers.GetData("Brand");
        string model = ConsoleHelpers.GetData("Model");
        int year = ConsoleHelpers.GetInt("Year");
        string licensePlate = ConsoleHelpers.GetData("License plate");
        decimal dailyPrice = ConsoleHelpers.GetDecimal("Daily price");
        int categoryId = ConsoleHelpers.GetInt("Category ID");

        _carService.CreateCar(
            brand,
            model,
            year,
            licensePlate,
            dailyPrice,
            categoryId,
            customer.BranchId.Value);

        ConsoleHelpers.ShowSuccess(
            "Car added successfully.");
    }


    private void UpdateCar()
    {
        Console.Clear();
        Console.WriteLine("===== UPDATE CAR =====");

        int carId = ConsoleHelpers.GetInt("Car ID");

        var car = _carService.GetCarById(carId);

        if (car == null)
        {
            ConsoleHelpers.ShowError("Car not found.");
            return;
        }

        var customer = Auth.GetCurrentCustomer();

        if (customer?.BranchId == null)
            throw new UnauthorizedAccessException(
                "Admin branch was not found.");

        using var db = new Database();

        var categories = db.CarCategories
            .AsNoTracking()
            .ToList();

        Console.WriteLine("\n===== CAR CATEGORIES =====");

        foreach (var category in categories)
        {
            Console.WriteLine(
                $"{category.Id}. {category.Name}");
        }

        Console.WriteLine("\nEnter new information.");
        Console.WriteLine(
            "Press Enter to keep the current text value.");

        string brandInput =
            ConsoleHelpers.GetData($"Brand ({car.Brand})");

        string modelInput =
            ConsoleHelpers.GetData($"Model ({car.Model})");

        string licensePlateInput =
            ConsoleHelpers.GetData($"License plate ({car.LicensePlate})");

        string brand = string.IsNullOrWhiteSpace(brandInput)
            ? car.Brand
            : brandInput;

        string model = string.IsNullOrWhiteSpace(modelInput)
            ? car.Model
            : modelInput;

        string licensePlate =
            string.IsNullOrWhiteSpace(licensePlateInput)
                ? car.LicensePlate
                : licensePlateInput;

        int year = ConsoleHelpers.GetInt(
            $"Year ({car.Year})");

        decimal dailyPrice = ConsoleHelpers.GetDecimal(
            $"Daily price ({car.DailyPrice})");

        int categoryId = ConsoleHelpers.GetInt(
            $"Category ID ({car.CarCategoryId})");

        _carService.UpdateCar(
            carId,
            brand,
            model,
            year,
            licensePlate,
            dailyPrice,
            categoryId,
            customer.BranchId.Value);

        ConsoleHelpers.ShowSuccess(
            "Car updated successfully.");
    }


    private void DeleteCar()
    {
        Console.Clear();
        Console.WriteLine("===== DELETE CAR =====");

        int carId = ConsoleHelpers.GetInt("Car ID");

        string confirmation = ConsoleHelpers.GetData(
            "Are you sure you want to delete this car? (yes/no)");

        if (!confirmation.Equals(
            "yes",
            StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Delete cancelled.");
            return;
        }

        _carService.DeleteCar(carId);

        ConsoleHelpers.ShowSuccess(
            "Car deleted successfully.");
    }


    private void FilterCarsByPrice()
    {
        Console.Clear();
        Console.WriteLine("===== FILTER CARS BY PRICE =====");

        decimal minPrice =
            ConsoleHelpers.GetDecimal("Minimum price");

        decimal maxPrice =
            ConsoleHelpers.GetDecimal("Maximum price");

        if (minPrice < 0 || maxPrice < minPrice)
        {
            ConsoleHelpers.ShowError(
                "Invalid price range.");
            return;
        }

        var cars = _carService.FilterCarsByPrice(
            minPrice,
            maxPrice);

        if (cars.Count == 0)
        {
            Console.WriteLine("No cars found.");
            return;
        }

        foreach (var car in cars)
        {
            Console.WriteLine(
                $"ID: {car.Id} | " +
                $"{car.Brand} {car.Model} | " +
                $"{car.DailyPrice:F2} GEL/day");
        }
    }


    private void SortCarsByPrice()
    {
        Console.Clear();

        Console.WriteLine("===== SORT CARS BY PRICE =====");
        Console.WriteLine("1. Lowest price first");
        Console.WriteLine("2. Highest price first");

        string choice = ConsoleHelpers.GetData("Choose");

        bool descending;

        if (choice == "1")
        {
            descending = false;
        }
        else if (choice == "2")
        {
            descending = true;
        }
        else
        {
            ConsoleHelpers.ShowError("Invalid choice.");
            return;
        }

        var cars = _carService.SortCarsByPrice(descending);

        if (cars.Count == 0)
        {
            Console.WriteLine("No cars found.");
            return;
        }

        foreach (var car in cars)
        {
            Console.WriteLine(
                $"ID: {car.Id} | " +
                $"{car.Brand} {car.Model} | " +
                $"{car.DailyPrice:F2} GEL/day");
        }
    }

    private bool TryReadDate(
        string message,
        out DateTime date)
    {
        string input = ConsoleHelpers.GetData(message);

        return DateTime.TryParseExact(
            input,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out date);
    }


    private void SearchAvailableCars()
    {
        Console.Clear();
        Console.WriteLine("===== AVAILABLE CARS =====");

        if (!TryReadDate(
            "Start date (yyyy-MM-dd)",
            out DateTime startDate))
        {
            ConsoleHelpers.ShowError(
                "Invalid start date. Use yyyy-MM-dd.");
            return;
        }

        if (!TryReadDate(
            "End date (yyyy-MM-dd)",
            out DateTime endDate))
        {
            ConsoleHelpers.ShowError(
                "Invalid end date. Use yyyy-MM-dd.");
            return;
        }

        if (startDate.Date < DateTime.Today)
        {
            ConsoleHelpers.ShowError(
                "Start date cannot be in the past.");
            return;
        }

        if (endDate.Date <= startDate.Date)
        {
            ConsoleHelpers.ShowError(
                "End date must be after start date.");
            return;
        }

        var cars = _carService.GetAvailableCars(
            startDate.Date,
            endDate.Date);

        if (cars.Count == 0)
        {
            Console.WriteLine(
                "No available cars found.");
            return;
        }

        Console.WriteLine("\n===== AVAILABLE CARS =====");

        foreach (var car in cars)
        {
            Console.WriteLine(
                $"ID: {car.Id} | " +
                $"{car.Brand} {car.Model} | " +
                $"Year: {car.Year} | " +
                $"Price: {car.DailyPrice:F2} GEL/day");
        }
    }


    private void ViewReservations()
    {
        Console.Clear();
        Console.WriteLine(
            "===== MY BRANCH RESERVATIONS =====");

        var reservations =
            _reservationService.GetAllReservations();

        if (reservations.Count == 0)
        {
            Console.WriteLine("No reservations found.");
            return;
        }

        foreach (var reservation in reservations)
        {
            Console.WriteLine(
                $"ID: {reservation.Id} | " +
                $"Customer: {reservation.Customer.FullName} | " +
                $"Car: {reservation.Car.Brand} {reservation.Car.Model} | " +
                $"Dates: {reservation.StartDate:yyyy-MM-dd} - {reservation.EndDate:yyyy-MM-dd} | " +
                $"Status: {reservation.Status} | " +
                $"Total: {reservation.TotalPrice:F2} GEL");
        }
    }


    private void ConfirmReservation()
    {
        Console.Clear();
        Console.WriteLine(
            "===== CONFIRM RESERVATION =====");

        int reservationId =
            ConsoleHelpers.GetInt("Reservation ID");

        _reservationService.ConfirmReservation(
            reservationId);

        ConsoleHelpers.ShowSuccess(
            "Reservation confirmed successfully.");
    }


    private void CompleteReservation()
    {
        Console.Clear();

        Console.WriteLine(
            "===== COMPLETE RESERVATION =====");

        int reservationId =
            ConsoleHelpers.GetInt("Reservation ID");

        string confirmation = ConsoleHelpers.GetData(
            "Are you sure you want to complete this reservation? (yes/no)");

        if (!confirmation.Equals(
            "yes",
            StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine(
                "Completion cancelled.");

            return;
        }

        _reservationService.CompleteReservation(
            reservationId);

        ConsoleHelpers.ShowSuccess(
            "Reservation completed successfully!");
    }

  

    private void ViewAllPayments()
    {
        Console.Clear();
        Console.WriteLine("===== ALL PAYMENTS =====");

        var payments = _paymentService.GetAllPayments();

        if (payments.Count == 0)
        {
            Console.WriteLine("No payments found.");
            return;
        }

        foreach (var payment in payments)
        {
            Console.WriteLine("--------------------------------");
            Console.WriteLine($"Payment ID: {payment.Id}");
            Console.WriteLine($"Reservation ID: {payment.ReservationId}");
            Console.WriteLine($"Customer: {payment.Reservation.Customer.FullName}");

            Console.WriteLine(
                $"Car: {payment.Reservation.Car.Brand} {payment.Reservation.Car.Model}");

            Console.WriteLine($"Amount: {payment.Amount:F2} GEL");
            Console.WriteLine($"Method: {payment.Method}");
            Console.WriteLine($"Status: {payment.Status}");

            Console.WriteLine(
                $"Payment Date: {payment.PaymentDate?.ToString("yyyy-MM-dd HH:mm") ?? "Not paid"}");

            Console.WriteLine(
                $"Refund Date: {payment.RefundDate?.ToString("yyyy-MM-dd HH:mm") ?? "Not refunded"}");
        }

        Console.WriteLine("--------------------------------");
    }


    private void ViewPaymentById()
    {
        Console.Clear();
        Console.WriteLine("===== VIEW PAYMENT =====");

        int paymentId = ConsoleHelpers.GetInt("Payment ID");

        var payment = _paymentService.GetPaymentById(paymentId);

        if (payment == null)
        {
            ConsoleHelpers.ShowError("Payment not found.");
            return;
        }

        Console.WriteLine("--------------------------------");
        Console.WriteLine($"Payment ID: {payment.Id}");
        Console.WriteLine($"Reservation ID: {payment.ReservationId}");

        Console.WriteLine(
            $"Car: {payment.Reservation.Car.Brand} {payment.Reservation.Car.Model}");

        Console.WriteLine($"Amount: {payment.Amount:F2} GEL");
        Console.WriteLine($"Method: {payment.Method}");
        Console.WriteLine($"Status: {payment.Status}");

        Console.WriteLine(
            $"Payment Date: {payment.PaymentDate?.ToString("yyyy-MM-dd HH:mm") ?? "Not paid"}");

        Console.WriteLine(
            $"Refund Date: {payment.RefundDate?.ToString("yyyy-MM-dd HH:mm") ?? "Not refunded"}");

        Console.WriteLine(
            $"Transaction Reference: {payment.TransactionReference ?? "N/A"}");

        Console.WriteLine("--------------------------------");
    }

    private void CompletePayment()
    {
        Console.Clear();
        Console.WriteLine("===== COMPLETE PAYMENT =====");

        int paymentId = ConsoleHelpers.GetInt("Payment ID");

        string reference = ConsoleHelpers.GetData(
            "Transaction reference (optional)");

        _paymentService.CompletePayment(
            paymentId,
            string.IsNullOrWhiteSpace(reference) ? null : reference);

        ConsoleHelpers.ShowSuccess(
            "Payment completed successfully.");
    }


    private void FailPayment()
    {
        Console.Clear();
        Console.WriteLine("===== FAIL PAYMENT =====");

        int paymentId = ConsoleHelpers.GetInt("Payment ID");

        string confirmation = ConsoleHelpers.GetData(
            "Are you sure you want to fail this payment? (yes/no)");

        if (!confirmation.Equals(
            "yes",
            StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Operation cancelled.");
            return;
        }

        _paymentService.FailPayment(paymentId);

        ConsoleHelpers.ShowSuccess(
            "Payment marked as failed.");
    }


    private void RefundPayment()
    {
        Console.Clear();
        Console.WriteLine("===== REFUND PAYMENT =====");

        int paymentId = ConsoleHelpers.GetInt("Payment ID");

        string confirmation = ConsoleHelpers.GetData(
            "Are you sure you want to refund this payment? (yes/no)");

        if (!confirmation.Equals(
            "yes",
            StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Refund cancelled.");
            return;
        }

        _paymentService.RefundPayment(paymentId);

        ConsoleHelpers.ShowSuccess(
            "Payment refunded successfully.");
    }



    private void ViewAllUsers()
    {
        Console.Clear();

        Console.WriteLine("===== ALL USERS =====");

        using var db = new Database();

        var users = db.Customers
            .AsNoTracking()
            .Where(c => c.Role == UserRole.User)
            .OrderBy(c => c.FullName)
            .ToList();

        if (users.Count == 0)
        {
            Console.WriteLine("No users found.");
            return;
        }

        foreach (var user in users)
        {
            Console.WriteLine("--------------------------------");
            Console.WriteLine($"ID: {user.Id}");
            Console.WriteLine($"Name: {user.FullName}");
            Console.WriteLine($"Email: {user.Email}");
            Console.WriteLine($"Active: {user.IsActive}");
            Console.WriteLine($"Email Verified: {user.IsEmailVerified}");
        }

        Console.WriteLine("--------------------------------");
    }
}
