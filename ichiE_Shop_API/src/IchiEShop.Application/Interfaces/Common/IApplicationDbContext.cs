using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Application.Interfaces.Common;

public interface IApplicationDbContext
{
    DbContext DbContext { get; }
}
