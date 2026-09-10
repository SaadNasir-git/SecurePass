using MongoDB.Driver;
using SecurePass.Models;
using StackExchange.Redis;

public static class AuthExtension
{
    public static async Task<bool> IsLoggedInAsync(this HttpContext context, IDatabase db)
    {
        string? sessionId = context.Request.Cookies["sessionId"];
        if (string.IsNullOrEmpty(sessionId)) return false;
        try
        {
            string? sessionData = await db.StringGetAsync($"Session:{sessionId}");
            if (sessionData == null)
            {
                return false;
            }
            return true;
        }
        catch
        {
            return false;
        }
    }
}