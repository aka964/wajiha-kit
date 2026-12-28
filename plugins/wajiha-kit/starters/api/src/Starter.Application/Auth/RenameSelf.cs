using Starter.Application.Common;
using Starter.Domain;

namespace Starter.Application.Auth;

/// <summary>Changes the name others see. The rest of an account is an administrator's to change.</summary>
public sealed class RenameSelf(IUserRepository users, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(Guid userId, string name, CancellationToken cancellationToken)
    {
        var user = await users.FindAsync(userId, cancellationToken);
        if (user is not { IsActive: true })
        {
            throw new DomainException(ErrorKind.Unauthenticated, ErrorCodes.Unauthenticated);
        }

        user.Rename(name);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
