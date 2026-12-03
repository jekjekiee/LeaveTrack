using System.Security.Claims;
using LeaveManagement.Models;

namespace LeaveManagement.Services;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Database id of the signed-in employee, or null when signed out.</summary>
    public static int? GetEmployeeId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(value, out var id) ? id : null;
    }

    public static string GetDisplayName(this ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.Name) ?? "Guest";

    public static bool CanReview(this ClaimsPrincipal user)
        => user.IsInRole(nameof(UserRole.Manager)) || user.IsInRole(nameof(UserRole.Admin));

    public static bool IsAdmin(this ClaimsPrincipal user)
        => user.IsInRole(nameof(UserRole.Admin));
}
