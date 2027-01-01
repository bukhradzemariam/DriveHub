
using DriveHub.Helpers;
using DriveHub.Services;
using DriveHub.Domain.Enums;
using DriveHub.Common.Helpers;
using DriveHub.Data;
using Microsoft.EntityFrameworkCore;

namespace DriveHub.UI;

internal class MainAdminUI
{
    private readonly MainAdminService _mainAdminService = new();
    private readonly AuthService _authService = new();
    private readonly AnalyticsUI _analyticsUI = new();
    private readonly BranchUI _branchUI = new();
    private readonly ReservationService _reservationService = new();
    private readonly CarService _carService = new();

    private readonly CustomerService _customerService = new();
    private readonly CarCategoryService _carCategoryService = new();
    private readonly FeatureService _featureService = new();

    public void Show()
    {
        while (Auth.IsLoggedIn())
        {
            Console.Clear();

            var customer = Auth.GetCurrentCustomer();

            if (customer == null ||
                customer.Role != UserRole.MainAdmin)
            {
                ConsoleHelpers.ShowError("Access denied.");
                return;
            }

            Console.WriteLine("================================");
            Console.WriteLine("      DRIVEHUB MAIN ADMIN");
            Console.WriteLine("================================");
            Console.WriteLine($"Welcome, {customer.FullName}!");
            Console.WriteLine();

            Console.WriteLine("1. Create Admin");
            Console.WriteLine("2. View all admins");
            Console.WriteLine("3. Deactivate admin");
            Console.WriteLine("4. Activate admin");
            Console.WriteLine("5. View all users");
            Console.WriteLine("6. Delete user");
            Console.WriteLine("7. Deactivate user");
            Console.WriteLine("8. Activate user");
            Console.WriteLine("9. View all cars");
            Console.WriteLine("10. Add car");
            Console.WriteLine("11. Update car");
            Console.WriteLine("12. Delete car");
            Console.WriteLine("13. Search cars");
            Console.WriteLine("14. Search available cars by date");
            Console.WriteLine("15. Analytics");
            Console.WriteLine("16. Manage Branches");
            Console.WriteLine("17. View all reservations");
            Console.WriteLine("18. Confirm reservation");
            Console.WriteLine("19. View reservation details");
            Console.WriteLine("20. Manage Car Categories");
            Console.WriteLine("21. Manage Features");
            Console.WriteLine("22. Logout");
            Console.WriteLine("0. Exit");


            Console.WriteLine("================================");

            try
            {
                string choice = ConsoleHelpers.GetData("Choose");

                switch (choice)
                {
                    case "1":
                        CreateAdmin();
                        break;

                    case "2":
                        ViewAllAdmins();
                        break;

                    case "3":
                        ChangeAdminStatus(true);
                        break;

                    case "4":
                        ChangeAdminStatus(false);
                        break;

                    case "5":
                        ViewAllUsers();
                        break;

                    case "6":
                        DeleteUser();
                        break;


                    case "7":
                        DeactivateUser();
                        break;

                    case "8":
                        ActivateUser();
                        break;

                    case "9":
                        ViewAllCars();
                        break;

                    case "10":
                        AddCar();
                        break;

                    case "11":
                        UpdateCar();
                        break;

                    case "12":
                        DeleteCar();
                        break;

                    case "13":
                        SearchCars();
                        break;

                    case "14":
                        SearchAvailableCars();
                        break;

                    case "15":
                        _analyticsUI.Show();
                        break;

                    case "16":
                        _branchUI.Show();
                        break;

                    case "17":
                        ViewReservations();
                        break;

                    case "18":
                        ConfirmReservation();
                        break;

                    case "19":
                        ViewReservationDetails();
                        break;

                    case "20":
                        ManageCategories();
                        break;

                    case "21":
                        ManageFeatures();
                        break;

                    case "22":
                        _authService.Logout();
                        ConsoleHelpers.ShowSuccess("Logged out successfully.");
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


    private void CreateAdmin()
    {
        Console.Clear();
        Console.WriteLine("===== CREATE ADMIN =====");

        using var db = new Database();

        var branches = db.Branches
            .AsNoTracking()
            .OrderBy(b => b.Id)
            .ToList();

        if (branches.Count == 0)
        {
            ConsoleHelpers.ShowError(
                "No branches found. Create a branch first.");
            return;
        }

        Console.WriteLine("\n===== AVAILABLE BRANCHES =====");

        foreach (var branch in branches)
        {
            Console.WriteLine(
                $"ID: {branch.Id} | " +
                $"Name: {branch.Name} | " +
                $"City: {branch.City}");
        }

        int branchId = ConsoleHelpers.GetInt("Choose Branch ID");

        string fullName = ConsoleHelpers.GetData("Full name");
        string email = ConsoleHelpers.GetData("Email");
        string password = ConsoleHelpers.GetData("Password");
        string confirmPassword = ConsoleHelpers.GetData("Confirm password");

        var admin = _mainAdminService.CreateAdmin(
            fullName,
            email,
            password,
            confirmPassword,
            branchId);

        ConsoleHelpers.ShowSuccess(
            $"Admin {admin.FullName} created successfully!");
    }


    private void ViewAllAdmins()
    {
        Console.Clear();
        Console.WriteLine("===== ALL ADMINS =====");

        var admins = _mainAdminService.GetAllAdmins();

        if (admins.Count == 0)
        {
            Console.WriteLine("No admins found.");
            return;
        }

        foreach (var admin in admins)
        {
            Console.WriteLine("--------------------------------");

            Console.WriteLine($"ID: {admin.Id}");
            Console.WriteLine($"Name: {admin.FullName}");
            Console.WriteLine($"Email: {admin.Email}");
            Console.WriteLine(
                $"Branch: {admin.Branch?.Name ?? "Not assigned"}");
            Console.WriteLine(
                $"City: {admin.Branch?.City ?? "N/A"}");
            Console.WriteLine($"Active: {admin.IsActive}");
        }
    }


    private void ChangeAdminStatus(bool deactivate)
    {
        Console.Clear();

        Console.WriteLine(
            deactivate
                ? "===== DEACTIVATE ADMIN ====="
                : "===== ACTIVATE ADMIN =====");

        int adminId = ConsoleHelpers.GetInt("Admin ID");

        if (adminId <= 0)
        {
            ConsoleHelpers.ShowError("Invalid admin ID.");
            return;
        }

        if (deactivate)
        {
            _mainAdminService.DeactivateAdmin(adminId);

            ConsoleHelpers.ShowSuccess(
                "Admin deactivated successfully.");
        }
        else
        {
            _mainAdminService.ActivateAdmin(adminId);

            ConsoleHelpers.ShowSuccess(
                "Admin activated successfully.");
        }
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
            Console.WriteLine($"Verified: {user.IsEmailVerified}");
        }
    }


    private void DeleteUser()
    {
        Console.Clear();
        Console.WriteLine("===== DELETE USER =====");

        int userId = ConsoleHelpers.GetInt("User ID");

        if (userId <= 0)
        {
            ConsoleHelpers.ShowError("Invalid user ID.");
            return;
        }

        using var db = new Database();

        var user = db.Customers.FirstOrDefault(c =>
            c.Id == userId &&
            c.Role == UserRole.User);

        if (user == null)
        {
            ConsoleHelpers.ShowError("User was not found.");
            return;
        }

        Console.WriteLine($"Name: {user.FullName}");
        Console.WriteLine($"Email: {user.Email}");

        string confirmation = ConsoleHelpers.GetData(
            "Type YES to confirm deletion");

        if (!confirmation.Equals(
                "YES",
                StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Deletion cancelled.");
            return;
        }

        bool hasReservations = db.Reservations
            .Any(r => r.CustomerId == userId);

        if (hasReservations)
        {
            ConsoleHelpers.ShowError(
                "This user has reservation history. " +
                "Deletion is blocked. Deactivate the user instead.");
            return;
        }

        bool hasDriverProfile = db.DriverProfiles
            .Any(p => p.CustomerId == userId);

        if (hasDriverProfile)
        {
            ConsoleHelpers.ShowError(
                "This user has a driver profile. " +
                "Deletion is blocked. Deactivate the user instead.");
            return;
        }

        bool hasReviews = db.Reviews
            .Any(r => r.CustomerId == userId);

        if (hasReviews)
        {
            ConsoleHelpers.ShowError(
                "This user has reviews. " +
                "Deletion is blocked. Deactivate the user instead.");
            return;
        }

        bool hasFavorites = db.Favorites
            .Any(f => f.CustomerId == userId);

        if (hasFavorites)
        {
            ConsoleHelpers.ShowError(
                "This user has favorites. " +
                "Deletion is blocked. Deactivate the user instead.");
            return;
        }

        db.Customers.Remove(user);
        db.SaveChanges();

        ConsoleHelpers.ShowSuccess("User deleted successfully.");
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

        foreach (var car in cars)
        {
            Console.WriteLine("--------------------------------");

            Console.WriteLine($"ID: {car.Id}");
            Console.WriteLine($"Brand: {car.Brand}");
            Console.WriteLine($"Model: {car.Model}");
            Console.WriteLine($"Year: {car.Year}");
            Console.WriteLine($"License plate: {car.LicensePlate}");
            Console.WriteLine($"Price: {car.DailyPrice:F2} GEL/day");
            Console.WriteLine($"Branch ID: {car.BranchId}");
        }
    }


    private void AddCar()
    {
        Console.Clear();
        Console.WriteLine("===== ADD CAR =====");

        using var db = new Database();

        var branches = db.Branches
            .AsNoTracking()
            .OrderBy(b => b.Id)
            .ToList();

        if (branches.Count == 0)
        {
            ConsoleHelpers.ShowError(
                "No branches found. Create a branch first.");
            return;
        }

        var categories = db.CarCategories
            .AsNoTracking()
            .ToList();

        if (categories.Count == 0)
        {
            ConsoleHelpers.ShowError("No car categories found.");
            return;
        }

        Console.WriteLine("\n===== BRANCHES =====");

        foreach (var branch in branches)
        {
            Console.WriteLine(
                $"ID: {branch.Id} | {branch.Name} | {branch.City}");
        }

        Console.WriteLine("\n===== CATEGORIES =====");

        foreach (var category in categories)
        {
            Console.WriteLine(
                $"ID: {category.Id} | {category.Name}");
        }

        string brand = ConsoleHelpers.GetData("Brand");
        string model = ConsoleHelpers.GetData("Model");
        int year = ConsoleHelpers.GetInt("Year");
        string licensePlate = ConsoleHelpers.GetData("License plate");

        decimal dailyPrice = ConsoleHelpers.GetDecimal(
            "Daily price (GEL)");

        int categoryId = ConsoleHelpers.GetInt("Car category ID");
        int branchId = ConsoleHelpers.GetInt("Branch ID");

        _carService.CreateCar(
            brand,
            model,
            year,
            licensePlate,
            dailyPrice,
            categoryId,
            branchId);

        ConsoleHelpers.ShowSuccess("Car added successfully!");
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

        using var db = new Database();

        var categories = db.CarCategories
            .AsNoTracking()
            .ToList();

        var branches = db.Branches
            .AsNoTracking()
            .ToList();

        Console.WriteLine("\n===== CATEGORIES =====");

        foreach (var category in categories)
        {
            Console.WriteLine(
                $"ID: {category.Id} | {category.Name}");
        }

        Console.WriteLine("\n===== BRANCHES =====");

        foreach (var branch in branches)
        {
            Console.WriteLine(
                $"ID: {branch.Id} | {branch.Name} | {branch.City}");
        }

        Console.WriteLine("\n===== CURRENT CAR =====");

        Console.WriteLine($"{car.Brand} {car.Model}");
        Console.WriteLine($"Year: {car.Year}");
        Console.WriteLine($"Plate: {car.LicensePlate}");
        Console.WriteLine($"Price: {car.DailyPrice}");
        Console.WriteLine($"Category: {car.CarCategoryId}");
        Console.WriteLine($"Branch: {car.BranchId}");

        Console.WriteLine("\n===== NEW INFORMATION =====");

        string brand = ConsoleHelpers.GetData("Brand");
        string model = ConsoleHelpers.GetData("Model");
        int year = ConsoleHelpers.GetInt("Year");
        string licensePlate = ConsoleHelpers.GetData("License plate");

        decimal dailyPrice = ConsoleHelpers.GetDecimal(
            "Daily price");

        int categoryId = ConsoleHelpers.GetInt("Category ID");
        int branchId = ConsoleHelpers.GetInt("Branch ID");

        _carService.UpdateCar(
            carId,
            brand,
            model,
            year,
            licensePlate,
            dailyPrice,
            categoryId,
            branchId);

        ConsoleHelpers.ShowSuccess("Car updated successfully!");
    }


    private void DeleteCar()
    {
        Console.Clear();
        Console.WriteLine("===== DELETE CAR =====");

        int carId = ConsoleHelpers.GetInt("Car ID");

        var car = _carService.GetCarById(carId);

        if (car == null)
        {
            ConsoleHelpers.ShowError("Car not found.");
            return;
        }

        Console.WriteLine(
            $"{car.Brand} {car.Model} | {car.LicensePlate}");

        string confirmation = ConsoleHelpers.GetData(
            "Type YES to confirm deletion");

        if (!confirmation.Equals(
                "YES",
                StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Deletion cancelled.");
            return;
        }

        _carService.DeleteCar(carId);

        ConsoleHelpers.ShowSuccess("Car deleted successfully!");
    }


    private void SearchCars()
    {
        Console.Clear();
        Console.WriteLine("===== SEARCH CARS =====");

        string search = ConsoleHelpers.GetData(
            "Brand or model");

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


    private void SearchAvailableCars()
    {
        Console.Clear();
        Console.WriteLine("===== SEARCH AVAILABLE CARS =====");

        DateTime startDate = ConsoleHelpers.GetDate("Start date");
        DateTime endDate = ConsoleHelpers.GetDate("End date");

        if (startDate.Date < DateTime.Today)
        {
            ConsoleHelpers.ShowError("Start date cannot be in the past.");
            return;
        }

        if (endDate.Date <= startDate.Date)
        {
            ConsoleHelpers.ShowError("End date must be after start date.");
            return;
        }

        var cars = _carService.GetAvailableCars(startDate, endDate);

        if (cars.Count == 0)
        {
            Console.WriteLine("No available cars for these dates.");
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


    private void ViewReservations()
    {
        Console.Clear();
        Console.WriteLine("===== ALL RESERVATIONS =====");

        var reservations = _reservationService.GetAllReservations();

        if (reservations.Count == 0)
        {
            Console.WriteLine("No reservations found.");
            return;
        }

        foreach (var reservation in reservations)
        {
            Console.WriteLine("--------------------------------");

            Console.WriteLine($"ID: {reservation.Id}");
            Console.WriteLine($"Customer: {reservation.Customer.FullName}");
            Console.WriteLine($"Email: {reservation.Customer.Email}");
            Console.WriteLine(
                $"Car: {reservation.Car.Brand} {reservation.Car.Model}");
            Console.WriteLine($"Start: {reservation.StartDate:yyyy-MM-dd}");
            Console.WriteLine($"End: {reservation.EndDate:yyyy-MM-dd}");
            Console.WriteLine($"Status: {reservation.Status}");
            Console.WriteLine($"Total: {reservation.TotalPrice:F2} GEL");
        }
    }


    private void ConfirmReservation()
    {
        Console.Clear();
        Console.WriteLine("===== CONFIRM RESERVATION =====");

        int reservationId = ConsoleHelpers.GetInt("Reservation ID");

        _reservationService.ConfirmReservation(reservationId);

        ConsoleHelpers.ShowSuccess(
            "Reservation confirmed successfully.");
    }


    private void ViewReservationDetails()
    {
        Console.Clear();
        Console.WriteLine("===== RESERVATION DETAILS =====");

        int reservationId = ConsoleHelpers.GetInt("Reservation ID");

        var reservation = _reservationService.GetReservationById(
            reservationId);

        if (reservation == null)
        {
            ConsoleHelpers.ShowError("Reservation not found.");
            return;
        }

        Console.WriteLine("\n===== CUSTOMER INFORMATION =====");

        Console.WriteLine($"Customer ID: {reservation.Customer.Id}");
        Console.WriteLine($"Full Name: {reservation.Customer.FullName}");
        Console.WriteLine($"Email: {reservation.Customer.Email}");

        Console.WriteLine("\n===== CAR INFORMATION =====");

        Console.WriteLine($"Car ID: {reservation.Car.Id}");
        Console.WriteLine($"Brand: {reservation.Car.Brand}");
        Console.WriteLine($"Model: {reservation.Car.Model}");
        Console.WriteLine($"Year: {reservation.Car.Year}");
        Console.WriteLine($"License Plate: {reservation.Car.LicensePlate}");

        Console.WriteLine("\n===== BOOKING INFORMATION =====");

        Console.WriteLine($"Reservation ID: {reservation.Id}");
        Console.WriteLine($"Start Date: {reservation.StartDate:yyyy-MM-dd}");
        Console.WriteLine($"End Date: {reservation.EndDate:yyyy-MM-dd}");
        Console.WriteLine(
            $"Daily Price: {reservation.DailyPriceAtBooking:F2} GEL");
        Console.WriteLine(
            $"Total Price: {reservation.TotalPrice:F2} GEL");
        Console.WriteLine($"Status: {reservation.Status}");
    }



    private void DeactivateUser()
    {
        Console.Clear();
        Console.WriteLine("===== DEACTIVATE USER =====");

        int userId = ConsoleHelpers.GetInt("User ID");

        var user = _customerService.GetCustomerById(userId);

        if (user == null || user.Role != UserRole.User)
        {
            ConsoleHelpers.ShowError("User was not found.");
            return;
        }

        Console.WriteLine($"Name: {user.FullName}");
        Console.WriteLine($"Email: {user.Email}");
        Console.WriteLine($"Active: {user.IsActive}");

        if (!user.IsActive)
        {
            Console.WriteLine("User is already inactive.");
            return;
        }

        string confirmation = ConsoleHelpers.GetData(
            "Type YES to deactivate this user");

        if (!confirmation.Equals(
            "YES",
            StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Operation cancelled.");
            return;
        }

        _customerService.DeactivateCustomer(userId);

        ConsoleHelpers.ShowSuccess(
            "User deactivated successfully.");
    }


    private void ActivateUser()
    {
        Console.Clear();
        Console.WriteLine("===== ACTIVATE USER =====");

        int userId = ConsoleHelpers.GetInt("User ID");

        var user = _customerService.GetCustomerById(userId);

        if (user == null || user.Role != UserRole.User)
        {
            ConsoleHelpers.ShowError("User was not found.");
            return;
        }

        Console.WriteLine($"Name: {user.FullName}");
        Console.WriteLine($"Email: {user.Email}");
        Console.WriteLine($"Active: {user.IsActive}");

        if (user.IsActive)
        {
            Console.WriteLine("User is already active.");
            return;
        }

        string confirmation = ConsoleHelpers.GetData(
            "Type YES to activate this user");

        if (!confirmation.Equals(
            "YES",
            StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Operation cancelled.");
            return;
        }

        _customerService.ActivateCustomer(userId);

        ConsoleHelpers.ShowSuccess(
            "User activated successfully.");
    }


    private void ManageCategories()
    {
        while (true)
        {
            Console.Clear();

            Console.WriteLine("===== CATEGORY MANAGEMENT =====");
            Console.WriteLine("1. View all categories");
            Console.WriteLine("2. Get category by ID");
            Console.WriteLine("3. Create category");
            Console.WriteLine("4. Update category");
            Console.WriteLine("5. Delete category");
            Console.WriteLine("6. Search categories");
            Console.WriteLine("7. Count categories");
            Console.WriteLine("0. Back");

            try
            {
                string choice = ConsoleHelpers.GetData("Choose");

                switch (choice)
                {
                    case "1":
                        {
                            var categories = _carCategoryService.GetAllCategories();

                            foreach (var category in categories)
                                Console.WriteLine(
                                    $"{category.Id} | {category.Name} | {category.Description}");

                            break;
                        }

                    case "2":
                        {
                            int id = ConsoleHelpers.GetInt("Category ID");

                            var category = _carCategoryService.GetCategoryById(id);

                            if (category == null)
                                Console.WriteLine("Category not found.");
                            else
                                Console.WriteLine(
                                    $"{category.Id} | {category.Name} | {category.Description}");

                            break;
                        }

                    case "3":
                        {
                            string name = ConsoleHelpers.GetData("Category name");
                            string description = ConsoleHelpers.GetData("Description");

                            _carCategoryService.CreateCategory(name, description);

                            ConsoleHelpers.ShowSuccess("Category created.");
                            break;
                        }

                    case "4":
                        {
                            int id = ConsoleHelpers.GetInt("Category ID");
                            string name = ConsoleHelpers.GetData("New name");
                            string description = ConsoleHelpers.GetData("New description");

                            _carCategoryService.UpdateCategory(id, name, description);

                            ConsoleHelpers.ShowSuccess("Category updated.");
                            break;
                        }

                    case "5":
                        {
                            int id = ConsoleHelpers.GetInt("Category ID");

                            _carCategoryService.DeleteCategory(id);

                            ConsoleHelpers.ShowSuccess("Category deleted.");
                            break;
                        }

                    case "6":
                        {
                            string search = ConsoleHelpers.GetData("Search");

                            var results = _carCategoryService.SearchCategories(search);

                            foreach (var category in results)
                                Console.WriteLine($"{category.Id} | {category.Name}");

                            break;
                        }

                    case "7":
                        Console.WriteLine(
                            $"Total categories: {_carCategoryService.CountCategories()}");
                        break;

                    case "0":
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



private void ManageFeatures()
    {
        while (true)
        {
            Console.Clear();

            Console.WriteLine("===== FEATURE MANAGEMENT =====");
            Console.WriteLine("1. View all features");
            Console.WriteLine("2. Get feature by ID");
            Console.WriteLine("3. Create feature");
            Console.WriteLine("4. Update feature");
            Console.WriteLine("5. Delete feature");
            Console.WriteLine("6. Search features");
            Console.WriteLine("7. Add feature to car");
            Console.WriteLine("8. Remove feature from car");
            Console.WriteLine("9. View car features");
            Console.WriteLine("0. Back");

            try
            {
                string choice = ConsoleHelpers.GetData("Choose");

                switch (choice)
                {
                    case "1":
                        {
                            var features = _featureService.GetAllFeatures();

                            foreach (var feature in features)
                                Console.WriteLine($"{feature.Id} | {feature.Name}");

                            break;
                        }

                    case "2":
                        {
                            int id = ConsoleHelpers.GetInt("Feature ID");

                            var feature = _featureService.GetFeatureById(id);

                            if (feature == null)
                                Console.WriteLine("Feature not found.");
                            else
                                Console.WriteLine($"{feature.Id} | {feature.Name}");

                            break;
                        }

                    case "3":
                        {
                            string name = ConsoleHelpers.GetData("Feature name");

                            _featureService.CreateFeature(name);

                            ConsoleHelpers.ShowSuccess("Feature created.");
                            break;
                        }

                    case "4":
                        {
                            int id = ConsoleHelpers.GetInt("Feature ID");
                            string name = ConsoleHelpers.GetData("New name");

                            _featureService.UpdateFeature(id, name);

                            ConsoleHelpers.ShowSuccess("Feature updated.");
                            break;
                        }

                    case "5":
                        {
                            int id = ConsoleHelpers.GetInt("Feature ID");

                            _featureService.DeleteFeature(id);

                            ConsoleHelpers.ShowSuccess("Feature deleted.");
                            break;
                        }

                    case "6":
                        {
                            string search = ConsoleHelpers.GetData("Search");

                            var results = _featureService.SearchFeatures(search);

                            foreach (var feature in results)
                                Console.WriteLine($"{feature.Id} | {feature.Name}");

                            break;
                        }

                    case "7":
                        {
                            int carId = ConsoleHelpers.GetInt("Car ID");
                            int featureId = ConsoleHelpers.GetInt("Feature ID");

                            _featureService.AddFeatureToCar(carId, featureId);

                            ConsoleHelpers.ShowSuccess("Feature added to car.");
                            break;
                        }

                    case "8":
                        {
                            int carId = ConsoleHelpers.GetInt("Car ID");
                            int featureId = ConsoleHelpers.GetInt("Feature ID");

                            _featureService.RemoveFeatureFromCar(carId, featureId);

                            ConsoleHelpers.ShowSuccess("Feature removed from car.");
                            break;
                        }

                    case "9":
                        {
                            int carId = ConsoleHelpers.GetInt("Car ID");

                            var features = _featureService.GetFeaturesByCar(carId);

                            foreach (var feature in features)
                                Console.WriteLine($"{feature.Id} | {feature.Name}");

                            break;
                        }

                    case "0":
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

}



