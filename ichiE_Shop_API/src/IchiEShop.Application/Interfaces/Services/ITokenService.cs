using IchiEShop.Entity.Models;

namespace IchiEShop.Application.Interfaces.Services;

public interface ITokenService
{
    (string token, DateTime expiresAt) CreateToken(ApplicationUser user, IEnumerable<string> roles);
}
