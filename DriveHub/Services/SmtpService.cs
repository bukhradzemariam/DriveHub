
using System;
using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;

namespace DriveHub.Services;

public class SmtpService
{
    private readonly string _email;
    private readonly string _password;

    public SmtpService()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<SmtpService>()
            .Build();

        string? configuredEmail = configuration["Smtp:Email"];
        string? configuredPassword = configuration["Smtp:Password"];

        if (string.IsNullOrWhiteSpace(configuredEmail))
            throw new InvalidOperationException(
                "SMTP email is missing.");

        if (string.IsNullOrWhiteSpace(configuredPassword))
            throw new InvalidOperationException(
                "SMTP password is missing.");

        _email = ValidateEmail(configuredEmail);
        _password = configuredPassword;
    }


    private static string ValidateEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.");

        email = email.Trim();

        if (email.Length > 254)
            throw new ArgumentException(
                "Email cannot exceed 254 characters.");

        if (!MailAddress.TryCreate(email, out var address) ||
            !string.Equals(
                address.Address,
                email,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Invalid email address.");
        }

        return email;
    }

  

    public void SendEmail(
        string subject,
        string body,
        string email)
    {
        email = ValidateEmail(email);

        if (string.IsNullOrWhiteSpace(subject))
            throw new ArgumentException("Subject is required.");

        if (string.IsNullOrWhiteSpace(body))
            throw new ArgumentException("Email body is required.");

        try
        {
            using var mail = new MailMessage();

            mail.From = new MailAddress(_email, "DriveHub");
            mail.To.Add(email);
            mail.Subject = subject;
            mail.Body = body;
            mail.IsBodyHtml = true;

            using var smtpClient = new SmtpClient("smtp.gmail.com")
            {
                Port = 587,
                EnableSsl = true,
                Credentials = new NetworkCredential(
                    _email,
                    _password),
                Timeout = 15000
            };

            smtpClient.Send(mail);
        }
        catch (SmtpException ex)
        {
            throw new InvalidOperationException(
                "Failed to send email. Please try again later.",
                ex);
        }
    }

   

    public string SendVerificationCode(string recipientEmail)
    {
        recipientEmail = ValidateEmail(recipientEmail);

        string code = RandomNumberGenerator
            .GetInt32(100000, 1000000)
            .ToString(CultureInfo.InvariantCulture);

        string body = $@"
<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport""
          content=""width=device-width, initial-scale=1.0"">
    <title>DriveHub Verification</title>
</head>
<body style=""margin:0; padding:0;
             background-color:#0b1120;
             font-family:Arial,Helvetica,sans-serif;"">

    <table role=""presentation"" width=""100%""
           cellpadding=""0"" cellspacing=""0""
           style=""background-color:#0b1120; padding:35px 12px;"">
        <tr>
            <td align=""center"">

                <table role=""presentation"" width=""100%""
                       cellpadding=""0"" cellspacing=""0""
                       style=""max-width:520px;
                              background-color:#111c31;
                              border:1px solid #263752;
                              border-radius:16px;"">

                    <tr>
                        <td align=""center""
                            style=""padding:32px 24px 18px;"">

                            <div style=""font-size:30px;
                                        font-weight:bold;
                                        letter-spacing:2px;
                                        color:#38bdf8;"">
                                DRIVEHUB
                            </div>

                            <div style=""margin-top:8px;
                                        color:#94a3b8;
                                        font-size:12px;
                                        letter-spacing:3px;"">
                                YOUR JOURNEY STARTS HERE
                            </div>
                        </td>
                    </tr>

                    <tr>
                        <td style=""padding:15px 28px 30px;
                                   color:#e2e8f0;"">

                            <h1 style=""font-size:24px;
                                       text-align:center;
                                       color:#ffffff;
                                       margin:10px 0 16px;"">
                                Verify Your Email
                            </h1>

                            <p style=""font-size:15px;
                                      line-height:1.8;
                                      text-align:center;
                                      color:#cbd5e1;"">
                                Welcome to DriveHub!
                                Use the verification code below
                                to confirm your email address.
                            </p>

                            <table role=""presentation"" width=""100%""
                                   cellpadding=""0"" cellspacing=""0"">
                                <tr>
                                    <td align=""center""
                                        style=""padding:20px 0;"">

                                        <div style=""background-color:#0b1120;
                                                    border:1px solid #0ea5e9;
                                                    border-radius:12px;
                                                    padding:22px 12px;
                                                    color:#38bdf8;
                                                    font-size:34px;
                                                    font-weight:bold;
                                                    letter-spacing:9px;"">
                                            {code}
                                        </div>
                                    </td>
                                </tr>
                            </table>

                            <p style=""font-size:13px;
                                      line-height:1.8;
                                      text-align:center;
                                      color:#94a3b8;"">
                                Enter this code in the application
                                to complete your registration.
                            </p>

                            <div style=""margin-top:22px;
                                        padding:15px;
                                        background-color:#17243a;
                                        border-radius:8px;
                                        color:#94a3b8;
                                        font-size:12px;
                                        line-height:1.7;"">
                                If you did not create a DriveHub account,
                                you can ignore this email.
                                Never share your verification code
                                with anyone.
                            </div>

                            <p style=""margin-top:28px;
                                      text-align:center;
                                      color:#64748b;
                                      font-size:12px;"">
                                © DriveHub | Smart Car Rental
                            </p>

                        </td>
                    </tr>
                </table>

            </td>
        </tr>
    </table>
</body>
</html>";

        SendEmail(
            "DriveHub | Verify Your Email",
            body,
            recipientEmail);

        return code;
    }


    public void SendReservationConfirmation(
        string recipientEmail,
        string customerName,
        string carName,
        DateTime startDate,
        DateTime endDate,
        decimal totalPrice)
    {
        recipientEmail = ValidateEmail(recipientEmail);

        if (string.IsNullOrWhiteSpace(customerName))
            throw new ArgumentException(
                "Customer name is required.");

        if (string.IsNullOrWhiteSpace(carName))
            throw new ArgumentException(
                "Car name is required.");

        if (startDate > endDate)
            throw new ArgumentException(
                "Start date cannot be later than end date.");

        if (totalPrice < 0)
            throw new ArgumentException(
                "Total price cannot be negative.");

        string formattedStartDate =
            startDate.ToString(
                "dd MMM yyyy",
                CultureInfo.InvariantCulture);

        string formattedEndDate =
            endDate.ToString(
                "dd MMM yyyy",
                CultureInfo.InvariantCulture);

        string formattedPrice =
            totalPrice.ToString(
                "N2",
                CultureInfo.InvariantCulture);

        string safeCustomerName =
            WebUtility.HtmlEncode(customerName);

        string safeCarName =
            WebUtility.HtmlEncode(carName);

        string body = $@"
<!DOCTYPE html>
<html lang=""en"">
<body style=""margin:0;padding:30px 12px;
             background:#0b1120;
             font-family:Arial,Helvetica,sans-serif;"">

    <div style=""max-width:520px;margin:auto;
                background:#111c31;
                border:1px solid #263752;
                border-radius:16px;
                padding:30px;
                color:#e2e8f0;"">

        <h1 style=""text-align:center;color:#38bdf8;"">
            DRIVEHUB
        </h1>

        <h2 style=""text-align:center;color:#ffffff;"">
            Reservation Confirmed!
        </h2>

        <p>Hello {safeCustomerName},</p>

        <p>Your car reservation has been confirmed.
           Here are your booking details:</p>

        <div style=""background:#0b1120;
                    border-radius:10px;padding:20px;
                    line-height:2;"">

            <strong style=""color:#38bdf8;"">Car:</strong>
            {safeCarName}<br>

            <strong style=""color:#38bdf8;"">Pickup:</strong>
            {formattedStartDate}<br>

            <strong style=""color:#38bdf8;"">Return:</strong>
            {formattedEndDate}<br>

            <strong style=""color:#38bdf8;"">Total:</strong>
            {formattedPrice} GEL
        </div>

        <p style=""color:#94a3b8;font-size:13px;
                  text-align:center;margin-top:25px;"">
            Thank you for choosing DriveHub.
            Have a safe journey!
        </p>

    </div>
</body>
</html>";

        SendEmail(
            "DriveHub | Reservation Confirmed",
            body,
            recipientEmail);
    }
}
