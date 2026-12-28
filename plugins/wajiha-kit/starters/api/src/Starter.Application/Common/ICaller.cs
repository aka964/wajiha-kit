namespace Starter.Application.Common;

/// <summary>Who the current request comes from, for what is recorded about it. Null outside a request.</summary>
public interface ICaller
{
    Guid? UserId { get; }
}
