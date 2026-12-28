using Starter.Application.Auth;
using Starter.Application.Common;
using Starter.Domain;
using Starter.Domain.Users;

namespace Starter.Application.Users;

public sealed class CreateUser(
    UserManager manager, IUserRepository users, IPasswordHasher passwords, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public Task<Guid> HandleAsync(
        Guid managerId, string username, string name, string role, string password, CancellationToken cancellationToken) =>
        unitOfWork.InTransactionAsync(
            async () =>
            {
                await manager.CheckAsync(managerId, cancellationToken);
                var user = User.Register(username, name, KnownRole(role), passwords.Hash(password), clock.GetUtcNow());
                users.Add(user);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return user.Id;
            },
            cancellationToken);

    internal static string KnownRole(string role) => Roles.All.Contains(role)
        ? role
        : throw new DomainException(ErrorKind.Invalid, ErrorCodes.ValidationFailed, "role");
}
