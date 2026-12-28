using System.Linq.Expressions;
using Monitoring.Data;

namespace Monitoring.Api.Features.Users;

public static class UserMapper
{
    public static readonly Expression<Func<AppUser, UserResponse>> Projection =
        user => new UserResponse(
            user.Id,
            user.Login,
            user.Role,
            user.Active,
            DateTime.SpecifyKind(user.CreatedAtUtc, DateTimeKind.Utc)
        );

    public static UserResponse ToResponse(this AppUser user)
    {
        return Projection.Compile()(user);
    }
}

