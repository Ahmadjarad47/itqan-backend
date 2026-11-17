using Erp101.Domain.People;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Abstractions.Data;

/// <summary>
/// The tables handlers read and write, without knowing PostgreSQL. Each part adds its sets here.
/// Writes are committed with <see cref="IUnitOfWork.SaveChangesAsync"/>.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Department> Departments { get; }

    DbSet<Role> Roles { get; }

    DbSet<Employee> Employees { get; }
}
