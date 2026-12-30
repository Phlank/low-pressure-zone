using Microsoft.AspNetCore.Identity;

namespace LowPressureZone.Identity.Domain.AppRoleAggregate;

public class AppRole : IdentityRole<Guid>
{
    private AppRole() { }

    public static AppRole Create(string name, Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        Name = name,
        NormalizedName = name.ToUpperInvariant(),
        ConcurrencyStamp = Guid.NewGuid().ToString()
    };
}