
using DriveHub.Services;
using DriveHub.Helpers;
using DriveHub.Common.Helpers;

namespace DriveHub.UI;

internal class ReservationUI
{
    private readonly ReservationService _reservationService = new();

    public void Show()
    {
        while (Auth.IsLoggedIn())
        {
            Console.Clear();

            Console.WriteLine("================================");
            Console.WriteLine("       DRIVEHUB RESERVATIONS");
            Console.WriteLine("================================");
            Console.WriteLine("1. Create reservation");
            Console.WriteLine("2. View my reservations");
            Console.WriteLine("3. Cancel reservation");
            Console.WriteLine("0. Back");
            Console.WriteLine("================================");

            try
            {
                string choice = ConsoleHelpers.GetData("Choose");

                switch (choice)
                {
                    case "1":
                        CreateReservation();
                        break;

                    case "2":
                        ViewMyReservations();
                        break;

                    case "3":
                        CancelReservation();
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

    private void CreateReservation()
    {
        Console.Clear();

        Console.WriteLine("===== CREATE RESERVATION =====");

        int customerId = GetCurrentCustomerId();

        int carId = ConsoleHelpers.GetInt("Car ID");

        DateTime startDate = ConsoleHelpers.GetDate("Start date");
        DateTime endDate = ConsoleHelpers.GetDate("End date");

        _reservationService.CreateReservation(
            customerId,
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

        int customerId = GetCurrentCustomerId();

        var reservations =
            _reservationService.GetReservationsByCustomer(customerId);

        if (reservations.Count == 0)
        {
            Console.WriteLine("You have no reservations.");
            return;
        }

        foreach (var reservation in reservations)
        {
            Console.WriteLine("----------------------------");
            Console.WriteLine($"Reservation ID: {reservation.Id}");
            Console.WriteLine(
                $"Car: {reservation.Car.Brand} {reservation.Car.Model}");
            Console.WriteLine(
                $"Start date: {reservation.StartDate:dd/MM/yyyy}");
            Console.WriteLine(
                $"End date: {reservation.EndDate:dd/MM/yyyy}");
            Console.WriteLine(
                $"Total price: {reservation.TotalPrice:F2} GEL");
            Console.WriteLine($"Status: {reservation.Status}");
            Console.WriteLine("----------------------------");
        }
    }

    private void CancelReservation()
    {
        Console.Clear();

        Console.WriteLine("===== CANCEL RESERVATION =====");

        int customerId = GetCurrentCustomerId();

        int reservationId = ConsoleHelpers.GetInt("Reservation ID");

        string confirmation = ConsoleHelpers.GetData(
            "Type YES to confirm cancellation");

        if (!confirmation.Equals(
            "YES",
            StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Cancellation cancelled.");
            return;
        }

        _reservationService.CancelReservation(
            reservationId,
            customerId);

        ConsoleHelpers.ShowSuccess(
            "Reservation cancelled successfully!");
    }

    private static int GetCurrentCustomerId()
    {
        int? customerId = Auth.GetCurrentCustomerId();

        if (customerId == null || customerId <= 0)
            throw new UnauthorizedAccessException(
                "Please log in first.");

        return customerId.Value;
    }
}
