
using DriveHub.Services;
using DriveHub.Helpers;
using DriveHub.Common.Helpers;
using DriveHub.Domain.Enums;

namespace DriveHub.UI;

internal class CustomerUI
{
    private readonly CarService _carService = new();
    private readonly AuthService _authService = new();
    private readonly ReservationService _reservationService = new();
    private readonly PaymentService _paymentService = new();

    private readonly FavoriteService _favoriteService = new();
    private readonly ReviewService _reviewService = new();
    private readonly DriverProfileService _driverProfileService = new();

    private readonly CustomerService _customerService = new();

    public void Show()
    {
        while (Auth.IsLoggedIn())
        {
            Console.Clear();

            var customer = Auth.GetCurrentCustomer();

            if (customer == null)
                return;

            Console.WriteLine("================================");
            Console.WriteLine("       DRIVEHUB CUSTOMER");
            Console.WriteLine("================================");
            Console.WriteLine($"Welcome, {customer.FullName}!");
            Console.WriteLine();
            Console.WriteLine("1. View cars");
            Console.WriteLine("2. Search cars");
            Console.WriteLine("3. Sort cars by price");
            Console.WriteLine("4. Search available cars by date");
            Console.WriteLine("5. Create reservation");
            Console.WriteLine("6. View my reservations");
            Console.WriteLine("7. Cancel reservation");
            Console.WriteLine("8. Pay for reservation");
            Console.WriteLine("9. Manage favorites");
            Console.WriteLine("10. Manage reviews");
            Console.WriteLine("11. Manage driver profile");
            Console.WriteLine("12. View my payments");
            Console.WriteLine("13. View car details");
            Console.WriteLine("14. View car reviews");
            Console.WriteLine("15. Edit my profile");
            Console.WriteLine("16. Change password");
            Console.WriteLine("17. Logout");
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
                        SortCars();
                        break;

                    case "4":
                        SearchAvailableCars();
                        break;

                    case "5":
                        CreateReservation();
                        break;

                    case "6":
                        ViewMyReservations();
                        break;

                    case "7":
                        CancelReservation();
                        break;

                    case "8":
                        PayForReservation();
                        break;

                    case "9":
                        ManageFavorites();
                        break;

                    case "10":
                        ManageReviews();
                        break;

                    case "11":
                        ManageDriverProfile();
                        break;
                    case "12":
                        ViewMyPayments();
                        break;

                    case "13":
                        ViewCarDetails();
                        break;

                    case "14":
                        ViewCarReviews();
                        break;

                    case "15":
                        EditMyProfile();
                        break;

                    case "16":
                        ChangePassword();
                        break;

                    case "17":
                        _authService.Logout();
                        ConsoleHelpers.ShowSuccess("Logged out successfully.");
                        return;

                    case "0":
                        Environment.Exit(0);
                        return;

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

        Console.WriteLine("===== ALL CARS =====");

        var cars = _carService.GetAllCars();

        if (cars.Count == 0)
        {
            Console.WriteLine("No cars found.");
            return;
        }

        DisplayCars(cars);
    }

    private void SearchCars()
    {
        Console.Clear();

        Console.WriteLine("===== SEARCH CARS =====");

        string search = ConsoleHelpers.GetData("Brand or model");

        if (string.IsNullOrWhiteSpace(search))
        {
            ConsoleHelpers.ShowError(
                "Search field cannot be empty.");
            return;
        }

        var cars = _carService.SearchCars(search);

        Console.WriteLine("\n===== SEARCH RESULTS =====");

        if (cars.Count == 0)
        {
            Console.WriteLine("No cars found.");
            return;
        }

        DisplayCars(cars);
    }

    private void SortCars()
    {
        Console.Clear();

        Console.WriteLine("===== SORT CARS =====");
        Console.WriteLine("1. Price: Low to High");
        Console.WriteLine("2. Price: High to Low");

        string choice = ConsoleHelpers.GetData("Choose sorting order");

        if (choice != "1" && choice != "2")
        {
            ConsoleHelpers.ShowError("Invalid choice.");
            return;
        }

        bool descending = choice == "2";

        var cars = _carService.SortCarsByPrice(descending);

        Console.WriteLine("\n===== SORTED CARS =====");

        if (cars.Count == 0)
        {
            Console.WriteLine("No cars found.");
            return;
        }

        DisplayCars(cars);
    }

    private void SearchAvailableCars()
    {
        Console.Clear();

        Console.WriteLine("===== SEARCH AVAILABLE CARS =====");

        DateTime startDate = ConsoleHelpers.GetDate(
            "Start date (yyyy-MM-dd)");

        DateTime endDate = ConsoleHelpers.GetDate(
            "End date (yyyy-MM-dd)");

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
            startDate,
            endDate);

        Console.WriteLine("\n===== AVAILABLE CARS =====");

        if (cars.Count == 0)
        {
            Console.WriteLine(
                "No available cars for these dates.");
            return;
        }

        DisplayCars(cars);
    }

    private static void DisplayCars(
        IEnumerable<DriveHub.Domain.Entities.Car> cars)
    {
        foreach (var car in cars)
        {
            Console.WriteLine("--------------------------------");
            Console.WriteLine($"ID: {car.Id}");
            Console.WriteLine($"Brand: {car.Brand}");
            Console.WriteLine($"Model: {car.Model}");
            Console.WriteLine($"Year: {car.Year}");
            Console.WriteLine($"Price: {car.DailyPrice:F2} GEL/day");
            Console.WriteLine(
                $"Branch: {car.Branch?.Name ?? "Not assigned"}");
            Console.WriteLine(
                $"City: {car.Branch?.City ?? "Not assigned"}");
            Console.WriteLine("--------------------------------");
        }
    }

    private void CreateReservation()
    {
        Console.Clear();

        Console.WriteLine("===== CREATE RESERVATION =====");

        var customerId = Auth.GetCurrentCustomerId();

        if (customerId == null)
        {
            ConsoleHelpers.ShowError("Please log in first.");
            return;
        }

        int carId = ConsoleHelpers.GetInt("Car ID");

        DateTime startDate = ConsoleHelpers.GetDate(
            "Start date (yyyy-MM-dd)");

        DateTime endDate = ConsoleHelpers.GetDate(
            "End date (yyyy-MM-dd)");

        _reservationService.CreateReservation(
            customerId.Value,
            carId,
            startDate,
            endDate);

        ConsoleHelpers.ShowSuccess(
            "Reservation created successfully. It is waiting for confirmation.");
    }

    private void ViewMyReservations()
    {
        Console.Clear();

        Console.WriteLine("===== MY RESERVATIONS =====");

        var customerId = Auth.GetCurrentCustomerId();

        if (customerId == null)
        {
            ConsoleHelpers.ShowError("Please log in first.");
            return;
        }

        var reservations = _reservationService
            .GetReservationsByCustomer(customerId.Value);

        if (reservations.Count == 0)
        {
            Console.WriteLine("You have no reservations.");
            return;
        }

        foreach (var reservation in reservations)
        {
            Console.WriteLine("--------------------------------");
            Console.WriteLine($"ID: {reservation.Id}");
            Console.WriteLine(
                $"Car: {reservation.Car.Brand} {reservation.Car.Model}");
            Console.WriteLine(
                $"Start: {reservation.StartDate:yyyy-MM-dd}");
            Console.WriteLine(
                $"End: {reservation.EndDate:yyyy-MM-dd}");
            Console.WriteLine($"Status: {reservation.Status}");
            Console.WriteLine(
                $"Total: {reservation.TotalPrice:F2} GEL");
            Console.WriteLine("--------------------------------");
        }
    }

    private void CancelReservation()
    {
        Console.Clear();

        Console.WriteLine("===== CANCEL RESERVATION =====");

        var customerId = Auth.GetCurrentCustomerId();

        if (customerId == null)
        {
            ConsoleHelpers.ShowError("Please log in first.");
            return;
        }

        int reservationId = ConsoleHelpers.GetInt("Reservation ID");

        string confirmation = ConsoleHelpers.GetData(
            "Type YES to confirm cancellation");

        if (!confirmation.Equals(
            "YES",
            StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Cancellation aborted.");
            return;
        }

        _reservationService.CancelReservation(
            reservationId,
            customerId.Value);

        ConsoleHelpers.ShowSuccess(
            "Reservation cancelled successfully.");
    }

    private void PayForReservation()
    {
        Console.Clear();

        Console.WriteLine("===== PAY FOR RESERVATION =====");

        var customerId = Auth.GetCurrentCustomerId();

        if (customerId == null)
        {
            ConsoleHelpers.ShowError("You must be logged in.");
            return;
        }

        int reservationId = ConsoleHelpers.GetInt(
            "Enter reservation ID");

        var reservation = _reservationService
            .GetReservationsByCustomer(customerId.Value)
            .FirstOrDefault(r => r.Id == reservationId);

        if (reservation == null)
        {
            ConsoleHelpers.ShowError(
                "Reservation not found for your account.");
            return;
        }

        if (reservation.Status != ReservationStatus.Confirmed)
        {
            ConsoleHelpers.ShowError(
                "Only confirmed reservations can be paid.");
            return;
        }

        var methods = Enum.GetValues<PaymentMethod>();

        Console.WriteLine("\nChoose payment method:");

        for (int i = 0; i < methods.Length; i++)
        {
            Console.WriteLine($"{i + 1}. {methods[i]}");
        }

        int choice = ConsoleHelpers.GetInt("Your choice");

        if (choice < 1 || choice > methods.Length)
        {
            ConsoleHelpers.ShowError("Invalid payment method.");
            return;
        }

        var method = methods[choice - 1];

        _paymentService.CreatePayment(
            reservationId,
            reservation.TotalPrice,
            method);

        ConsoleHelpers.ShowSuccess(
            $"Payment created. Amount: {reservation.TotalPrice:F2} GEL. Status: Pending.");
    }


    private void ManageFavorites()
    {
        Console.Clear();

        Console.WriteLine("===== MANAGE FAVORITES =====");
        Console.WriteLine("1. Add car to favorites");
        Console.WriteLine("2. View my favorites");
        Console.WriteLine("3. Remove car from favorites");

        string choice = ConsoleHelpers.GetData("Choose");

        int? customerId = Auth.GetCurrentCustomerId();

        if (customerId == null)
        {
            ConsoleHelpers.ShowError("Please log in first.");
            return;
        }

        switch (choice)
        {
            case "1":
                {
                    Console.Clear();

                    Console.WriteLine("===== ADD FAVORITE =====");

                    int carId = ConsoleHelpers.GetInt("Car ID");

                    _favoriteService.AddFavorite(
                        customerId.Value,
                        carId);

                    ConsoleHelpers.ShowSuccess(
                        "Car added to favorites successfully.");

                    break;
                }

            case "2":
                {
                    Console.Clear();

                    Console.WriteLine("===== MY FAVORITES =====");

                    var favorites = _favoriteService
                        .GetFavoritesByCustomer(customerId.Value);

                    if (favorites.Count == 0)
                    {
                        Console.WriteLine("You have no favorite cars.");
                        break;
                    }

                    foreach (var favorite in favorites)
                    {
                        Console.WriteLine("--------------------------------");
                        Console.WriteLine($"Car ID: {favorite.CarId}");
                        Console.WriteLine(
                            $"Brand: {favorite.Car.Brand}");
                        Console.WriteLine(
                            $"Model: {favorite.Car.Model}");
                        Console.WriteLine(
                            $"Year: {favorite.Car.Year}");
                        Console.WriteLine(
                            $"Price: {favorite.Car.DailyPrice:F2} GEL/day");
                        Console.WriteLine("--------------------------------");
                    }

                    break;
                }

            case "3":
                {
                    Console.Clear();

                    Console.WriteLine("===== REMOVE FAVORITE =====");

                    int carId = ConsoleHelpers.GetInt("Car ID");

                    _favoriteService.RemoveFavorite(
                        customerId.Value,
                        carId);

                    ConsoleHelpers.ShowSuccess(
                        "Car removed from favorites successfully.");

                    break;
                }

            default:
                ConsoleHelpers.ShowError("Invalid choice.");
                break;
        }
    }



    private void ManageReviews()
    {
        Console.Clear();

        Console.WriteLine("===== MANAGE REVIEWS =====");
        Console.WriteLine("1. Add review");
        Console.WriteLine("2. View reviews by car");
        Console.WriteLine("3. Update my review");
        Console.WriteLine("4. Delete my review");

        string choice = ConsoleHelpers.GetData("Choose");

        int? customerId = Auth.GetCurrentCustomerId();

        if (customerId == null)
        {
            ConsoleHelpers.ShowError("Please log in first.");
            return;
        }

        switch (choice)
        {
            case "1":
                {
                    Console.Clear();

                    Console.WriteLine("===== ADD REVIEW =====");

                    int reservationId =
                        ConsoleHelpers.GetInt("Reservation ID");

                    int rating =
                        ConsoleHelpers.GetInt("Rating (1-5)");

                    string comment =
                        ConsoleHelpers.GetData("Comment");

                    _reviewService.CreateReview(
                        customerId.Value,
                        reservationId,
                        rating,
                        comment);

                    ConsoleHelpers.ShowSuccess(
                        "Review added successfully.");

                    break;
                }

            case "2":
                {
                    Console.Clear();

                    Console.WriteLine("===== VIEW REVIEWS BY CAR =====");

                    int carId = ConsoleHelpers.GetInt("Car ID");

                    var reviews = _reviewService.GetReviewsByCar(carId);

                    if (reviews.Count == 0)
                    {
                        Console.WriteLine("No reviews found.");
                        break;
                    }

                    foreach (var review in reviews)
                    {
                        Console.WriteLine("--------------------------------");
                        Console.WriteLine($"Review ID: {review.Id}");
                        Console.WriteLine($"Customer: {review.Customer.FullName}");
                        Console.WriteLine($"Rating: {review.Rating}/5");
                        Console.WriteLine($"Comment: {review.Comment}");
                        Console.WriteLine($"Date: {review.CreatedAt}");
                        Console.WriteLine("--------------------------------");
                    }

                    double average =
                        _reviewService.GetAverageRating(carId);

                    Console.WriteLine($"Average rating: {average:F2}/5");

                    break;
                }

            case "3":
                {
                    Console.Clear();

                    Console.WriteLine("===== UPDATE REVIEW =====");

                    int reviewId =
                        ConsoleHelpers.GetInt("Review ID");

                    int rating =
                        ConsoleHelpers.GetInt("New rating (1-5)");

                    string comment =
                        ConsoleHelpers.GetData("New comment");

                    _reviewService.UpdateReview(
                        reviewId,
                        customerId.Value,
                        rating,
                        comment);

                    ConsoleHelpers.ShowSuccess(
                        "Review updated successfully.");

                    break;
                }

            case "4":
                {
                    Console.Clear();

                    Console.WriteLine("===== DELETE REVIEW =====");

                    int reviewId =
                        ConsoleHelpers.GetInt("Review ID");

                    string confirmation = ConsoleHelpers.GetData(
                        "Type YES to confirm deletion");

                    if (!confirmation.Equals(
                        "YES",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        Console.WriteLine("Deletion cancelled.");
                        break;
                    }

                    _reviewService.DeleteReview(
                        reviewId,
                        customerId.Value);

                    ConsoleHelpers.ShowSuccess(
                        "Review deleted successfully.");

                    break;
                }

            default:
                ConsoleHelpers.ShowError("Invalid choice.");
                break;
        }
    }


    private void ManageDriverProfile()
    {
        int? customerId = Auth.GetCurrentCustomerId();

        if (customerId == null)
        {
            ConsoleHelpers.ShowError("Please log in first.");
            return;
        }

        Console.Clear();
        Console.WriteLine("===== DRIVER PROFILE =====");
        Console.WriteLine("1. View my driver profile");
        Console.WriteLine("2. Create driver profile");
        Console.WriteLine("3. Update driver profile");
        Console.WriteLine("4. Delete driver profile");

        string choice = ConsoleHelpers.GetData("Choose");

        switch (choice)
        {
            case "1":
                {
                    var profile = _driverProfileService
                        .GetDriverProfileByCustomerId(customerId.Value);

                    if (profile == null)
                    {
                        Console.WriteLine("Driver profile not found.");
                        break;
                    }

                    Console.WriteLine($"Profile ID: {profile.Id}");
                    Console.WriteLine($"License Number: {profile.LicenseNumber}");
                    Console.WriteLine($"License Issued At: {profile.LicenseIssuedAt}");
                    break;
                }

            case "2":
                {
                    string licenseNumber =
                        ConsoleHelpers.GetData("License number");

                    DateTime issuedAt =
                        DateTime.Parse(ConsoleHelpers.GetData(
                            "License issue date (yyyy-MM-dd)"));

                    _driverProfileService.CreateDriverProfile(
                        customerId.Value,
                        licenseNumber,
                        issuedAt);

                    ConsoleHelpers.ShowSuccess("Driver profile created successfully.");
                    break;
                }

            case "3":
                {
                    string licenseNumber =
                        ConsoleHelpers.GetData("New license number");

                    DateTime issuedAt =
                        DateTime.Parse(ConsoleHelpers.GetData(
                            "New license issue date (yyyy-MM-dd)"));

                    _driverProfileService.UpdateDriverProfile(
                        customerId.Value,
                        licenseNumber,
                        issuedAt);

                    ConsoleHelpers.ShowSuccess("Driver profile updated successfully.");
                    break;
                }

            case "4":
                {
                    _driverProfileService.DeleteDriverProfile(customerId.Value);

                    ConsoleHelpers.ShowSuccess("Driver profile deleted successfully.");
                    break;
                }

            default:
                ConsoleHelpers.ShowError("Invalid choice.");
                break;
        }
    }

    private void ViewMyPayments()
    {
        Console.Clear();
        Console.WriteLine("===== MY PAYMENTS =====");

        int? customerId = Auth.GetCurrentCustomerId();

        if (customerId == null)
        {
            ConsoleHelpers.ShowError("Please log in first.");
            return;
        }

        var reservations = _reservationService
            .GetReservationsByCustomer(customerId.Value);

        bool hasPayments = false;

        foreach (var reservation in reservations)
        {
            var payments = _paymentService
                .GetPaymentsByReservation(reservation.Id);

            foreach (var payment in payments)
            {
                hasPayments = true;

                Console.WriteLine("--------------------------------");
                Console.WriteLine($"Payment ID: {payment.Id}");
                Console.WriteLine($"Reservation ID: {payment.ReservationId}");
                Console.WriteLine($"Amount: {payment.Amount:F2} GEL");
                Console.WriteLine($"Method: {payment.Method}");
                Console.WriteLine($"Status: {payment.Status}");
                Console.WriteLine($"Payment Date: {payment.PaymentDate}");
                Console.WriteLine($"Refund Date: {payment.RefundDate}");
                Console.WriteLine("--------------------------------");
            }
        }

        if (!hasPayments)
            Console.WriteLine("You have no payments.");
    }

    private void ViewCarDetails()
    {
        Console.Clear();
        Console.WriteLine("===== CAR DETAILS =====");

        int carId = ConsoleHelpers.GetInt("Enter Car ID");

        var car = _carService.GetCarById(carId);

        if (car == null)
        {
            ConsoleHelpers.ShowError("Car was not found.");
            return;
        }

        Console.WriteLine("--------------------------------");
        Console.WriteLine($"ID: {car.Id}");
        Console.WriteLine($"Brand: {car.Brand}");
        Console.WriteLine($"Model: {car.Model}");
        Console.WriteLine($"Year: {car.Year}");
        Console.WriteLine($"License Plate: {car.LicensePlate}");
        Console.WriteLine($"Daily Price: {car.DailyPrice:F2} GEL");
        Console.WriteLine($"Category: {car.CarCategory.Name}");
        Console.WriteLine($"Branch: {car.Branch.Name}");
        Console.WriteLine("--------------------------------");
    }


    private void ViewCarReviews()
    {
        Console.Clear();
        Console.WriteLine("===== CAR REVIEWS =====");

        int carId = ConsoleHelpers.GetInt("Enter Car ID");

        var reviews = _reviewService.GetReviewsByCar(carId);

        if (reviews.Count == 0)
        {
            Console.WriteLine("No reviews found.");
        }
        else
        {
            foreach (var review in reviews)
            {
                Console.WriteLine("--------------------------------");
                Console.WriteLine($"Customer: {review.Customer.FullName}");
                Console.WriteLine($"Rating: {review.Rating}/5");
                Console.WriteLine($"Comment: {review.Comment}");
                Console.WriteLine($"Date: {review.CreatedAt}");
                Console.WriteLine("--------------------------------");
            }
        }

        double average = _reviewService.GetAverageRating(carId);

        Console.WriteLine($"Average Rating: {average:F2}/5");
    }


    private void EditMyProfile()
    {
        Console.Clear();
        Console.WriteLine("===== EDIT MY PROFILE =====");

        int? customerId = Auth.GetCurrentCustomerId();

        if (customerId == null)
        {
            ConsoleHelpers.ShowError("Please log in first.");
            return;
        }

        var customer = Auth.GetCurrentCustomer();

        Console.WriteLine($"Current Name: {customer.FullName}");
        Console.WriteLine($"Current Email: {customer.Email}");

        string fullName = ConsoleHelpers.GetData("New Full Name");
        string email = ConsoleHelpers.GetData("New Email");

        _customerService.UpdateCustomerProfile(
            customerId.Value,
            fullName,
            email);

        ConsoleHelpers.ShowSuccess("Profile updated successfully.");

        if (!email.Trim().Equals(
            customer.Email,
            StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Your email changed. Please log in again.");
        }
    }

    private void ChangePassword()
    {
        Console.Clear();
        Console.WriteLine("===== CHANGE PASSWORD =====");

        int? customerId = Auth.GetCurrentCustomerId();

        if (customerId == null)
        {
            ConsoleHelpers.ShowError("Please log in first.");
            return;
        }

        string currentPassword =
            ConsoleHelpers.GetData("Current Password");

        string newPassword =
            ConsoleHelpers.GetData("New Password");

        string confirmPassword =
            ConsoleHelpers.GetData("Confirm New Password");

        _customerService.ChangePassword(
            customerId.Value,
            currentPassword,
            newPassword,
            confirmPassword);

        ConsoleHelpers.ShowSuccess("Password changed successfully.");
    }
}
