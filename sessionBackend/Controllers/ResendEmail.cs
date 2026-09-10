using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Resend;
using SecurePass.Models;
using StackExchange.Redis;

[Route("/resend-otp")]
[ApiController]
public class ResendEmail : ControllerBase
{
    private readonly IResend resend;
    private readonly IConnectionMultiplexer redis;
    private readonly IMongoCollection<User> users;
    public ResendEmail(IConfiguration configuration, IConnectionMultiplexer connectionMultiplexer, IMongoDatabase database)
    {
        users = database.GetCollection<User>("users");
        redis = connectionMultiplexer;
        resend = ResendClient.Create(configuration["RESEND:KEY"]!);
    }
    [HttpGet]
    public async Task<ActionResult> Send(string id)
    {

        var db = redis.GetDatabase();
        // string jsonData = System.Text.Json.JsonSerializer.Serialize(new OTP { HashedOtp = hashedOtp, UserId = user.Id.ToString(), Tries = 0 });
        string? otpString = await db.StringGetAsync($"OTP:{id}");

        if (otpString == null) return Conflict("OTP does not exist.");

        string uniqueId = Guid.NewGuid().ToString("N");
        OTP? otp = JsonSerializer.Deserialize<OTP>(otpString);
        string newotp = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        string newhashedOtp = BCrypt.Net.BCrypt.HashString(newotp);

        if (otp == null)
        {
            return Conflict("OTP has been expired.");
        }
        await db.KeyDeleteAsync($"OTP:{id}");
        await db.StringSetAsync($"OTP:{uniqueId}", newhashedOtp, DateTime.UtcNow.AddMinutes(5));

        User? user = await users.Find(user => user.Id.ToString() == otp.UserId).FirstOrDefaultAsync();

        if (user == null) return Conflict("Something went wrong!");

        string html = @$"
        <!DOCTYPE html>
        <html>
        <head>
            <meta charset=""UTF-8"">
            <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
            <title>Your OTP Code</title>
        </head>
        <body style=""margin:0;padding:0;font-family:'Segoe UI',Arial,sans-serif;background:#f4f7fc;color:#1a2634;"">
            <table width=""100%"" cellpadding=""0"" cellspacing=""0"" border=""0"" style=""background:#f4f7fc;padding:30px 0;"">
                <tr>
                    <td align=""center"">
                        <table width=""100%"" max-width=""520"" cellpadding=""0"" cellspacing=""0"" border=""0"" style=""max-width:520px;background:#ffffff;border-radius:20px;box-shadow:0 10px 30px rgba(0,0,0,0.05);"">
                            <tr>
                                <td style=""padding:40px 30px 30px 30px;text-align:center;"">
                                    <!-- Logo / Icon -->
                                    <div style=""display:inline-block;background:#4f7cff;border-radius:50%;width:64px;height:64px;line-height:64px;text-align:center;margin-bottom:20px;"">
                                        <span style=""font-size:32px;color:#ffffff;"">🔐</span>
                                    </div>
                                    <h1 style=""font-size:24px;font-weight:700;margin:0 0 8px 0;color:#1a2634;"">One‑Time Password</h1>
                                    <p style=""font-size:15px;color:#6b7a8f;margin:0 0 28px 0;"">Use the code below to complete your sign‑in.</p>

                                    <!-- OTP Code -->
                                    <div style=""background:#f0f4fe;border-radius:16px;padding:18px 10px;margin-bottom:28px;letter-spacing:8px;font-size:40px;font-weight:700;color:#1a2634;font-family:'Courier New',monospace;"">
                                        {otp}
                                    </div>

                                    <p style=""font-size:14px;color:#6b7a8f;margin:0 0 6px 0;"">This code expires in <strong>5 minutes</strong>.</p>
                                    <p style=""font-size:13px;color:#8a9aa8;margin:0;"">If you didn't request this, please ignore this email.</p>

                                    <hr style=""border:none;border-top:1px solid #e6edf4;margin:30px 0 20px 0;"" />
                                    <p style=""font-size:12px;color:#8a9aa8;margin:0;"">&copy; 2026 SecurePass. All rights reserved.</p>
                                </td>
                            </tr>
                        </table>
                    </td>
                </tr>
            </table>
        </body>
        </html>
        ";

        await resend.EmailSendAsync(new EmailMessage
        {
            From = "onboarding@resend.dev",
            To = user.Email,
            Subject = "Verify OTP",
            HtmlBody = html
        });


        return Ok(new
        {
            uniqueId,
            message = "OTP has been sent to your email. Please check your email and Paste your OTP here!"
        });
    }
}