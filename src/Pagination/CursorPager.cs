using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CSharpDesignPatterns.Pagination;

public readonly record struct PageResult<T, TKey>(IReadOnlyList<T> Items, TKey? NextCursor, bool HasMore) where TKey : notnull;

public sealed class CursorPager<T, TKey> where TKey : notnull, IComparable<TKey>
{
    private readonly Func<TKey?, int, CancellationToken, Task<IEnumerable<T>>> _dataSource;
    private readonly Func<T, TKey> _keySelector;

    public CursorPager(Func<TKey?, int, CancellationToken, Task<IEnumerable<T>>> dataSource, Func<T, TKey> keySelector)
    {
        _dataSource = dataSource ?? throw new ArgumentNullException(nameof(dataSource));
        _keySelector = keySelector ?? throw new ArgumentNullException(nameof(keySelector));
    }

    public async Task<PageResult<T, TKey>> GetNextPageAsync(TKey? cursor, int pageSize, CancellationToken cancellationToken = default)
    {
        if (pageSize <= 0) throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be greater than zero.");

        // Fetch one extra item to determine if there is a next page
        var rawData = await _dataSource(cursor, pageSize + 1, cancellationToken).ConfigureAwait(false);
        var items = rawData.ToList();

        bool hasMore = items.Count > pageSize;
        if (hasMore)
        {
            items.RemoveAt(items.Count - 1);
        }

        TKey? nextCursor = hasMore && items.Count > 0 ? _keySelector(items[^1]) : default;

        return new PageResult<T, TKey>(items, nextCursor, hasMore);
    }
}
