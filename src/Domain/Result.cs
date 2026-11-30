using System;

namespace CSharpDesignPatterns.Domain;

public readonly struct Result<T>
{
    private readonly T? _value;
    private readonly string? _error;

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public T Value => IsSuccess ? _value! : throw new InvalidOperationException($"Cannot access Value on a failed result: {_error}");
    public string Error => IsFailure ? _error! : throw new InvalidOperationException("Cannot access Error on a successful result.");

    private Result(T value) => (_value, IsSuccess, _error) = (value, true, null);
    private Result(string error) => (_value, IsSuccess, _error) = (default, false, error);

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Failure(string error) => new(error);

    public static implicit operator Result<T>(T value) => Success(value);

    public Result<TResult> Map<TResult>(Func<T, TResult> mapper) =>
        IsSuccess ? Result<TResult>.Success(mapper(_value!)) : Result<TResult>.Failure(_error!);

    public Result<TResult> Bind<TResult>(Func<T, Result<TResult>> binder) =>
        IsSuccess ? binder(_value!) : Result<TResult>.Failure(_error!);
}
