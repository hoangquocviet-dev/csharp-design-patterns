using System;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace CSharpDesignPatterns.Async;

public sealed class AsyncLazy<T> : Lazy<Task<T>>
{
    public AsyncLazy(Func<T> valueFactory) 
        : base(() => Task.Run(valueFactory))
    {
    }

    public AsyncLazy(Func<Task<T>> taskFactory) 
        : base(() => Task.Run(taskFactory))
    {
    }

    public TaskAwaiter<T> GetAwaiter() => Value.GetAwaiter();

    public ConfiguredTaskAwaitable<T> ConfigureAwait(bool continueOnCapturedContext) 
        => Value.ConfigureAwait(continueOnCapturedContext);
}
