
using DriveHub.Services;
using DriveHub.Common.Helpers;
using DriveHub.Domain.Entities;

namespace DriveHub.UI;

internal class CarUI
{
    private readonly CarService _carService = new();

    public void Show()
    {
        while (true)
        {
            Console.Clear();

            Console.WriteLine("================================");
            Console.WriteLine("          DRIVEHUB CARS");
            Console.WriteLine("================================");
            Console.WriteLine("1. View all cars");
            Console.WriteLine("2. Search cars");
            Console.WriteLine("3. Sort cars by price");
            Console.WriteLine("4. Search available cars by date");
            Console.WriteLine("0. Back");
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
            ConsoleHelpers.ShowError("Search field cannot be empty.");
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

        bool ascending = choice == "1";

        var cars = _carService.SortCarsByPrice(ascending);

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

        DateTime startDate = ConsoleHelpers.GetDate("Start date");
        DateTime endDate = ConsoleHelpers.GetDate("End date");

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


    private static void DisplayCars(IEnumerable<Car> cars)
    {
        foreach (var car in cars)
        {
            Console.WriteLine("--------------------------------");

            Console.WriteLine($"ID: {car.Id}");
            Console.WriteLine($"Brand: {car.Brand}");
            Console.WriteLine($"Model: {car.Model}");
            Console.WriteLine($"Year: {car.Year}");
            Console.WriteLine($"Price: {car.DailyPrice:F2} GEL/day");

            Console.WriteLine("--------------------------------");
        }
    }
}
