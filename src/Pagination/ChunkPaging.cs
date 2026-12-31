using System;
using System.Collections.Generic;
using System.Linq;

namespace CSharpDesignPatterns.Pagination;

public static class ChunkPaging
{
    public static IEnumerable<IEnumerable<T>> Chunk<T>(this IEnumerable<T> source, int size)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(size, 0);

        return ChunkIterator(source, size);
    }

    private static IEnumerable<IEnumerable<T>> ChunkIterator<T>(IEnumerable<T> source, int size)
    {
        using var enumerator = source.GetEnumerator();
        
        while (true)
        {
            List<T>? chunk = null;
            
            while (enumerator.MoveNext())
            {
                chunk ??= new List<T>(size);
                chunk.Add(enumerator.Current);
                
                if (chunk.Count == size)
                {
                    break;
                }
            }

            if (chunk is null || chunk.Count == 0)
            {
                yield break;
            }

            yield return chunk;
        }
    }
}
