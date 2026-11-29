using Erp101.Domain.People;
using Microsoft.AspNetCore.Identity;

namespace Erp101.Application.Features.People.Auth.Common;

/// <summary>A real password hash that no password matches, checked when there is no hash to check, so the time is the same.</summary>
internal static class DummyHash
{
    private static string? _hash;

    public static string For(UserManager<Employee> users) =>
        _hash ??= users.PasswordHasher.HashPassword(null!, Guid.NewGuid().ToString("N"));
}
