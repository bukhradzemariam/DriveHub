
using DriveHub.Services;
using DriveHub.Common.Helpers;
using DriveHub.Domain.Enums;

namespace DriveHub.UI;

internal class AnalyticsUI
{
    private readonly StatisticsService _statisticsService = new();
    private readonly ReportsService _reportsService = new();

    public void Show()
    {
        while (true)
        {
            Console.Clear();

            Console.WriteLine("================================");
            Console.WriteLine("       DRIVEHUB ANALYTICS");
            Console.WriteLine("================================");
            Console.WriteLine("1. General statistics");
            Console.WriteLine("2. Revenue by period");
            Console.WriteLine("3. Payment report");
            Console.WriteLine("4. Reservation report");
            Console.WriteLine("5. Financial summary");
            Console.WriteLine("0. Back");
            Console.WriteLine("================================");

            try
            {
                string choice = ConsoleHelpers.GetData("Choose");

                switch (choice)
                {
                    case "1":
                        ShowGeneralStatistics();
                        break;

                    case "2":
                        ShowRevenueByPeriod();
                        break;

                    case "3":
                        ShowPaymentReport();
                        break;

                    case "4":
                        ShowReservationReport();
                        break;

                    case "5":
                        ShowFinancialSummary();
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


    private void ShowGeneralStatistics()
    {
        Console.Clear();
        Console.WriteLine("===== GENERAL STATISTICS =====");

        Console.WriteLine(
            $"Total cars: {_statisticsService.GetTotalCars()}");

        Console.WriteLine(
            $"Total customers: {_statisticsService.GetTotalCustomers()}");

        Console.WriteLine(
            $"Total admins: {_statisticsService.GetTotalAdmins()}");

        Console.WriteLine(
            $"Total reservations: {_statisticsService.GetTotalReservations()}");

        Console.WriteLine(
            $"Active reservations: {_statisticsService.GetActiveReservations()}");

        Console.WriteLine(
            $"Cancelled reservations: {_statisticsService.GetCancelledReservations()}");

        Console.WriteLine(
            $"Completed reservations: {_statisticsService.GetCompletedReservations()}");
    }


    private void ShowRevenueByPeriod()
    {
        Console.Clear();
        Console.WriteLine("===== REVENUE BY PERIOD =====");

        DateTime startDate =
            ConsoleHelpers.GetDate("Start date");

        DateTime endDate =
            ConsoleHelpers.GetDate("End date");

        if (endDate.Date < startDate.Date)
        {
            ConsoleHelpers.ShowError(
                "End date cannot be earlier than start date.");
            return;
        }

        decimal revenue = _reportsService.GetRevenueByPeriod(
            startDate.Date,
            endDate.Date);

        Console.WriteLine(
            $"Revenue from {startDate:yyyy-MM-dd} " +
            $"to {endDate:yyyy-MM-dd}: {revenue:F2} GEL");
    }


    private void ShowPaymentReport()
    {
        Console.Clear();
        Console.WriteLine("===== PAYMENT REPORT =====");

        Console.WriteLine(
            $"Successful payments: " +
            $"{_reportsService.GetSuccessfulPaymentsCount()}");

        Console.WriteLine(
            $"Failed payments: " +
            $"{_reportsService.GetFailedPaymentsCount()}");

        Console.WriteLine(
            $"Pending payments: " +
            $"{_reportsService.GetPaymentsCount(PaymentStatus.Pending)}");

        Console.WriteLine(
            $"Refunded payments: " +
            $"{_reportsService.GetPaymentsCount(PaymentStatus.Refunded)}");
    }


    private void ShowReservationReport()
    {
        Console.Clear();
        Console.WriteLine("===== RESERVATION REPORT =====");

        Console.WriteLine(
            $"Pending: {_reportsService.GetReservationsCount(ReservationStatus.Pending)}");

        Console.WriteLine(
            $"Confirmed: {_reportsService.GetReservationsCount(ReservationStatus.Confirmed)}");

        Console.WriteLine(
            $"Cancelled: {_reportsService.GetReservationsCount(ReservationStatus.Cancelled)}");

        Console.WriteLine(
            $"Completed: {_reportsService.GetReservationsCount(ReservationStatus.Completed)}");
    }


    private void ShowFinancialSummary()
    {
        Console.Clear();
        Console.WriteLine("===== FINANCIAL SUMMARY =====");

        Console.WriteLine(
            $"Successful payment revenue: " +
            $"{_reportsService.GetTotalRevenue():F2} GEL");

        Console.WriteLine(
            $"Refunded amount: " +
            $"{_reportsService.GetRefundedAmount():F2} GEL");

        Console.WriteLine(
            $"Completed reservation value: " +
            $"{_reportsService.GetCompletedReservationsValue():F2} GEL");
    }
}
