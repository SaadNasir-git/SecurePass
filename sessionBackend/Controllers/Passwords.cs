using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using Resend;
using SecurePass.Models;
using StackExchange.Redis;

public class PasswordsBody
{
    public required string Site { get; set; }
    public required string UserName { get; set; }
    public required string Password { get; set; }
}

public class DeleteBody
{
    public required string Id { get; set; }
}

public class UpdateBody : PasswordsBody
{
    public required string Id { get; set; }
}

public class ChangePass
{
    public required string OldPassword { get; set; }
    public required string NewPassword { get; set; }
}

[Route("/passwords")]
[ApiController]
public class Passwords : ControllerBase
{
    private readonly IConnectionMultiplexer redis;
    private readonly IMongoClient mongoClient;
    private readonly IMongoCollection<Password> passwords;
    private readonly IResend resend;
    private async Task<Session?> GetUser()
    {
        Session? session = null;
        string? sessionId = HttpContext.Request.Cookies["sessionId"];
        if (string.IsNullOrWhiteSpace(sessionId))
            return session;

        var db = redis.GetDatabase();
        string? sessionData = await db.StringGetAsync($"Session:{sessionId}");
        if (string.IsNullOrWhiteSpace(sessionData))
            return session;

        session = JsonSerializer.Deserialize<Session>(sessionData);
        return session;
    }

    public Passwords(IConnectionMultiplexer redisDatabase, IMongoDatabase database, IConfiguration configuration)
    {
        mongoClient = database.Client;
        resend = ResendClient.Create(configuration["RESEND:KEY"]!);
        redis = redisDatabase;
        passwords = database.GetCollection<Password>("passwords");
    }

    [HttpPost]
    public async Task<ActionResult> Create(PasswordsBody body)
    {
        Session? session = await GetUser();
        if (session == null)
            return Unauthorized();

        string? secretKey = HttpContext.Request.Headers["secretKey"];
        if (string.IsNullOrEmpty(secretKey))
            return Conflict("Something went wrong!");

        Password? previousPassword = await passwords.Find(p => p.UserId == session.UserId).FirstOrDefaultAsync();

        try
        {
            if (previousPassword != null)
            {
                AesCrypter.Decrypt(previousPassword.EncryptedPassword, secretKey);
                AesCrypter.Decrypt(previousPassword.Site, secretKey);
                AesCrypter.Decrypt(previousPassword.UserName, secretKey);
            }

        }
        catch (CryptographicException)
        {
            return Conflict(new
            {
                isValid = false,
                message = "Given secretKey is incorrect."
            });
        }

        ObjectId insertId = ObjectId.GenerateNewId();

        Password password = new()
        {
            Id = insertId,
            UserId = session.UserId,
            Site = AesCrypter.Encrypt(body.Site, secretKey),
            UserName = AesCrypter.Encrypt(body.UserName, secretKey),
            EncryptedPassword = AesCrypter.Encrypt(body.Password, secretKey)
        };

        await passwords.InsertOneAsync(password);

        return Ok(new
        {
            id = insertId.ToString(),
            message = "Password saved successfully"
        });
    }

    [HttpGet]
    public async Task<ActionResult> GetAll()
    {
        Session? session = await GetUser();
        if (session == null)
            return Unauthorized();

        string? secretKey = HttpContext.Request.Headers["secretKey"];
        if (string.IsNullOrEmpty(secretKey))
            return Conflict("Something went wrong!");

        List<Password> EncryptedPasswords = await (await passwords.FindAsync(p => p.UserId == session.UserId)).ToListAsync();
        List<object> DecryptedPasswords = [];

        try
        {
            foreach (Password password in EncryptedPasswords)
            {
                password.Site = AesCrypter.Decrypt(password.Site, secretKey);
                password.UserName = AesCrypter.Decrypt(password.UserName, secretKey);
                password.EncryptedPassword = AesCrypter.Decrypt(password.EncryptedPassword, secretKey);
                DecryptedPasswords.Add(new
                {
                    Id = password.Id.ToString(),
                    Site = password.Site,
                    UserName = password.UserName,
                    Password = password.EncryptedPassword
                });
            }
        }
        catch (CryptographicException)
        {
            return Ok(new
            {
                isValid = false,
                message = "Secret Key is invalid"
            });
        }

        return Ok(new
        {
            isValid = true,
            passwords = DecryptedPasswords
        });
    }

    [HttpPut]
    public async Task<ActionResult> Update(UpdateBody body)
    {
        Session? session = await GetUser();
        if (session == null)
            return Unauthorized();

        string? secretKey = HttpContext.Request.Headers["secretKey"];
        if (string.IsNullOrEmpty(secretKey))
            return Conflict("Something went wrong!");

        Password? password = await passwords.Find(p => p.Id.ToString() == body.Id && p.UserId == session.UserId).FirstOrDefaultAsync();
        if (password == null)
            return Conflict("Password does not exist.");
        try
        {
            password.EncryptedPassword = AesCrypter.Decrypt(password.EncryptedPassword, secretKey);
            password.UserName = AesCrypter.Decrypt(password.UserName, secretKey);
            password.Site = AesCrypter.Decrypt(password.Site, secretKey);
        }
        catch (CryptographicException)
        {
            return Conflict(new
            {
                isValid = false,
                message = "Secret Key is invalid"
            });
        }
        password.EncryptedPassword = AesCrypter.Encrypt(password.EncryptedPassword, secretKey);
        password.UserName = AesCrypter.Encrypt(password.UserName, secretKey);
        password.Site = AesCrypter.Encrypt(password.Site, secretKey);

        var update = Builders<Password>.Update
        .Set(p => p.EncryptedPassword, password.EncryptedPassword)
        .Set(p => p.UserName, password.UserName)
        .Set(p => p.Site, password.Site);

        await passwords.UpdateOneAsync(p => p.UserId == session.UserId && p.Id.ToString() == body.Id, update);

        return Ok(new
        {
            isValid = true,
            message = "Password has been updated Successfully!"
        });
    }

    [HttpDelete]
    public async Task<ActionResult> Delete(string Id)
    {
        Session? session = await GetUser();
        if (session == null)
            return Unauthorized();

        string? secretKey = HttpContext.Request.Headers["secretKey"];
        if (string.IsNullOrEmpty(secretKey))
            return Conflict("Something went wrong!");

        Password? password = await passwords.Find(p => p.Id.ToString() == Id && p.UserId == session.UserId).FirstOrDefaultAsync();
        if (password == null)
            return Conflict("Password does not exist.");
        try
        {
            password.EncryptedPassword = AesCrypter.Decrypt(password.EncryptedPassword, secretKey);
            password.UserName = AesCrypter.Decrypt(password.UserName, secretKey);
            password.Site = AesCrypter.Decrypt(password.Site, secretKey);
        }
        catch (CryptographicException)
        {
            return Conflict(new
            {
                isValid = false,
                message = "Secret Key is invalid"
            });
        }

        await passwords.DeleteOneAsync(p => p.Id.ToString() == Id);
        return Ok("Password deleted Successfully!");
    }

    [HttpDelete("delete")]
    public async Task<ActionResult> DeleteAll(string? token)
    {
        Session? session = await GetUser();
        if (session == null)
            return Unauthorized();
        var db = redis.GetDatabase();

        if (token != null)
        {
            string? userId = await db.StringGetAsync($"Token:{token}");
            if (userId == null)
                return Conflict("Token has been expired!");

            await passwords.DeleteManyAsync(p => p.UserId == userId);
            return Ok("All Passwords has been deleted Successfully!");
        }
        string? secretKey = HttpContext.Request.Headers["secretKey"];
        if (string.IsNullOrEmpty(secretKey))
        {
            string secretId = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            await db.StringSetAsync($"Token:{secretId}", session.UserId, DateTime.UtcNow.AddMinutes(5));
            string deleteLink = $"http://localhost:8080/delete-passwords?token={secretId}";
            string html = @$"
            <!DOCTYPE html>
            <html>
            <head>
                <meta charset=""UTF-8"">
                <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
                <title>Delete All Passwords</title>
            </head>
            <body style=""margin:0;padding:0;font-family:'Segoe UI',Arial,sans-serif;background:#f4f7fc;color:#1a2634;"">
                <table width=""100%"" cellpadding=""0"" cellspacing=""0"" border=""0"" style=""background:#f4f7fc;padding:30px 0;"">
                    <tr>
                        <td align=""center"">
                            <table width=""100%"" max-width=""520"" cellpadding=""0"" cellspacing=""0"" border=""0"" style=""max-width:520px;background:#ffffff;border-radius:20px;box-shadow:0 10px 30px rgba(0,0,0,0.05);"">
                                <tr>
                                    <td style=""padding:40px 30px 30px 30px;text-align:center;"">
                                        <!-- Icon -->
                                        <div style=""display:inline-block;background:#e74c3c;border-radius:50%;width:64px;height:64px;line-height:64px;text-align:center;margin-bottom:20px;"">
                                            <span style=""font-size:32px;color:#ffffff;"">⚠️</span>
                                        </div>
                                        <h1 style=""font-size:24px;font-weight:700;margin:0 0 8px 0;color:#1a2634;"">Delete All Passwords</h1>
                                        <p style=""font-size:15px;color:#6b7a8f;margin:0 0 20px 0;"">You have requested to permanently delete all your saved passwords.</p>

                                        <!-- Warning -->
                                        <div style=""background:#fef0f0;border-left:4px solid #e74c3c;border-radius:8px;padding:14px 16px;margin-bottom:28px;text-align:left;"">
                                            <p style=""font-size:14px;color:#a93226;margin:0;font-weight:500;"">
                                                This action is <strong>irreversible</strong>. All your passwords will be removed from our system.
                                            </p>
                                        </div>

                                        <!-- Delete Button -->
                                        <a href=""{deleteLink}"" style=""display:inline-block;background:#e74c3c;color:#ffffff;text-decoration:none;font-size:16px;font-weight:600;padding:14px 36px;border-radius:50px;box-shadow:0 4px 12px rgba(231,76,60,0.3);transition:background 0.2s;"" target=""_blank"">
                                            Yes, delete all passwords
                                        </a>

                                        <!-- Fallback link -->
                                        <p style=""font-size:13px;color:#6b7a8f;margin:24px 0 0 0;"">
                                            Or copy and paste this link into your browser:<br>
                                            <a href=""{deleteLink}"" style=""color:#4f7cff;word-break:break-all;"">{deleteLink}</a>
                                        </p>

                                        <p style=""font-size:14px;color:#6b7a8f;margin:28px 0 6px 0;"">This link expires in <strong>5 minutes</strong>.</p>
                                        <p style=""font-size:13px;color:#8a9aa8;margin:0;"">If you did not request this, please ignore this email.</p>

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
                To = session.Email,
                Subject = "Delete All Passwords",
                HtmlBody = html
            });
            return Ok("Email has been sent to your email account!");
        }

        await passwords.DeleteManyAsync(p => p.UserId == session.UserId);
        return Ok("All Passwords has been deleted Successfully!");
    }

    [HttpPut("change")]
    public async Task<ActionResult> ChangePassword(ChangePass body)
    {
        Session? session = await GetUser();
        if (session == null)
            return Unauthorized();

        var clientSession = await mongoClient.StartSessionAsync();
        clientSession.StartTransaction();

        List<Password> UserPasswords = await passwords.Find(clientSession, p => p.UserId == session.UserId).ToListAsync();

        try
        {
            foreach (Password password in UserPasswords)
            {
                password.EncryptedPassword = AesCrypter.Decrypt(password.EncryptedPassword, body.OldPassword);
                password.UserName = AesCrypter.Decrypt(password.UserName, body.OldPassword);
                password.Site = AesCrypter.Decrypt(password.Site, body.OldPassword);
            }
        }
        catch (CryptographicException)
        {
            return Ok(new
            {
                isValid = false,
                message = "Old secret Key is incorrect"
            });
        }

        foreach (Password password in UserPasswords)
        {
            password.EncryptedPassword = AesCrypter.Encrypt(password.EncryptedPassword, body.NewPassword);
            password.UserName = AesCrypter.Encrypt(password.UserName, body.NewPassword);
            password.Site = AesCrypter.Encrypt(password.Site, body.NewPassword);
        }

        try
        {
            await passwords.DeleteManyAsync(clientSession, p => p.UserId == session.UserId);
            await passwords.InsertManyAsync(clientSession, UserPasswords);
            return Ok(new
            {
                isValid = true,
                message = "Password has been updated successfully!"
            });
        }
        catch
        {
            await clientSession.AbortTransactionAsync();
            return Conflict("Something went wrong!");
        }
        finally
        {
            await clientSession.CommitTransactionAsync();
        }
    }
}