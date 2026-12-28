using Starter.Application.Common;

namespace Starter.Application.Search;

public sealed record SearchHitView(Guid Id, string Code, string Name, bool IsActive);

public interface ISearchQueries
{
    /// <summary>The first few of each kind whose code or name holds the text. The key is <see cref="RecordType.Name"/>.</summary>
    Task<IReadOnlyDictionary<string, IReadOnlyList<SearchHitView>>> SearchAsync(
        IReadOnlyCollection<RecordType> types, string text, int limit, CancellationToken cancellationToken);
}
