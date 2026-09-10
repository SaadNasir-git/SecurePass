using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using SecurePass.Models;
using StackExchange.Redis;

public class Body
{
    public required string Id { get; set; }
    public required string Otp { get; set; }
}

[Route("/verify")]
[ApiController]
public class VerifyOTP : ControllerBase
{
    private readonly IConnectionMultiplexer redis;
    private readonly IMongoCollection<User> users;
    private readonly CookieOptions cookieOptions = new CookieOptions
    {
        HttpOnly = true,
        Secure = true,
        Expires = DateTimeOffset.UtcNow.AddMinutes(30)
    };
    public VerifyOTP(IConnectionMultiplexer RedisDatabase, IMongoDatabase database)
    {
        redis = RedisDatabase;
        users = database.GetCollection<User>("users");
    }

    [HttpPost]
    public async Task<ActionResult> Verify(Body body)
    {
        var db = redis.GetDatabase();

        string? otp = await db.StringGetAsync($"OTP:{body.Id}");
        if (otp == null) return Conflict("OTP has been Expired!");

        OTP? otpData = JsonSerializer.Deserialize<OTP>(otp);
        if (otpData == null) return Conflict("OTP has been Expired!");

        bool isCorrect = BCrypt.Net.BCrypt.Verify(body.Otp, otpData.HashedOtp);
        if (!isCorrect)
        {
            otpData.Tries += 1;
            await db.StringSetAsync($"OTP:{body.Id}", JsonSerializer.Serialize<OTP>(otpData));
            return Conflict("Incorrect OTP!");
        }

        User? user = await users.Find(u => u.Id.ToString() == otpData.UserId).FirstOrDefaultAsync();
        if (user == null) return Conflict("User not found!");

        await db.KeyDeleteAsync($"OTP:{body.Id}");

        string sessionId = Guid.NewGuid().ToString("N");
        string jsonData = JsonSerializer.Serialize(new Session { Id = sessionId, UserId = user.Id.ToString(), Email = user.Email });
        await db.StringSetAsync($"Session:{sessionId}", jsonData, DateTime.UtcNow.AddMinutes(30));

        HttpContext.Response.Cookies.Append("sessionId", sessionId, cookieOptions);
        return Ok("Session Created Successfully!");
    }
}