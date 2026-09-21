using Microsoft.EntityFrameworkCore;
using IchiEShop.Application.Interfaces.Common;

namespace IchiEShop.Application.Base;

public interface IBaseRepo<T> where T : class
{
    DbSet<T> Entities { get; }
    IApplicationDbContext ApplicationDbContext { get; }
}
