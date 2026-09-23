namespace IchiEShop.Application.DTOs;

public class AuthResponseDto
{
    public string? Token { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public string UserName { get; set; } = null!;
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public bool EmailConfirmed { get; set; }
    public string? Phone { get; set; }
    public string? Avatar { get; set; }
    public bool? Gender { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public DateTime CreatedAt { get; set; }
    public string[] Roles { get; set; } = Array.Empty<string>();
}
