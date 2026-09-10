namespace SecurePass.Models;

public class OTP
{
    public required string HashedOtp { get; set; }
    public required string UserId { get; set; }
    public required int Tries { get; set; } = 0;
}