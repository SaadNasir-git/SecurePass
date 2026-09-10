namespace SecurePass.Models;

public class Session
{
    public required string Id { get; set; }
    public required string UserId { get; set; }
    public required string Email { get; set; }
}