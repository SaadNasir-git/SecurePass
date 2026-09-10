using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using SecurePass.Models;

public class SignupForm
{
    public required string Email { get; set; }
    public required string ConfirmPassword { get; set; }
}

[Route("/signup")]
[ApiController]
public class SignUp : ControllerBase
{
    private readonly IMongoCollection<User> users;
    public SignUp(IMongoDatabase database, IConfiguration configuration)
    {
        users = database.GetCollection<User>("users");
        Console.WriteLine(configuration["MONGO:URI"]);
    }

    [HttpPost]
    public async Task<ActionResult> Register(SignupForm data)
    {
        // Check in the database
        var filter = Builders<User>.Filter.Eq(u => u.Email, data.Email);
        User? isUserAlready = await users.Find(filter).FirstOrDefaultAsync();

        if (isUserAlready != null) return Conflict("User Already Registered");

        DateTime timeNow = DateTime.UtcNow;
        // Insert new user
        var user = new User
        {
            Id = ObjectId.GenerateNewId(),
            Email = data.Email,
            HashedPassword = BCrypt.Net.BCrypt.HashPassword(data.ConfirmPassword),
            lastUse = timeNow,
            CreatedAt = timeNow
        };
        await users.InsertOneAsync(user);

        return Ok("User has been successfully registered!");
    }
}