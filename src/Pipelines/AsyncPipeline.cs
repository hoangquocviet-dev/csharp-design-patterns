namespace CSharpDesignPatterns.Pipelines;

public delegate Task AsyncPipelineStep<TContext>(TContext context, Func<Task> next);

public sealed class AsyncPipelineBuilder<TContext>
{
    private readonly List<AsyncPipelineStep<TContext>> _middlewares = [];

    public AsyncPipelineBuilder<TContext> Use(AsyncPipelineStep<TContext> middleware)
    {
        _middlewares.Add(middleware);
        return this;
    }

    public Func<TContext, Task> Build(Func<TContext, Task> terminal)
    {
        return context =>
        {
            Func<Task> current = () => terminal(context);

            for (int i = _middlewares.Count - 1; i >= 0; i--)
            {
                var middleware = _middlewares[i];
                var next = current;
                current = () => middleware(context, next);
            }

            return current();
        };
    }
}
