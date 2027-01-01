
using DriveHub.Common.Helpers;
using DriveHub.Domain.Enums;

namespace DriveHub.Domain.Entities;

internal class Payment : BaseEntity
{
    public int ReservationId { get; private set; }

    public decimal Amount { get; private set; }

    public DateTime? PaymentDate { get; private set; }

    public DateTime? RefundDate { get; private set; }

    public PaymentMethod Method { get; private set; }

    public PaymentStatus Status { get; private set; }

    public string? TransactionReference { get; private set; }

    public Reservation Reservation { get; private set; } = null!;

    private Payment() { }

    private Payment(
        int reservationId,
        decimal amount,
        PaymentMethod method)
    {
        ReservationId = reservationId;
        Amount = amount;
        Method = method;
        Status = PaymentStatus.Pending;
        PaymentDate = null;
        RefundDate = null;
    }


    private static void ValidatePaymentData(
        int reservationId,
        decimal amount,
        PaymentMethod method)
    {
        if (reservationId <= 0)
            throw new ArgumentException(
                "Invalid reservation ID.");

        if (amount <= 0 ||
            amount > 10000000000000000m ||
            decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentException(
                "Payment amount must be positive and have at most 2 decimal places.");
        }

        if (!Enum.IsDefined(typeof(PaymentMethod), method))
            throw new ArgumentException(
                "Invalid payment method.");
    }

    

    public static Payment Create(
        int reservationId,
        decimal amount,
        PaymentMethod method)
    {
        ValidatePaymentData(
            reservationId,
            amount,
            method);

        return new Payment(
            reservationId,
            amount,
            method);
    }


    public void Complete(string? transactionReference = null)
    {
        if (Status != PaymentStatus.Pending)
            throw new InvalidOperationException(
                "Only pending payments can be completed.");

        if (!string.IsNullOrWhiteSpace(transactionReference) &&
            transactionReference.Trim().Length > 200)
        {
            throw new ArgumentException(
                "Transaction reference cannot exceed 200 characters.");
        }

        Status = PaymentStatus.Successful;
        PaymentDate = DateTime.UtcNow;

        TransactionReference =
            string.IsNullOrWhiteSpace(transactionReference)
                ? null
                : transactionReference.Trim();

        MarkAsUpdated();
    }


    public void Fail()
    {
        if (Status != PaymentStatus.Pending)
            throw new InvalidOperationException(
                "Only pending payments can be marked as failed.");

        Status = PaymentStatus.Failed;
        PaymentDate = DateTime.UtcNow;

        MarkAsUpdated();
    }


    public void Refund()
    {
        if (Status != PaymentStatus.Successful)
            throw new InvalidOperationException(
                "Only successful payments can be refunded.");

        Status = PaymentStatus.Refunded;
        RefundDate = DateTime.UtcNow;

        MarkAsUpdated();
    }
}
