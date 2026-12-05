using System.Runtime.CompilerServices;

namespace RailwayForge;

/// <summary>
/// C# 15 extension blocks providing zero-boxing synchronous, state-passing, <see cref="Task{TResult}"/>,
/// and <see cref="ValueTask{TResult}"/> railway combinators whose core algebraic laws are verified in <c>formal/RailwayLaws.dfy</c>.
/// </summary>
public static class ResultCombinators
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Result<T, TError> EnsureInitialized<T, TError>(Result<T, TError> result)
    {
        if (result.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
        return result;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Result<TError> EnsureInitialized<TError>(Result<TError> result)
    {
        if (result.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
        return result;
    }

    extension<T, TError>(Result<T, TError> result)
    {
        /// <summary>Projects either the success value or the error into <typeparamref name="TOut"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TOut Match<TOut>(Func<T, TOut> onOk, Func<TError, TOut> onError)
        {
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            if (result.IsOk) return onOk(result.UnsafeValue);
            if (result.IsError) return onError(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<TOut>("Result<T, TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>Match</c> for zero-allocation hot loops.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TOut Match<TState, TOut>(TState state, Func<T, TState, TOut> onOk, Func<TError, TState, TOut> onError)
        {
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            if (result.IsOk) return onOk(result.UnsafeValue, state);
            if (result.IsError) return onError(result.UnsafeError, state);
            return ResultThrowHelper.ThrowUninitialized<TOut>("Result<T, TError>");
        }

        /// <summary>Invokes either <paramref name="onOk"/> or <paramref name="onError"/> for side effects.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Switch(Action<T> onOk, Action<TError> onError)
        {
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            if (result.IsOk) { onOk(result.UnsafeValue); return; }
            if (result.IsError) { onError(result.UnsafeError); return; }
            ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>Switch</c> for zero-allocation hot loops.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Switch<TState>(TState state, Action<T, TState> onOk, Action<TError, TState> onError)
        {
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            if (result.IsOk) { onOk(result.UnsafeValue, state); return; }
            if (result.IsError) { onError(result.UnsafeError, state); return; }
            ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
        }

        /// <summary>Transforms the success value via <paramref name="map"/>, short-circuiting on error.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TOut, TError> Map<TOut>(Func<T, TOut> map)
        {
            ArgumentNullException.ThrowIfNull(map);
            if (result.IsOk) return new Result<TOut, TError>(map(result.UnsafeValue));
            if (result.IsError) return new Result<TOut, TError>(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Result<TOut, TError>>("Result<T, TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>Map</c> for zero-allocation hot loops.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TOut, TError> Map<TState, TOut>(TState state, Func<T, TState, TOut> map)
        {
            ArgumentNullException.ThrowIfNull(map);
            if (result.IsOk) return new Result<TOut, TError>(map(result.UnsafeValue, state));
            if (result.IsError) return new Result<TOut, TError>(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Result<TOut, TError>>("Result<T, TError>");
        }

        /// <summary>Transforms the error value via <paramref name="mapError"/> while preserving any success value.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TNewError> MapError<TNewError>(Func<TError, TNewError> mapError)
        {
            ArgumentNullException.ThrowIfNull(mapError);
            if (result.IsOk) return new Result<T, TNewError>(result.UnsafeValue);
            if (result.IsError) return new Result<T, TNewError>(mapError(result.UnsafeError));
            return ResultThrowHelper.ThrowUninitialized<Result<T, TNewError>>("Result<T, TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>MapError</c> for zero-allocation hot loops.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TNewError> MapError<TState, TNewError>(TState state, Func<TError, TState, TNewError> mapError)
        {
            ArgumentNullException.ThrowIfNull(mapError);
            if (result.IsOk) return new Result<T, TNewError>(result.UnsafeValue);
            if (result.IsError) return new Result<T, TNewError>(mapError(result.UnsafeError, state));
            return ResultThrowHelper.ThrowUninitialized<Result<T, TNewError>>("Result<T, TError>");
        }

        /// <summary>Monadic bind chaining a result-producing operation on the success value.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TOut, TError> Bind<TOut>(Func<T, Result<TOut, TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(bind);
            if (result.IsOk) return EnsureInitialized(bind(result.UnsafeValue));
            if (result.IsError) return new Result<TOut, TError>(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Result<TOut, TError>>("Result<T, TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>Bind</c> for zero-allocation hot loops.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TOut, TError> Bind<TState, TOut>(TState state, Func<T, TState, Result<TOut, TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(bind);
            if (result.IsOk) return EnsureInitialized(bind(result.UnsafeValue, state));
            if (result.IsError) return new Result<TOut, TError>(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Result<TOut, TError>>("Result<T, TError>");
        }

        /// <summary>Monadic bind chaining a void-equivalent <see cref="Result{TError}"/> operation.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TError> Bind(Func<T, Result<TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(bind);
            if (result.IsOk) return EnsureInitialized(bind(result.UnsafeValue));
            if (result.IsError) return new Result<TError>(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Result<TError>>("Result<T, TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>Bind</c> to <see cref="Result{TError}"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TError> Bind<TState>(TState state, Func<T, TState, Result<TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(bind);
            if (result.IsOk) return EnsureInitialized(bind(result.UnsafeValue, state));
            if (result.IsError) return new Result<TError>(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Result<TError>>("Result<T, TError>");
        }

        /// <summary>Validates <paramref name="predicate"/> on a success value, converting failure via <paramref name="onFail"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> Ensure(Func<T, bool> predicate, Func<T, TError> onFail)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            ArgumentNullException.ThrowIfNull(onFail);
            if (result.IsOk)
                return predicate(result.UnsafeValue) ? result : new Result<T, TError>(onFail(result.UnsafeValue));
            if (result.IsError) return result;
            return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<T, TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>Ensure</c> for zero-allocation hot loops.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> Ensure<TState>(TState state, Func<T, TState, bool> predicate, Func<T, TState, TError> onFail)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            ArgumentNullException.ThrowIfNull(onFail);
            if (result.IsOk)
                return predicate(result.UnsafeValue, state) ? result : new Result<T, TError>(onFail(result.UnsafeValue, state));
            if (result.IsError) return result;
            return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<T, TError>");
        }

        /// <summary>Validates <paramref name="predicate"/> on a success value, returning <paramref name="error"/> on failure.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> Ensure(Func<T, bool> predicate, TError error)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            if (result.IsOk)
                return predicate(result.UnsafeValue) ? result : new Result<T, TError>(error);
            if (result.IsError) return result;
            return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<T, TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>Ensure</c> with a preconstructed <paramref name="error"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> Ensure<TState>(TState state, Func<T, TState, bool> predicate, TError error)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            if (result.IsOk)
                return predicate(result.UnsafeValue, state) ? result : new Result<T, TError>(error);
            if (result.IsError) return result;
            return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<T, TError>");
        }

        /// <summary>Executes <paramref name="action"/> when successful and returns the original result unchanged.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> Tap(Action<T> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            if (result.IsOk) action(result.UnsafeValue);
            else if (result.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
            return result;
        }

        /// <summary>Closure-free state-passing overload of <c>Tap</c>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> Tap<TState>(TState state, Action<T, TState> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            if (result.IsOk) action(result.UnsafeValue, state);
            else if (result.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
            return result;
        }

        /// <summary>Executes <paramref name="action"/> when failed and returns the original result unchanged.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> TapError(Action<TError> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            if (result.IsError) action(result.UnsafeError);
            else if (result.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
            return result;
        }

        /// <summary>Closure-free state-passing overload of <c>TapError</c>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> TapError<TState>(TState state, Action<TError, TState> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            if (result.IsError) action(result.UnsafeError, state);
            else if (result.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
            return result;
        }

        /// <summary>Returns the success value or computes a fallback value from the error.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Recover(Func<TError, T> fallback)
        {
            ArgumentNullException.ThrowIfNull(fallback);
            if (result.IsOk) return result.UnsafeValue;
            if (result.IsError) return fallback(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<T>("Result<T, TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>Recover</c>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Recover<TState>(TState state, Func<TError, TState, T> fallback)
        {
            ArgumentNullException.ThrowIfNull(fallback);
            if (result.IsOk) return result.UnsafeValue;
            if (result.IsError) return fallback(result.UnsafeError, state);
            return ResultThrowHelper.ThrowUninitialized<T>("Result<T, TError>");
        }

        /// <summary>Returns the success value or <paramref name="fallbackValue"/> when failed.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T Recover(T fallbackValue)
        {
            if (result.IsOk) return result.UnsafeValue;
            if (result.IsError) return fallbackValue;
            return ResultThrowHelper.ThrowUninitialized<T>("Result<T, TError>");
        }

        /// <summary>Attempts recovery from an error by producing a replacement <see cref="Result{T, TNewError}"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TNewError> OrElse<TNewError>(Func<TError, Result<T, TNewError>> recover)
        {
            ArgumentNullException.ThrowIfNull(recover);
            if (result.IsOk) return new Result<T, TNewError>(result.UnsafeValue);
            if (result.IsError) return EnsureInitialized(recover(result.UnsafeError));
            return ResultThrowHelper.ThrowUninitialized<Result<T, TNewError>>("Result<T, TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>OrElse</c>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TNewError> OrElse<TState, TNewError>(TState state, Func<TError, TState, Result<T, TNewError>> recover)
        {
            ArgumentNullException.ThrowIfNull(recover);
            if (result.IsOk) return new Result<T, TNewError>(result.UnsafeValue);
            if (result.IsError) return EnsureInitialized(recover(result.UnsafeError, state));
            return ResultThrowHelper.ThrowUninitialized<Result<T, TNewError>>("Result<T, TError>");
        }

        /// <summary>Returns the success value or throws the exception produced by <paramref name="toException"/> at throwing API boundaries.</summary>
        public T OrThrow(Func<TError, Exception> toException)
        {
            ArgumentNullException.ThrowIfNull(toException);
            if (result.IsOk) return result.UnsafeValue;
            if (result.IsError) throw toException(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<T>("Result<T, TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>OrThrow</c>.</summary>
        public T OrThrow<TState>(TState state, Func<TError, TState, Exception> toException)
        {
            ArgumentNullException.ThrowIfNull(toException);
            if (result.IsOk) return result.UnsafeValue;
            if (result.IsError) throw toException(result.UnsafeError, state);
            return ResultThrowHelper.ThrowUninitialized<T>("Result<T, TError>");
        }

        /// <summary>Discards the success payload, converting <see cref="Result{T, TError}"/> to <see cref="Result{TError}"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TError> DiscardValue()
        {
            if (result.IsOk) return new Result<TError>(Unit.Value);
            if (result.IsError) return new Result<TError>(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Result<TError>>("Result<T, TError>");
        }

        /// <summary>Asynchronously maps a success value via <paramref name="mapAsync"/>.</summary>
        public Task<Result<TOut, TError>> MapAsync<TOut>(Func<T, Task<TOut>> mapAsync)
        {
            ArgumentNullException.ThrowIfNull(mapAsync);
            if (result.IsOk)
            {
                var task = mapAsync(result.UnsafeValue);
                return task.IsCompletedSuccessfully
                    ? Task.FromResult(new Result<TOut, TError>(task.Result))
                    : CoreAsync(task);
            }
            if (result.IsError) return Task.FromResult(new Result<TOut, TError>(result.UnsafeError));
            return ResultThrowHelper.ThrowUninitialized<Task<Result<TOut, TError>>>("Result<T, TError>");

            static async Task<Result<TOut, TError>> CoreAsync(Task<TOut> task) =>
                new(await task.ConfigureAwait(false));
        }

        /// <summary>Asynchronously maps an error value via <paramref name="mapErrorAsync"/>.</summary>
        public Task<Result<T, TNewError>> MapErrorAsync<TNewError>(Func<TError, Task<TNewError>> mapErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(mapErrorAsync);
            if (result.IsOk) return Task.FromResult(new Result<T, TNewError>(result.UnsafeValue));
            if (result.IsError)
            {
                var task = mapErrorAsync(result.UnsafeError);
                return task.IsCompletedSuccessfully
                    ? Task.FromResult(new Result<T, TNewError>(task.Result))
                    : CoreAsync(task);
            }
            return ResultThrowHelper.ThrowUninitialized<Task<Result<T, TNewError>>>("Result<T, TError>");

            static async Task<Result<T, TNewError>> CoreAsync(Task<TNewError> task) =>
                new(await task.ConfigureAwait(false));
        }

        /// <summary>Asynchronously binds a success value via <paramref name="bindAsync"/>.</summary>
        public Task<Result<TOut, TError>> BindAsync<TOut>(Func<T, Task<Result<TOut, TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(bindAsync);
            if (result.IsOk)
            {
                var task = bindAsync(result.UnsafeValue);
                return task.IsCompletedSuccessfully
                    ? Task.FromResult(EnsureInitialized(task.Result))
                    : CoreAsync(task);
            }
            if (result.IsError) return Task.FromResult(new Result<TOut, TError>(result.UnsafeError));
            return ResultThrowHelper.ThrowUninitialized<Task<Result<TOut, TError>>>("Result<T, TError>");

            static async Task<Result<TOut, TError>> CoreAsync(Task<Result<TOut, TError>> task) =>
                EnsureInitialized(await task.ConfigureAwait(false));
        }

        /// <summary>Asynchronously binds a success value to a void-equivalent <see cref="Result{TError}"/>.</summary>
        public Task<Result<TError>> BindAsync(Func<T, Task<Result<TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(bindAsync);
            if (result.IsOk)
            {
                var task = bindAsync(result.UnsafeValue);
                return task.IsCompletedSuccessfully
                    ? Task.FromResult(EnsureInitialized(task.Result))
                    : CoreAsync(task);
            }
            if (result.IsError) return Task.FromResult(new Result<TError>(result.UnsafeError));
            return ResultThrowHelper.ThrowUninitialized<Task<Result<TError>>>("Result<T, TError>");

            static async Task<Result<TError>> CoreAsync(Task<Result<TError>> task) =>
                EnsureInitialized(await task.ConfigureAwait(false));
        }

        /// <summary>Asynchronously validates <paramref name="predicateAsync"/> on success, returning <paramref name="error"/> if false.</summary>
        public Task<Result<T, TError>> EnsureAsync(Func<T, Task<bool>> predicateAsync, TError error)
        {
            ArgumentNullException.ThrowIfNull(predicateAsync);
            if (result.IsOk)
            {
                var task = predicateAsync(result.UnsafeValue);
                return task.IsCompletedSuccessfully
                    ? Task.FromResult(task.Result ? result : new Result<T, TError>(error))
                    : CoreAsync(result, task, error);
            }
            if (result.IsError) return Task.FromResult(result);
            return ResultThrowHelper.ThrowUninitialized<Task<Result<T, TError>>>("Result<T, TError>");

            static async Task<Result<T, TError>> CoreAsync(Result<T, TError> r, Task<bool> task, TError error) =>
                await task.ConfigureAwait(false) ? r : new Result<T, TError>(error);
        }

        /// <summary>Asynchronously validates <paramref name="predicateAsync"/> on success, lazily creating an error via <paramref name="onFail"/>.</summary>
        public Task<Result<T, TError>> EnsureAsync(Func<T, Task<bool>> predicateAsync, Func<T, TError> onFail)
        {
            ArgumentNullException.ThrowIfNull(predicateAsync);
            ArgumentNullException.ThrowIfNull(onFail);
            if (result.IsOk)
            {
                var task = predicateAsync(result.UnsafeValue);
                return task.IsCompletedSuccessfully
                    ? Task.FromResult(task.Result ? result : new Result<T, TError>(onFail(result.UnsafeValue)))
                    : CoreAsync(result, task, onFail);
            }
            if (result.IsError) return Task.FromResult(result);
            return ResultThrowHelper.ThrowUninitialized<Task<Result<T, TError>>>("Result<T, TError>");

            static async Task<Result<T, TError>> CoreAsync(Result<T, TError> r, Task<bool> task, Func<T, TError> onFail) =>
                await task.ConfigureAwait(false) ? r : new Result<T, TError>(onFail(r.UnsafeValue));
        }

        /// <summary>Asynchronously invokes <paramref name="actionAsync"/> on success and returns the original result.</summary>
        public Task<Result<T, TError>> TapAsync(Func<T, Task> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(actionAsync);
            if (result.IsOk)
            {
                var task = actionAsync(result.UnsafeValue);
                return task.IsCompletedSuccessfully ? Task.FromResult(result) : CoreAsync(result, task);
            }
            if (result.IsError) return Task.FromResult(result);
            return ResultThrowHelper.ThrowUninitialized<Task<Result<T, TError>>>("Result<T, TError>");

            static async Task<Result<T, TError>> CoreAsync(Result<T, TError> res, Task task)
            {
                await task.ConfigureAwait(false);
                return res;
            }
        }

        /// <summary>Asynchronously invokes <paramref name="actionAsync"/> on error and returns the original result.</summary>
        public Task<Result<T, TError>> TapErrorAsync(Func<TError, Task> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(actionAsync);
            if (result.IsOk) return Task.FromResult(result);
            if (result.IsError)
            {
                var task = actionAsync(result.UnsafeError);
                return task.IsCompletedSuccessfully ? Task.FromResult(result) : CoreAsync(result, task);
            }
            return ResultThrowHelper.ThrowUninitialized<Task<Result<T, TError>>>("Result<T, TError>");

            static async Task<Result<T, TError>> CoreAsync(Result<T, TError> res, Task task)
            {
                await task.ConfigureAwait(false);
                return res;
            }
        }

        /// <summary>Asynchronously projects either success or error into <typeparamref name="TOut"/>.</summary>
        public Task<TOut> MatchAsync<TOut>(Func<T, Task<TOut>> onOkAsync, Func<TError, Task<TOut>> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            if (result.IsOk) return onOkAsync(result.UnsafeValue);
            if (result.IsError) return onErrorAsync(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Task<TOut>>("Result<T, TError>");
        }

        /// <summary>Asynchronously invokes either <paramref name="onOkAsync"/> or <paramref name="onErrorAsync"/>.</summary>
        public Task SwitchAsync(Func<T, Task> onOkAsync, Func<TError, Task> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            if (result.IsOk) return onOkAsync(result.UnsafeValue);
            if (result.IsError) return onErrorAsync(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Task>("Result<T, TError>");
        }

        /// <summary>Asynchronously computes a fallback value from the error.</summary>
        public Task<T> RecoverAsync(Func<TError, Task<T>> fallbackAsync)
        {
            ArgumentNullException.ThrowIfNull(fallbackAsync);
            if (result.IsOk) return Task.FromResult(result.UnsafeValue);
            if (result.IsError) return fallbackAsync(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Task<T>>("Result<T, TError>");
        }

        /// <summary>Asynchronously recovers from an error by producing a replacement result.</summary>
        public Task<Result<T, TNewError>> OrElseAsync<TNewError>(Func<TError, Task<Result<T, TNewError>>> recoverAsync)
        {
            ArgumentNullException.ThrowIfNull(recoverAsync);
            if (result.IsOk) return Task.FromResult(new Result<T, TNewError>(result.UnsafeValue));
            if (result.IsError)
            {
                var task = recoverAsync(result.UnsafeError);
                return task.IsCompletedSuccessfully
                    ? Task.FromResult(EnsureInitialized(task.Result))
                    : CoreAsync(task);
            }
            return ResultThrowHelper.ThrowUninitialized<Task<Result<T, TNewError>>>("Result<T, TError>");

            static async Task<Result<T, TNewError>> CoreAsync(Task<Result<T, TNewError>> task) =>
                EnsureInitialized(await task.ConfigureAwait(false));
        }

        /// <summary>Asynchronously maps a success value via a <see cref="ValueTask{TResult}"/> callback.</summary>
        public ValueTask<Result<TOut, TError>> MapValueTaskAsync<TOut>(Func<T, ValueTask<TOut>> mapAsync)
        {
            ArgumentNullException.ThrowIfNull(mapAsync);
            if (result.IsOk)
            {
                var vt = mapAsync(result.UnsafeValue);
                return vt.IsCompletedSuccessfully
                    ? ValueTask.FromResult(new Result<TOut, TError>(vt.Result))
                    : CoreAsync(vt);
            }
            if (result.IsError) return ValueTask.FromResult(new Result<TOut, TError>(result.UnsafeError));
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<TOut, TError>>>("Result<T, TError>");

            static async ValueTask<Result<TOut, TError>> CoreAsync(ValueTask<TOut> vt) =>
                new(await vt.ConfigureAwait(false));
        }

        /// <summary>Asynchronously maps an error value via a <see cref="ValueTask{TResult}"/> callback.</summary>
        public ValueTask<Result<T, TNewError>> MapErrorValueTaskAsync<TNewError>(Func<TError, ValueTask<TNewError>> mapErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(mapErrorAsync);
            if (result.IsOk) return ValueTask.FromResult(new Result<T, TNewError>(result.UnsafeValue));
            if (result.IsError)
            {
                var vt = mapErrorAsync(result.UnsafeError);
                return vt.IsCompletedSuccessfully
                    ? ValueTask.FromResult(new Result<T, TNewError>(vt.Result))
                    : CoreAsync(vt);
            }
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<T, TNewError>>>("Result<T, TError>");

            static async ValueTask<Result<T, TNewError>> CoreAsync(ValueTask<TNewError> vt) =>
                new(await vt.ConfigureAwait(false));
        }

        /// <summary>Asynchronously binds a success value via a <see cref="ValueTask{TResult}"/> callback.</summary>
        public ValueTask<Result<TOut, TError>> BindValueTaskAsync<TOut>(Func<T, ValueTask<Result<TOut, TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(bindAsync);
            if (result.IsOk)
            {
                var vt = bindAsync(result.UnsafeValue);
                return vt.IsCompletedSuccessfully
                    ? ValueTask.FromResult(EnsureInitialized(vt.Result))
                    : CoreAsync(vt);
            }
            if (result.IsError) return ValueTask.FromResult(new Result<TOut, TError>(result.UnsafeError));
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<TOut, TError>>>("Result<T, TError>");

            static async ValueTask<Result<TOut, TError>> CoreAsync(ValueTask<Result<TOut, TError>> vt) =>
                EnsureInitialized(await vt.ConfigureAwait(false));
        }

        /// <summary>Asynchronously binds a success value to a void-equivalent result via <see cref="ValueTask{TResult}"/>.</summary>
        public ValueTask<Result<TError>> BindValueTaskAsync(Func<T, ValueTask<Result<TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(bindAsync);
            if (result.IsOk)
            {
                var vt = bindAsync(result.UnsafeValue);
                return vt.IsCompletedSuccessfully
                    ? ValueTask.FromResult(EnsureInitialized(vt.Result))
                    : CoreAsync(vt);
            }
            if (result.IsError) return ValueTask.FromResult(new Result<TError>(result.UnsafeError));
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<TError>>>("Result<T, TError>");

            static async ValueTask<Result<TError>> CoreAsync(ValueTask<Result<TError>> vt) =>
                EnsureInitialized(await vt.ConfigureAwait(false));
        }

        /// <summary>Asynchronously validates <paramref name="predicateAsync"/> via <see cref="ValueTask{TResult}"/>.</summary>
        public ValueTask<Result<T, TError>> EnsureValueTaskAsync(Func<T, ValueTask<bool>> predicateAsync, TError error)
        {
            ArgumentNullException.ThrowIfNull(predicateAsync);
            if (result.IsOk)
            {
                var vt = predicateAsync(result.UnsafeValue);
                return vt.IsCompletedSuccessfully
                    ? ValueTask.FromResult(vt.Result ? result : new Result<T, TError>(error))
                    : CoreAsync(result, vt, error);
            }
            if (result.IsError) return ValueTask.FromResult(result);
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<T, TError>>>("Result<T, TError>");

            static async ValueTask<Result<T, TError>> CoreAsync(Result<T, TError> r, ValueTask<bool> vt, TError error) =>
                await vt.ConfigureAwait(false) ? r : new Result<T, TError>(error);
        }

        /// <summary>Asynchronously validates <paramref name="predicateAsync"/> via <see cref="ValueTask{TResult}"/>, lazily creating an error via <paramref name="onFail"/>.</summary>
        public ValueTask<Result<T, TError>> EnsureValueTaskAsync(Func<T, ValueTask<bool>> predicateAsync, Func<T, TError> onFail)
        {
            ArgumentNullException.ThrowIfNull(predicateAsync);
            ArgumentNullException.ThrowIfNull(onFail);
            if (result.IsOk)
            {
                var vt = predicateAsync(result.UnsafeValue);
                return vt.IsCompletedSuccessfully
                    ? ValueTask.FromResult(vt.Result ? result : new Result<T, TError>(onFail(result.UnsafeValue)))
                    : CoreAsync(result, vt, onFail);
            }
            if (result.IsError) return ValueTask.FromResult(result);
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<T, TError>>>("Result<T, TError>");

            static async ValueTask<Result<T, TError>> CoreAsync(Result<T, TError> r, ValueTask<bool> vt, Func<T, TError> onFail) =>
                await vt.ConfigureAwait(false) ? r : new Result<T, TError>(onFail(r.UnsafeValue));
        }

        /// <summary>Asynchronously invokes <paramref name="actionAsync"/> via <see cref="ValueTask"/> on success.</summary>
        public ValueTask<Result<T, TError>> TapValueTaskAsync(Func<T, ValueTask> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(actionAsync);
            if (result.IsOk)
            {
                var vt = actionAsync(result.UnsafeValue);
                return vt.IsCompletedSuccessfully ? ValueTask.FromResult(result) : CoreAsync(result, vt);
            }
            if (result.IsError) return ValueTask.FromResult(result);
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<T, TError>>>("Result<T, TError>");

            static async ValueTask<Result<T, TError>> CoreAsync(Result<T, TError> res, ValueTask vt)
            {
                await vt.ConfigureAwait(false);
                return res;
            }
        }

        /// <summary>Asynchronously invokes <paramref name="actionAsync"/> via <see cref="ValueTask"/> on error.</summary>
        public ValueTask<Result<T, TError>> TapErrorValueTaskAsync(Func<TError, ValueTask> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(actionAsync);
            if (result.IsOk) return ValueTask.FromResult(result);
            if (result.IsError)
            {
                var vt = actionAsync(result.UnsafeError);
                return vt.IsCompletedSuccessfully ? ValueTask.FromResult(result) : CoreAsync(result, vt);
            }
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<T, TError>>>("Result<T, TError>");

            static async ValueTask<Result<T, TError>> CoreAsync(Result<T, TError> res, ValueTask vt)
            {
                await vt.ConfigureAwait(false);
                return res;
            }
        }

        /// <summary>Asynchronously projects either branch via <see cref="ValueTask{TResult}"/> callbacks.</summary>
        public ValueTask<TOut> MatchValueTaskAsync<TOut>(Func<T, ValueTask<TOut>> onOkAsync, Func<TError, ValueTask<TOut>> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            if (result.IsOk) return onOkAsync(result.UnsafeValue);
            if (result.IsError) return onErrorAsync(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<ValueTask<TOut>>("Result<T, TError>");
        }

        /// <summary>Asynchronously invokes either <paramref name="onOkAsync"/> or <paramref name="onErrorAsync"/> via <see cref="ValueTask"/>.</summary>
        public ValueTask SwitchValueTaskAsync(Func<T, ValueTask> onOkAsync, Func<TError, ValueTask> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            if (result.IsOk) return onOkAsync(result.UnsafeValue);
            if (result.IsError) return onErrorAsync(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<ValueTask>("Result<T, TError>");
        }

        /// <summary>Asynchronously computes a fallback value from the error via <see cref="ValueTask{TResult}"/>.</summary>
        public ValueTask<T> RecoverValueTaskAsync(Func<TError, ValueTask<T>> fallbackAsync)
        {
            ArgumentNullException.ThrowIfNull(fallbackAsync);
            if (result.IsOk) return ValueTask.FromResult(result.UnsafeValue);
            if (result.IsError) return fallbackAsync(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<ValueTask<T>>("Result<T, TError>");
        }

        /// <summary>Asynchronously recovers from an error via <see cref="ValueTask{TResult}"/>.</summary>
        public ValueTask<Result<T, TNewError>> OrElseValueTaskAsync<TNewError>(Func<TError, ValueTask<Result<T, TNewError>>> recoverAsync)
        {
            ArgumentNullException.ThrowIfNull(recoverAsync);
            if (result.IsOk) return ValueTask.FromResult(new Result<T, TNewError>(result.UnsafeValue));
            if (result.IsError)
            {
                var vt = recoverAsync(result.UnsafeError);
                return vt.IsCompletedSuccessfully
                    ? ValueTask.FromResult(EnsureInitialized(vt.Result))
                    : CoreAsync(vt);
            }
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<T, TNewError>>>("Result<T, TError>");

            static async ValueTask<Result<T, TNewError>> CoreAsync(ValueTask<Result<T, TNewError>> vt) =>
                EnsureInitialized(await vt.ConfigureAwait(false));
        }
    }

    extension<TError>(Result<TError> result)
    {
        /// <summary>Projects either success or error into <typeparamref name="TOut"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TOut Match<TOut>(Func<TOut> onOk, Func<TError, TOut> onError)
        {
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            if (result.IsOk) return onOk();
            if (result.IsError) return onError(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<TOut>("Result<TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>Match</c> on <see cref="Result{TError}"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public TOut Match<TState, TOut>(TState state, Func<TState, TOut> onOk, Func<TError, TState, TOut> onError)
        {
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            if (result.IsOk) return onOk(state);
            if (result.IsError) return onError(result.UnsafeError, state);
            return ResultThrowHelper.ThrowUninitialized<TOut>("Result<TError>");
        }

        /// <summary>Invokes either <paramref name="onOk"/> or <paramref name="onError"/> for side effects.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Switch(Action onOk, Action<TError> onError)
        {
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            if (result.IsOk) { onOk(); return; }
            if (result.IsError) { onError(result.UnsafeError); return; }
            ResultThrowHelper.ThrowUninitialized("Result<TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>Switch</c> on <see cref="Result{TError}"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Switch<TState>(TState state, Action<TState> onOk, Action<TError, TState> onError)
        {
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            if (result.IsOk) { onOk(state); return; }
            if (result.IsError) { onError(result.UnsafeError, state); return; }
            ResultThrowHelper.ThrowUninitialized("Result<TError>");
        }

        /// <summary>Produces a value result by invoking <paramref name="map"/> on success.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> Map<T>(Func<T> map)
        {
            ArgumentNullException.ThrowIfNull(map);
            if (result.IsOk) return new Result<T, TError>(map());
            if (result.IsError) return new Result<T, TError>(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>Map</c> on <see cref="Result{TError}"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> Map<TState, T>(TState state, Func<TState, T> map)
        {
            ArgumentNullException.ThrowIfNull(map);
            if (result.IsOk) return new Result<T, TError>(map(state));
            if (result.IsError) return new Result<T, TError>(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<TError>");
        }

        /// <summary>Transforms the error via <paramref name="mapError"/> while preserving success.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TNewError> MapError<TNewError>(Func<TError, TNewError> mapError)
        {
            ArgumentNullException.ThrowIfNull(mapError);
            if (result.IsOk) return new Result<TNewError>(Unit.Value);
            if (result.IsError) return new Result<TNewError>(mapError(result.UnsafeError));
            return ResultThrowHelper.ThrowUninitialized<Result<TNewError>>("Result<TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>MapError</c> on <see cref="Result{TError}"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TNewError> MapError<TState, TNewError>(TState state, Func<TError, TState, TNewError> mapError)
        {
            ArgumentNullException.ThrowIfNull(mapError);
            if (result.IsOk) return new Result<TNewError>(Unit.Value);
            if (result.IsError) return new Result<TNewError>(mapError(result.UnsafeError, state));
            return ResultThrowHelper.ThrowUninitialized<Result<TNewError>>("Result<TError>");
        }

        /// <summary>Chains a value-producing result operation on success.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> Bind<T>(Func<Result<T, TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(bind);
            if (result.IsOk) return EnsureInitialized(bind());
            if (result.IsError) return new Result<T, TError>(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>Bind</c> to <see cref="Result{T, TError}"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> Bind<TState, T>(TState state, Func<TState, Result<T, TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(bind);
            if (result.IsOk) return EnsureInitialized(bind(state));
            if (result.IsError) return new Result<T, TError>(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<TError>");
        }

        /// <summary>Chains another void-equivalent result operation on success.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TError> Bind(Func<Result<TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(bind);
            if (result.IsOk) return EnsureInitialized(bind());
            if (result.IsError) return result;
            return ResultThrowHelper.ThrowUninitialized<Result<TError>>("Result<TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>Bind</c> on <see cref="Result{TError}"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TError> Bind<TState>(TState state, Func<TState, Result<TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(bind);
            if (result.IsOk) return EnsureInitialized(bind(state));
            if (result.IsError) return result;
            return ResultThrowHelper.ThrowUninitialized<Result<TError>>("Result<TError>");
        }

        /// <summary>Validates <paramref name="predicate"/> on success, returning <paramref name="error"/> if false.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TError> Ensure(Func<bool> predicate, TError error)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            if (result.IsOk) return predicate() ? result : new Result<TError>(error);
            if (result.IsError) return result;
            return ResultThrowHelper.ThrowUninitialized<Result<TError>>("Result<TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>Ensure</c> on <see cref="Result{TError}"/> with preconstructed error.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TError> Ensure<TState>(TState state, Func<TState, bool> predicate, TError error)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            if (result.IsOk) return predicate(state) ? result : new Result<TError>(error);
            if (result.IsError) return result;
            return ResultThrowHelper.ThrowUninitialized<Result<TError>>("Result<TError>");
        }

        /// <summary>Validates <paramref name="predicate"/> on success, lazily creating an error if false.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TError> Ensure(Func<bool> predicate, Func<TError> onFail)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            ArgumentNullException.ThrowIfNull(onFail);
            if (result.IsOk) return predicate() ? result : new Result<TError>(onFail());
            if (result.IsError) return result;
            return ResultThrowHelper.ThrowUninitialized<Result<TError>>("Result<TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>Ensure</c> on <see cref="Result{TError}"/> with error factory.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TError> Ensure<TState>(TState state, Func<TState, bool> predicate, Func<TState, TError> onFail)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            ArgumentNullException.ThrowIfNull(onFail);
            if (result.IsOk) return predicate(state) ? result : new Result<TError>(onFail(state));
            if (result.IsError) return result;
            return ResultThrowHelper.ThrowUninitialized<Result<TError>>("Result<TError>");
        }

        /// <summary>Executes <paramref name="action"/> when successful and returns the original result unchanged.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TError> Tap(Action action)
        {
            ArgumentNullException.ThrowIfNull(action);
            if (result.IsOk) action();
            else if (result.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
            return result;
        }

        /// <summary>Closure-free state-passing overload of <c>Tap</c> on <see cref="Result{TError}"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TError> Tap<TState>(TState state, Action<TState> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            if (result.IsOk) action(state);
            else if (result.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
            return result;
        }

        /// <summary>Executes <paramref name="action"/> when failed and returns the original result unchanged.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TError> TapError(Action<TError> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            if (result.IsError) action(result.UnsafeError);
            else if (result.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
            return result;
        }

        /// <summary>Closure-free state-passing overload of <c>TapError</c> on <see cref="Result{TError}"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TError> TapError<TState>(TState state, Action<TError, TState> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            if (result.IsError) action(result.UnsafeError, state);
            else if (result.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
            return result;
        }

        /// <summary>Attempts recovery from an error by producing a replacement <see cref="Result{TNewError}"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TNewError> OrElse<TNewError>(Func<TError, Result<TNewError>> recover)
        {
            ArgumentNullException.ThrowIfNull(recover);
            if (result.IsOk) return new Result<TNewError>(Unit.Value);
            if (result.IsError) return EnsureInitialized(recover(result.UnsafeError));
            return ResultThrowHelper.ThrowUninitialized<Result<TNewError>>("Result<TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>OrElse</c> on <see cref="Result{TError}"/>.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TNewError> OrElse<TState, TNewError>(TState state, Func<TError, TState, Result<TNewError>> recover)
        {
            ArgumentNullException.ThrowIfNull(recover);
            if (result.IsOk) return new Result<TNewError>(Unit.Value);
            if (result.IsError) return EnsureInitialized(recover(result.UnsafeError, state));
            return ResultThrowHelper.ThrowUninitialized<Result<TNewError>>("Result<TError>");
        }

        /// <summary>Throws the exception produced by <paramref name="toException"/> when failed.</summary>
        public void OrThrow(Func<TError, Exception> toException)
        {
            ArgumentNullException.ThrowIfNull(toException);
            if (result.IsOk) return;
            if (result.IsError) throw toException(result.UnsafeError);
            ResultThrowHelper.ThrowUninitialized("Result<TError>");
        }

        /// <summary>Closure-free state-passing overload of <c>OrThrow</c> on <see cref="Result{TError}"/>.</summary>
        public void OrThrow<TState>(TState state, Func<TError, TState, Exception> toException)
        {
            ArgumentNullException.ThrowIfNull(toException);
            if (result.IsOk) return;
            if (result.IsError) throw toException(result.UnsafeError, state);
            ResultThrowHelper.ThrowUninitialized("Result<TError>");
        }

        /// <summary>Asynchronously maps a void-equivalent success into a value result.</summary>
        public Task<Result<T, TError>> MapAsync<T>(Func<Task<T>> mapAsync)
        {
            ArgumentNullException.ThrowIfNull(mapAsync);
            if (result.IsOk)
            {
                var task = mapAsync();
                return task.IsCompletedSuccessfully
                    ? Task.FromResult(new Result<T, TError>(task.Result))
                    : CoreAsync(task);
            }
            if (result.IsError) return Task.FromResult(new Result<T, TError>(result.UnsafeError));
            return ResultThrowHelper.ThrowUninitialized<Task<Result<T, TError>>>("Result<TError>");

            static async Task<Result<T, TError>> CoreAsync(Task<T> task) =>
                new(await task.ConfigureAwait(false));
        }

        /// <summary>Asynchronously maps an error value while preserving unit success.</summary>
        public Task<Result<TNewError>> MapErrorAsync<TNewError>(Func<TError, Task<TNewError>> mapErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(mapErrorAsync);
            if (result.IsOk) return Task.FromResult(new Result<TNewError>(Unit.Value));
            if (result.IsError)
            {
                var task = mapErrorAsync(result.UnsafeError);
                return task.IsCompletedSuccessfully
                    ? Task.FromResult(new Result<TNewError>(task.Result))
                    : CoreAsync(task);
            }
            return ResultThrowHelper.ThrowUninitialized<Task<Result<TNewError>>>("Result<TError>");

            static async Task<Result<TNewError>> CoreAsync(Task<TNewError> task) =>
                new(await task.ConfigureAwait(false));
        }

        /// <summary>Asynchronously binds a void-equivalent success into a value result.</summary>
        public Task<Result<T, TError>> BindAsync<T>(Func<Task<Result<T, TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(bindAsync);
            if (result.IsOk)
            {
                var task = bindAsync();
                return task.IsCompletedSuccessfully
                    ? Task.FromResult(EnsureInitialized(task.Result))
                    : CoreAsync(task);
            }
            if (result.IsError) return Task.FromResult(new Result<T, TError>(result.UnsafeError));
            return ResultThrowHelper.ThrowUninitialized<Task<Result<T, TError>>>("Result<TError>");

            static async Task<Result<T, TError>> CoreAsync(Task<Result<T, TError>> task) =>
                EnsureInitialized(await task.ConfigureAwait(false));
        }

        /// <summary>Asynchronously binds a void-equivalent success into another void-equivalent result.</summary>
        public Task<Result<TError>> BindAsync(Func<Task<Result<TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(bindAsync);
            if (result.IsOk)
            {
                var task = bindAsync();
                return task.IsCompletedSuccessfully
                    ? Task.FromResult(EnsureInitialized(task.Result))
                    : CoreAsync(task);
            }
            if (result.IsError) return Task.FromResult(result);
            return ResultThrowHelper.ThrowUninitialized<Task<Result<TError>>>("Result<TError>");

            static async Task<Result<TError>> CoreAsync(Task<Result<TError>> task) =>
                EnsureInitialized(await task.ConfigureAwait(false));
        }

        /// <summary>Asynchronously invokes <paramref name="actionAsync"/> on success.</summary>
        public Task<Result<TError>> TapAsync(Func<Task> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(actionAsync);
            if (result.IsOk)
            {
                var task = actionAsync();
                return task.IsCompletedSuccessfully ? Task.FromResult(result) : CoreAsync(result, task);
            }
            if (result.IsError) return Task.FromResult(result);
            return ResultThrowHelper.ThrowUninitialized<Task<Result<TError>>>("Result<TError>");

            static async Task<Result<TError>> CoreAsync(Result<TError> res, Task task)
            {
                await task.ConfigureAwait(false);
                return res;
            }
        }

        /// <summary>Asynchronously invokes <paramref name="actionAsync"/> on error.</summary>
        public Task<Result<TError>> TapErrorAsync(Func<TError, Task> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(actionAsync);
            if (result.IsOk) return Task.FromResult(result);
            if (result.IsError)
            {
                var task = actionAsync(result.UnsafeError);
                return task.IsCompletedSuccessfully ? Task.FromResult(result) : CoreAsync(result, task);
            }
            return ResultThrowHelper.ThrowUninitialized<Task<Result<TError>>>("Result<TError>");

            static async Task<Result<TError>> CoreAsync(Result<TError> res, Task task)
            {
                await task.ConfigureAwait(false);
                return res;
            }
        }

        /// <summary>Asynchronously projects either branch into <typeparamref name="TOut"/>.</summary>
        public Task<TOut> MatchAsync<TOut>(Func<Task<TOut>> onOkAsync, Func<TError, Task<TOut>> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            if (result.IsOk) return onOkAsync();
            if (result.IsError) return onErrorAsync(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Task<TOut>>("Result<TError>");
        }

        /// <summary>Asynchronously invokes either <paramref name="onOkAsync"/> or <paramref name="onErrorAsync"/>.</summary>
        public Task SwitchAsync(Func<Task> onOkAsync, Func<TError, Task> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            if (result.IsOk) return onOkAsync();
            if (result.IsError) return onErrorAsync(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<Task>("Result<TError>");
        }

        /// <summary>Asynchronously recovers from an error via <paramref name="recoverAsync"/>.</summary>
        public Task<Result<TNewError>> OrElseAsync<TNewError>(Func<TError, Task<Result<TNewError>>> recoverAsync)
        {
            ArgumentNullException.ThrowIfNull(recoverAsync);
            if (result.IsOk) return Task.FromResult(new Result<TNewError>(Unit.Value));
            if (result.IsError)
            {
                var task = recoverAsync(result.UnsafeError);
                return task.IsCompletedSuccessfully
                    ? Task.FromResult(EnsureInitialized(task.Result))
                    : CoreAsync(task);
            }
            return ResultThrowHelper.ThrowUninitialized<Task<Result<TNewError>>>("Result<TError>");

            static async Task<Result<TNewError>> CoreAsync(Task<Result<TNewError>> task) =>
                EnsureInitialized(await task.ConfigureAwait(false));
        }

        /// <summary>Asynchronously maps a void-equivalent success into a value result via <see cref="ValueTask{TResult}"/>.</summary>
        public ValueTask<Result<T, TError>> MapValueTaskAsync<T>(Func<ValueTask<T>> mapAsync)
        {
            ArgumentNullException.ThrowIfNull(mapAsync);
            if (result.IsOk)
            {
                var vt = mapAsync();
                return vt.IsCompletedSuccessfully
                    ? ValueTask.FromResult(new Result<T, TError>(vt.Result))
                    : CoreAsync(vt);
            }
            if (result.IsError) return ValueTask.FromResult(new Result<T, TError>(result.UnsafeError));
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<T, TError>>>("Result<TError>");

            static async ValueTask<Result<T, TError>> CoreAsync(ValueTask<T> vt) =>
                new(await vt.ConfigureAwait(false));
        }

        /// <summary>Asynchronously binds a void-equivalent success into a value result via <see cref="ValueTask{TResult}"/>.</summary>
        public ValueTask<Result<T, TError>> BindValueTaskAsync<T>(Func<ValueTask<Result<T, TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(bindAsync);
            if (result.IsOk)
            {
                var vt = bindAsync();
                return vt.IsCompletedSuccessfully
                    ? ValueTask.FromResult(EnsureInitialized(vt.Result))
                    : CoreAsync(vt);
            }
            if (result.IsError) return ValueTask.FromResult(new Result<T, TError>(result.UnsafeError));
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<T, TError>>>("Result<TError>");

            static async ValueTask<Result<T, TError>> CoreAsync(ValueTask<Result<T, TError>> vt) =>
                EnsureInitialized(await vt.ConfigureAwait(false));
        }

        /// <summary>Asynchronously binds a void-equivalent success into another void-equivalent result via <see cref="ValueTask{TResult}"/>.</summary>
        public ValueTask<Result<TError>> BindValueTaskAsync(Func<ValueTask<Result<TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(bindAsync);
            if (result.IsOk)
            {
                var vt = bindAsync();
                return vt.IsCompletedSuccessfully
                    ? ValueTask.FromResult(EnsureInitialized(vt.Result))
                    : CoreAsync(vt);
            }
            if (result.IsError) return ValueTask.FromResult(result);
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<TError>>>("Result<TError>");

            static async ValueTask<Result<TError>> CoreAsync(ValueTask<Result<TError>> vt) =>
                EnsureInitialized(await vt.ConfigureAwait(false));
        }

        /// <summary>Asynchronously invokes <paramref name="actionAsync"/> via <see cref="ValueTask"/> on success.</summary>
        public ValueTask<Result<TError>> TapValueTaskAsync(Func<ValueTask> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(actionAsync);
            if (result.IsOk)
            {
                var vt = actionAsync();
                return vt.IsCompletedSuccessfully ? ValueTask.FromResult(result) : CoreAsync(result, vt);
            }
            if (result.IsError) return ValueTask.FromResult(result);
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<TError>>>("Result<TError>");

            static async ValueTask<Result<TError>> CoreAsync(Result<TError> res, ValueTask vt)
            {
                await vt.ConfigureAwait(false);
                return res;
            }
        }

        /// <summary>Asynchronously invokes <paramref name="actionAsync"/> via <see cref="ValueTask"/> on error.</summary>
        public ValueTask<Result<TError>> TapErrorValueTaskAsync(Func<TError, ValueTask> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(actionAsync);
            if (result.IsOk) return ValueTask.FromResult(result);
            if (result.IsError)
            {
                var vt = actionAsync(result.UnsafeError);
                return vt.IsCompletedSuccessfully ? ValueTask.FromResult(result) : CoreAsync(result, vt);
            }
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<TError>>>("Result<TError>");

            static async ValueTask<Result<TError>> CoreAsync(Result<TError> res, ValueTask vt)
            {
                await vt.ConfigureAwait(false);
                return res;
            }
        }

        /// <summary>Asynchronously maps an error value via <see cref="ValueTask{TResult}"/> while preserving unit success.</summary>
        public ValueTask<Result<TNewError>> MapErrorValueTaskAsync<TNewError>(Func<TError, ValueTask<TNewError>> mapErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(mapErrorAsync);
            if (result.IsOk) return ValueTask.FromResult(new Result<TNewError>(Unit.Value));
            if (result.IsError)
            {
                var vt = mapErrorAsync(result.UnsafeError);
                return vt.IsCompletedSuccessfully
                    ? ValueTask.FromResult(new Result<TNewError>(vt.Result))
                    : CoreAsync(vt);
            }
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<TNewError>>>("Result<TError>");

            static async ValueTask<Result<TNewError>> CoreAsync(ValueTask<TNewError> vt) =>
                new(await vt.ConfigureAwait(false));
        }

        /// <summary>Asynchronously projects either branch via <see cref="ValueTask{TResult}"/> callbacks.</summary>
        public ValueTask<TOut> MatchValueTaskAsync<TOut>(Func<ValueTask<TOut>> onOkAsync, Func<TError, ValueTask<TOut>> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            if (result.IsOk) return onOkAsync();
            if (result.IsError) return onErrorAsync(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<ValueTask<TOut>>("Result<TError>");
        }

        /// <summary>Asynchronously invokes either <paramref name="onOkAsync"/> or <paramref name="onErrorAsync"/> via <see cref="ValueTask"/>.</summary>
        public ValueTask SwitchValueTaskAsync(Func<ValueTask> onOkAsync, Func<TError, ValueTask> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            if (result.IsOk) return onOkAsync();
            if (result.IsError) return onErrorAsync(result.UnsafeError);
            return ResultThrowHelper.ThrowUninitialized<ValueTask>("Result<TError>");
        }

        /// <summary>Asynchronously recovers from an error via <see cref="ValueTask{TResult}"/>.</summary>
        public ValueTask<Result<TNewError>> OrElseValueTaskAsync<TNewError>(Func<TError, ValueTask<Result<TNewError>>> recoverAsync)
        {
            ArgumentNullException.ThrowIfNull(recoverAsync);
            if (result.IsOk) return ValueTask.FromResult(new Result<TNewError>(Unit.Value));
            if (result.IsError)
            {
                var vt = recoverAsync(result.UnsafeError);
                return vt.IsCompletedSuccessfully
                    ? ValueTask.FromResult(EnsureInitialized(vt.Result))
                    : CoreAsync(vt);
            }
            return ResultThrowHelper.ThrowUninitialized<ValueTask<Result<TNewError>>>("Result<TError>");

            static async ValueTask<Result<TNewError>> CoreAsync(ValueTask<Result<TNewError>> vt) =>
                EnsureInitialized(await vt.ConfigureAwait(false));
        }
    }

    extension<T, TError>(Task<Result<T, TError>> task)
    {
        /// <summary>Maps the awaited result's success value synchronously.</summary>
        public Task<Result<TOut, TError>> MapAsync<TOut>(Func<T, TOut> map)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(map);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Map(map))
                : CoreAsync(task, map);

            static async Task<Result<TOut, TError>> CoreAsync(Task<Result<T, TError>> task, Func<T, TOut> map) =>
                (await task.ConfigureAwait(false)).Map(map);
        }

        /// <summary>Maps the awaited result's success value asynchronously without double state-machine allocation.</summary>
        public Task<Result<TOut, TError>> MapAsync<TOut>(Func<T, Task<TOut>> mapAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(mapAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.MapAsync(mapAsync)
                : CoreAsync(task, mapAsync);

            static async Task<Result<TOut, TError>> CoreAsync(Task<Result<T, TError>> task, Func<T, Task<TOut>> mapAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return new Result<TOut, TError>(await mapAsync(r.UnsafeValue).ConfigureAwait(false));
                if (r.IsError) return new Result<TOut, TError>(r.UnsafeError);
                return ResultThrowHelper.ThrowUninitialized<Result<TOut, TError>>("Result<T, TError>");
            }
        }

        /// <summary>Maps the awaited result's error value.</summary>
        public Task<Result<T, TNewError>> MapErrorAsync<TNewError>(Func<TError, TNewError> mapError)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(mapError);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.MapError(mapError))
                : CoreAsync(task, mapError);

            static async Task<Result<T, TNewError>> CoreAsync(Task<Result<T, TError>> task, Func<TError, TNewError> mapError) =>
                (await task.ConfigureAwait(false)).MapError(mapError);
        }

        /// <summary>Maps the awaited result's error value asynchronously.</summary>
        public Task<Result<T, TNewError>> MapErrorAsync<TNewError>(Func<TError, Task<TNewError>> mapErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(mapErrorAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.MapErrorAsync(mapErrorAsync)
                : CoreAsync(task, mapErrorAsync);

            static async Task<Result<T, TNewError>> CoreAsync(Task<Result<T, TError>> task, Func<TError, Task<TNewError>> mapErrorAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return new Result<T, TNewError>(r.UnsafeValue);
                if (r.IsError) return new Result<T, TNewError>(await mapErrorAsync(r.UnsafeError).ConfigureAwait(false));
                return ResultThrowHelper.ThrowUninitialized<Result<T, TNewError>>("Result<T, TError>");
            }
        }

        /// <summary>Binds the awaited result's success value synchronously.</summary>
        public Task<Result<TOut, TError>> BindAsync<TOut>(Func<T, Result<TOut, TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(bind);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Bind(bind))
                : CoreAsync(task, bind);

            static async Task<Result<TOut, TError>> CoreAsync(Task<Result<T, TError>> task, Func<T, Result<TOut, TError>> bind) =>
                (await task.ConfigureAwait(false)).Bind(bind);
        }

        /// <summary>Binds the awaited result's success value asynchronously without double state-machine allocation.</summary>
        public Task<Result<TOut, TError>> BindAsync<TOut>(Func<T, Task<Result<TOut, TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(bindAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.BindAsync(bindAsync)
                : CoreAsync(task, bindAsync);

            static async Task<Result<TOut, TError>> CoreAsync(Task<Result<T, TError>> task, Func<T, Task<Result<TOut, TError>>> bindAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return EnsureInitialized(await bindAsync(r.UnsafeValue).ConfigureAwait(false));
                if (r.IsError) return new Result<TOut, TError>(r.UnsafeError);
                return ResultThrowHelper.ThrowUninitialized<Result<TOut, TError>>("Result<T, TError>");
            }
        }

        /// <summary>Binds the awaited result's success value synchronously into a void-equivalent result.</summary>
        public Task<Result<TError>> BindAsync(Func<T, Result<TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(bind);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Bind(bind))
                : CoreAsync(task, bind);

            static async Task<Result<TError>> CoreAsync(Task<Result<T, TError>> task, Func<T, Result<TError>> bind) =>
                (await task.ConfigureAwait(false)).Bind(bind);
        }

        /// <summary>Binds the awaited result's success value asynchronously into a void-equivalent result.</summary>
        public Task<Result<TError>> BindAsync(Func<T, Task<Result<TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(bindAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.BindAsync(bindAsync)
                : CoreAsync(task, bindAsync);

            static async Task<Result<TError>> CoreAsync(Task<Result<T, TError>> task, Func<T, Task<Result<TError>>> bindAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return EnsureInitialized(await bindAsync(r.UnsafeValue).ConfigureAwait(false));
                if (r.IsError) return new Result<TError>(r.UnsafeError);
                return ResultThrowHelper.ThrowUninitialized<Result<TError>>("Result<T, TError>");
            }
        }

        /// <summary>Ensures <paramref name="predicate"/> holds on the awaited result.</summary>
        public Task<Result<T, TError>> EnsureAsync(Func<T, bool> predicate, Func<T, TError> onFail)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(predicate);
            ArgumentNullException.ThrowIfNull(onFail);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Ensure(predicate, onFail))
                : CoreAsync(task, predicate, onFail);

            static async Task<Result<T, TError>> CoreAsync(Task<Result<T, TError>> task, Func<T, bool> predicate, Func<T, TError> onFail) =>
                (await task.ConfigureAwait(false)).Ensure(predicate, onFail);
        }

        /// <summary>Ensures <paramref name="predicate"/> holds on the awaited result, returning <paramref name="error"/> on failure.</summary>
        public Task<Result<T, TError>> EnsureAsync(Func<T, bool> predicate, TError error)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(predicate);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Ensure(predicate, error))
                : CoreAsync(task, predicate, error);

            static async Task<Result<T, TError>> CoreAsync(Task<Result<T, TError>> task, Func<T, bool> predicate, TError error) =>
                (await task.ConfigureAwait(false)).Ensure(predicate, error);
        }

        /// <summary>Asynchronously ensures <paramref name="predicateAsync"/> holds on the awaited result.</summary>
        public Task<Result<T, TError>> EnsureAsync(Func<T, Task<bool>> predicateAsync, TError error)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(predicateAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.EnsureAsync(predicateAsync, error)
                : CoreAsync(task, predicateAsync, error);

            static async Task<Result<T, TError>> CoreAsync(Task<Result<T, TError>> task, Func<T, Task<bool>> predicateAsync, TError error)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return await predicateAsync(r.UnsafeValue).ConfigureAwait(false) ? r : new Result<T, TError>(error);
                if (r.IsError) return r;
                return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<T, TError>");
            }
        }

        /// <summary>Asynchronously ensures <paramref name="predicateAsync"/> holds on the awaited result.</summary>
        public Task<Result<T, TError>> EnsureAsync(Func<T, Task<bool>> predicateAsync, Func<T, TError> onFail)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(predicateAsync);
            ArgumentNullException.ThrowIfNull(onFail);
            return task.IsCompletedSuccessfully
                ? task.Result.EnsureAsync(predicateAsync, onFail)
                : CoreAsync(task, predicateAsync, onFail);

            static async Task<Result<T, TError>> CoreAsync(Task<Result<T, TError>> task, Func<T, Task<bool>> predicateAsync, Func<T, TError> onFail)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return await predicateAsync(r.UnsafeValue).ConfigureAwait(false) ? r : new Result<T, TError>(onFail(r.UnsafeValue));
                if (r.IsError) return r;
                return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<T, TError>");
            }
        }

        /// <summary>Executes <paramref name="action"/> on the awaited success value.</summary>
        public Task<Result<T, TError>> TapAsync(Action<T> action)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(action);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Tap(action))
                : CoreAsync(task, action);

            static async Task<Result<T, TError>> CoreAsync(Task<Result<T, TError>> task, Action<T> action) =>
                (await task.ConfigureAwait(false)).Tap(action);
        }

        /// <summary>Asynchronously executes <paramref name="actionAsync"/> on the awaited success value.</summary>
        public Task<Result<T, TError>> TapAsync(Func<T, Task> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(actionAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.TapAsync(actionAsync)
                : CoreAsync(task, actionAsync);

            static async Task<Result<T, TError>> CoreAsync(Task<Result<T, TError>> task, Func<T, Task> actionAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) await actionAsync(r.UnsafeValue).ConfigureAwait(false);
                else if (r.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
                return r;
            }
        }

        /// <summary>Executes <paramref name="action"/> on the awaited error value.</summary>
        public Task<Result<T, TError>> TapErrorAsync(Action<TError> action)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(action);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.TapError(action))
                : CoreAsync(task, action);

            static async Task<Result<T, TError>> CoreAsync(Task<Result<T, TError>> task, Action<TError> action) =>
                (await task.ConfigureAwait(false)).TapError(action);
        }

        /// <summary>Asynchronously executes <paramref name="actionAsync"/> on the awaited error value.</summary>
        public Task<Result<T, TError>> TapErrorAsync(Func<TError, Task> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(actionAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.TapErrorAsync(actionAsync)
                : CoreAsync(task, actionAsync);

            static async Task<Result<T, TError>> CoreAsync(Task<Result<T, TError>> task, Func<TError, Task> actionAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsError) await actionAsync(r.UnsafeError).ConfigureAwait(false);
                else if (r.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
                return r;
            }
        }

        /// <summary>Matches the awaited result into <typeparamref name="TOut"/>.</summary>
        public Task<TOut> MatchAsync<TOut>(Func<T, TOut> onOk, Func<TError, TOut> onError)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Match(onOk, onError))
                : CoreAsync(task, onOk, onError);

            static async Task<TOut> CoreAsync(Task<Result<T, TError>> task, Func<T, TOut> onOk, Func<TError, TOut> onError) =>
                (await task.ConfigureAwait(false)).Match(onOk, onError);
        }

        /// <summary>Asynchronously matches the awaited result into <typeparamref name="TOut"/>.</summary>
        public Task<TOut> MatchAsync<TOut>(Func<T, Task<TOut>> onOkAsync, Func<TError, Task<TOut>> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.MatchAsync(onOkAsync, onErrorAsync)
                : CoreAsync(task, onOkAsync, onErrorAsync);

            static async Task<TOut> CoreAsync(Task<Result<T, TError>> task, Func<T, Task<TOut>> onOkAsync, Func<TError, Task<TOut>> onErrorAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return await onOkAsync(r.UnsafeValue).ConfigureAwait(false);
                if (r.IsError) return await onErrorAsync(r.UnsafeError).ConfigureAwait(false);
                return ResultThrowHelper.ThrowUninitialized<TOut>("Result<T, TError>");
            }
        }

        /// <summary>Invokes either <paramref name="onOk"/> or <paramref name="onError"/> on the awaited result.</summary>
        public Task SwitchAsync(Action<T> onOk, Action<TError> onError)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            if (task.IsCompletedSuccessfully) { task.Result.Switch(onOk, onError); return Task.CompletedTask; }
            return CoreAsync(task, onOk, onError);

            static async Task CoreAsync(Task<Result<T, TError>> task, Action<T> onOk, Action<TError> onError) =>
                (await task.ConfigureAwait(false)).Switch(onOk, onError);
        }

        /// <summary>Asynchronously invokes either <paramref name="onOkAsync"/> or <paramref name="onErrorAsync"/> on the awaited result.</summary>
        public Task SwitchAsync(Func<T, Task> onOkAsync, Func<TError, Task> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.SwitchAsync(onOkAsync, onErrorAsync)
                : CoreAsync(task, onOkAsync, onErrorAsync);

            static async Task CoreAsync(Task<Result<T, TError>> task, Func<T, Task> onOkAsync, Func<TError, Task> onErrorAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) await onOkAsync(r.UnsafeValue).ConfigureAwait(false);
                else if (r.IsError) await onErrorAsync(r.UnsafeError).ConfigureAwait(false);
                else ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
            }
        }

        /// <summary>Recovers a fallback value from an awaited failed result.</summary>
        public Task<T> RecoverAsync(Func<TError, T> fallback)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(fallback);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Recover(fallback))
                : CoreAsync(task, fallback);

            static async Task<T> CoreAsync(Task<Result<T, TError>> task, Func<TError, T> fallback) =>
                (await task.ConfigureAwait(false)).Recover(fallback);
        }

        /// <summary>Recovers <paramref name="fallbackValue"/> when the awaited result failed.</summary>
        public Task<T> RecoverAsync(T fallbackValue)
        {
            ArgumentNullException.ThrowIfNull(task);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Recover(fallbackValue))
                : CoreAsync(task, fallbackValue);

            static async Task<T> CoreAsync(Task<Result<T, TError>> task, T fallbackValue) =>
                (await task.ConfigureAwait(false)).Recover(fallbackValue);
        }

        /// <summary>Asynchronously recovers a fallback value from an awaited failed result.</summary>
        public Task<T> RecoverAsync(Func<TError, Task<T>> fallbackAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(fallbackAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.RecoverAsync(fallbackAsync)
                : CoreAsync(task, fallbackAsync);

            static async Task<T> CoreAsync(Task<Result<T, TError>> task, Func<TError, Task<T>> fallbackAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return r.UnsafeValue;
                if (r.IsError) return await fallbackAsync(r.UnsafeError).ConfigureAwait(false);
                return ResultThrowHelper.ThrowUninitialized<T>("Result<T, TError>");
            }
        }

        /// <summary>Recovers from an awaited failed result by producing a replacement result.</summary>
        public Task<Result<T, TNewError>> OrElseAsync<TNewError>(Func<TError, Result<T, TNewError>> recover)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(recover);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.OrElse(recover))
                : CoreAsync(task, recover);

            static async Task<Result<T, TNewError>> CoreAsync(Task<Result<T, TError>> task, Func<TError, Result<T, TNewError>> recover) =>
                (await task.ConfigureAwait(false)).OrElse(recover);
        }

        /// <summary>Asynchronously recovers from an awaited failed result by producing a replacement result.</summary>
        public Task<Result<T, TNewError>> OrElseAsync<TNewError>(Func<TError, Task<Result<T, TNewError>>> recoverAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(recoverAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.OrElseAsync(recoverAsync)
                : CoreAsync(task, recoverAsync);

            static async Task<Result<T, TNewError>> CoreAsync(Task<Result<T, TError>> task, Func<TError, Task<Result<T, TNewError>>> recoverAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return new Result<T, TNewError>(r.UnsafeValue);
                if (r.IsError) return EnsureInitialized(await recoverAsync(r.UnsafeError).ConfigureAwait(false));
                return ResultThrowHelper.ThrowUninitialized<Result<T, TNewError>>("Result<T, TError>");
            }
        }

        /// <summary>Discards the awaited success payload, converting to <see cref="Result{TError}"/>.</summary>
        public Task<Result<TError>> DiscardValueAsync()
        {
            ArgumentNullException.ThrowIfNull(task);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.DiscardValue())
                : CoreAsync(task);

            static async Task<Result<TError>> CoreAsync(Task<Result<T, TError>> task) =>
                (await task.ConfigureAwait(false)).DiscardValue();
        }

        /// <summary>Unwraps the awaited result or throws via <paramref name="toException"/>.</summary>
        public Task<T> OrThrowAsync(Func<TError, Exception> toException)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(toException);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.OrThrow(toException))
                : CoreAsync(task, toException);

            static async Task<T> CoreAsync(Task<Result<T, TError>> task, Func<TError, Exception> toException) =>
                (await task.ConfigureAwait(false)).OrThrow(toException);
        }
    }

    extension<TError>(Task<Result<TError>> task)
    {
        /// <summary>Maps an awaited void-equivalent success into a value result.</summary>
        public Task<Result<T, TError>> MapAsync<T>(Func<T> map)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(map);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Map(map))
                : CoreAsync(task, map);

            static async Task<Result<T, TError>> CoreAsync(Task<Result<TError>> task, Func<T> map) =>
                (await task.ConfigureAwait(false)).Map(map);
        }

        /// <summary>Asynchronously maps an awaited void-equivalent success into a value result.</summary>
        public Task<Result<T, TError>> MapAsync<T>(Func<Task<T>> mapAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(mapAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.MapAsync(mapAsync)
                : CoreAsync(task, mapAsync);

            static async Task<Result<T, TError>> CoreAsync(Task<Result<TError>> task, Func<Task<T>> mapAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return new Result<T, TError>(await mapAsync().ConfigureAwait(false));
                if (r.IsError) return new Result<T, TError>(r.UnsafeError);
                return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<TError>");
            }
        }

        /// <summary>Maps an awaited void-equivalent error value.</summary>
        public Task<Result<TNewError>> MapErrorAsync<TNewError>(Func<TError, TNewError> mapError)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(mapError);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.MapError(mapError))
                : CoreAsync(task, mapError);

            static async Task<Result<TNewError>> CoreAsync(Task<Result<TError>> task, Func<TError, TNewError> mapError) =>
                (await task.ConfigureAwait(false)).MapError(mapError);
        }

        /// <summary>Asynchronously maps an awaited void-equivalent error value.</summary>
        public Task<Result<TNewError>> MapErrorAsync<TNewError>(Func<TError, Task<TNewError>> mapErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(mapErrorAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.MapErrorAsync(mapErrorAsync)
                : CoreAsync(task, mapErrorAsync);

            static async Task<Result<TNewError>> CoreAsync(Task<Result<TError>> task, Func<TError, Task<TNewError>> mapErrorAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return new Result<TNewError>(Unit.Value);
                if (r.IsError) return new Result<TNewError>(await mapErrorAsync(r.UnsafeError).ConfigureAwait(false));
                return ResultThrowHelper.ThrowUninitialized<Result<TNewError>>("Result<TError>");
            }
        }

        /// <summary>Binds an awaited void-equivalent success into a value result.</summary>
        public Task<Result<T, TError>> BindAsync<T>(Func<Result<T, TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(bind);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Bind(bind))
                : CoreAsync(task, bind);

            static async Task<Result<T, TError>> CoreAsync(Task<Result<TError>> task, Func<Result<T, TError>> bind) =>
                (await task.ConfigureAwait(false)).Bind(bind);
        }

        /// <summary>Asynchronously binds an awaited void-equivalent success into a value result.</summary>
        public Task<Result<T, TError>> BindAsync<T>(Func<Task<Result<T, TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(bindAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.BindAsync(bindAsync)
                : CoreAsync(task, bindAsync);

            static async Task<Result<T, TError>> CoreAsync(Task<Result<TError>> task, Func<Task<Result<T, TError>>> bindAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return EnsureInitialized(await bindAsync().ConfigureAwait(false));
                if (r.IsError) return new Result<T, TError>(r.UnsafeError);
                return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<TError>");
            }
        }

        /// <summary>Binds an awaited void-equivalent success synchronously into another void-equivalent result.</summary>
        public Task<Result<TError>> BindAsync(Func<Result<TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(bind);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Bind(bind))
                : CoreAsync(task, bind);

            static async Task<Result<TError>> CoreAsync(Task<Result<TError>> task, Func<Result<TError>> bind) =>
                (await task.ConfigureAwait(false)).Bind(bind);
        }

        /// <summary>Binds an awaited void-equivalent success asynchronously into another void-equivalent result.</summary>
        public Task<Result<TError>> BindAsync(Func<Task<Result<TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(bindAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.BindAsync(bindAsync)
                : CoreAsync(task, bindAsync);

            static async Task<Result<TError>> CoreAsync(Task<Result<TError>> task, Func<Task<Result<TError>>> bindAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return EnsureInitialized(await bindAsync().ConfigureAwait(false));
                if (r.IsError) return r;
                return ResultThrowHelper.ThrowUninitialized<Result<TError>>("Result<TError>");
            }
        }

        /// <summary>Ensures <paramref name="predicate"/> holds on the awaited void-equivalent result.</summary>
        public Task<Result<TError>> EnsureAsync(Func<bool> predicate, TError error)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(predicate);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Ensure(predicate, error))
                : CoreAsync(task, predicate, error);

            static async Task<Result<TError>> CoreAsync(Task<Result<TError>> task, Func<bool> predicate, TError error) =>
                (await task.ConfigureAwait(false)).Ensure(predicate, error);
        }

        /// <summary>Ensures <paramref name="predicate"/> holds on the awaited void-equivalent result, lazily building an error.</summary>
        public Task<Result<TError>> EnsureAsync(Func<bool> predicate, Func<TError> onFail)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(predicate);
            ArgumentNullException.ThrowIfNull(onFail);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Ensure(predicate, onFail))
                : CoreAsync(task, predicate, onFail);

            static async Task<Result<TError>> CoreAsync(Task<Result<TError>> task, Func<bool> predicate, Func<TError> onFail) =>
                (await task.ConfigureAwait(false)).Ensure(predicate, onFail);
        }

        /// <summary>Executes <paramref name="action"/> when the awaited result succeeded.</summary>
        public Task<Result<TError>> TapAsync(Action action)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(action);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Tap(action))
                : CoreAsync(task, action);

            static async Task<Result<TError>> CoreAsync(Task<Result<TError>> task, Action action) =>
                (await task.ConfigureAwait(false)).Tap(action);
        }

        /// <summary>Asynchronously executes <paramref name="actionAsync"/> when the awaited result succeeded.</summary>
        public Task<Result<TError>> TapAsync(Func<Task> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(actionAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.TapAsync(actionAsync)
                : CoreAsync(task, actionAsync);

            static async Task<Result<TError>> CoreAsync(Task<Result<TError>> task, Func<Task> actionAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) await actionAsync().ConfigureAwait(false);
                else if (r.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
                return r;
            }
        }

        /// <summary>Executes <paramref name="action"/> when the awaited result failed.</summary>
        public Task<Result<TError>> TapErrorAsync(Action<TError> action)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(action);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.TapError(action))
                : CoreAsync(task, action);

            static async Task<Result<TError>> CoreAsync(Task<Result<TError>> task, Action<TError> action) =>
                (await task.ConfigureAwait(false)).TapError(action);
        }

        /// <summary>Asynchronously executes <paramref name="actionAsync"/> when the awaited result failed.</summary>
        public Task<Result<TError>> TapErrorAsync(Func<TError, Task> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(actionAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.TapErrorAsync(actionAsync)
                : CoreAsync(task, actionAsync);

            static async Task<Result<TError>> CoreAsync(Task<Result<TError>> task, Func<TError, Task> actionAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsError) await actionAsync(r.UnsafeError).ConfigureAwait(false);
                else if (r.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
                return r;
            }
        }

        /// <summary>Matches the awaited void-equivalent result into <typeparamref name="TOut"/>.</summary>
        public Task<TOut> MatchAsync<TOut>(Func<TOut> onOk, Func<TError, TOut> onError)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.Match(onOk, onError))
                : CoreAsync(task, onOk, onError);

            static async Task<TOut> CoreAsync(Task<Result<TError>> task, Func<TOut> onOk, Func<TError, TOut> onError) =>
                (await task.ConfigureAwait(false)).Match(onOk, onError);
        }

        /// <summary>Asynchronously matches the awaited void-equivalent result into <typeparamref name="TOut"/>.</summary>
        public Task<TOut> MatchAsync<TOut>(Func<Task<TOut>> onOkAsync, Func<TError, Task<TOut>> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.MatchAsync(onOkAsync, onErrorAsync)
                : CoreAsync(task, onOkAsync, onErrorAsync);

            static async Task<TOut> CoreAsync(Task<Result<TError>> task, Func<Task<TOut>> onOkAsync, Func<TError, Task<TOut>> onErrorAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return await onOkAsync().ConfigureAwait(false);
                if (r.IsError) return await onErrorAsync(r.UnsafeError).ConfigureAwait(false);
                return ResultThrowHelper.ThrowUninitialized<TOut>("Result<TError>");
            }
        }

        /// <summary>Invokes either <paramref name="onOk"/> or <paramref name="onError"/> on the awaited void-equivalent result.</summary>
        public Task SwitchAsync(Action onOk, Action<TError> onError)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            if (task.IsCompletedSuccessfully) { task.Result.Switch(onOk, onError); return Task.CompletedTask; }
            return CoreAsync(task, onOk, onError);

            static async Task CoreAsync(Task<Result<TError>> task, Action onOk, Action<TError> onError) =>
                (await task.ConfigureAwait(false)).Switch(onOk, onError);
        }

        /// <summary>Asynchronously invokes either <paramref name="onOkAsync"/> or <paramref name="onErrorAsync"/> on the awaited void-equivalent result.</summary>
        public Task SwitchAsync(Func<Task> onOkAsync, Func<TError, Task> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.SwitchAsync(onOkAsync, onErrorAsync)
                : CoreAsync(task, onOkAsync, onErrorAsync);

            static async Task CoreAsync(Task<Result<TError>> task, Func<Task> onOkAsync, Func<TError, Task> onErrorAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) await onOkAsync().ConfigureAwait(false);
                else if (r.IsError) await onErrorAsync(r.UnsafeError).ConfigureAwait(false);
                else ResultThrowHelper.ThrowUninitialized("Result<TError>");
            }
        }

        /// <summary>Recovers from an awaited failed void-equivalent result by producing a replacement result.</summary>
        public Task<Result<TNewError>> OrElseAsync<TNewError>(Func<TError, Result<TNewError>> recover)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(recover);
            return task.IsCompletedSuccessfully
                ? Task.FromResult(task.Result.OrElse(recover))
                : CoreAsync(task, recover);

            static async Task<Result<TNewError>> CoreAsync(Task<Result<TError>> task, Func<TError, Result<TNewError>> recover) =>
                (await task.ConfigureAwait(false)).OrElse(recover);
        }

        /// <summary>Asynchronously recovers from an awaited failed void-equivalent result by producing a replacement result.</summary>
        public Task<Result<TNewError>> OrElseAsync<TNewError>(Func<TError, Task<Result<TNewError>>> recoverAsync)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(recoverAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.OrElseAsync(recoverAsync)
                : CoreAsync(task, recoverAsync);

            static async Task<Result<TNewError>> CoreAsync(Task<Result<TError>> task, Func<TError, Task<Result<TNewError>>> recoverAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return new Result<TNewError>(Unit.Value);
                if (r.IsError) return EnsureInitialized(await recoverAsync(r.UnsafeError).ConfigureAwait(false));
                return ResultThrowHelper.ThrowUninitialized<Result<TNewError>>("Result<TError>");
            }
        }

        /// <summary>Throws via <paramref name="toException"/> when the awaited void-equivalent result failed.</summary>
        public Task OrThrowAsync(Func<TError, Exception> toException)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(toException);
            if (task.IsCompletedSuccessfully) { task.Result.OrThrow(toException); return Task.CompletedTask; }
            return CoreAsync(task, toException);

            static async Task CoreAsync(Task<Result<TError>> task, Func<TError, Exception> toException) =>
                (await task.ConfigureAwait(false)).OrThrow(toException);
        }
    }

    extension<T, TError>(ValueTask<Result<T, TError>> task)
    {
        /// <summary>Maps the awaited <see cref="ValueTask{TResult}"/> success value synchronously.</summary>
        public ValueTask<Result<TOut, TError>> MapAsync<TOut>(Func<T, TOut> map)
        {
            ArgumentNullException.ThrowIfNull(map);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Map(map))
                : CoreAsync(task, map);

            static async ValueTask<Result<TOut, TError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<T, TOut> map) =>
                (await task.ConfigureAwait(false)).Map(map);
        }

        /// <summary>Maps the awaited <see cref="ValueTask{TResult}"/> success value asynchronously.</summary>
        public ValueTask<Result<TOut, TError>> MapAsync<TOut>(Func<T, ValueTask<TOut>> mapAsync)
        {
            ArgumentNullException.ThrowIfNull(mapAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.MapValueTaskAsync(mapAsync)
                : CoreAsync(task, mapAsync);

            static async ValueTask<Result<TOut, TError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<T, ValueTask<TOut>> mapAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return new Result<TOut, TError>(await mapAsync(r.UnsafeValue).ConfigureAwait(false));
                if (r.IsError) return new Result<TOut, TError>(r.UnsafeError);
                return ResultThrowHelper.ThrowUninitialized<Result<TOut, TError>>("Result<T, TError>");
            }
        }

        /// <summary>Maps the awaited <see cref="ValueTask{TResult}"/> error value.</summary>
        public ValueTask<Result<T, TNewError>> MapErrorAsync<TNewError>(Func<TError, TNewError> mapError)
        {
            ArgumentNullException.ThrowIfNull(mapError);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.MapError(mapError))
                : CoreAsync(task, mapError);

            static async ValueTask<Result<T, TNewError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<TError, TNewError> mapError) =>
                (await task.ConfigureAwait(false)).MapError(mapError);
        }

        /// <summary>Asynchronously maps the awaited <see cref="ValueTask{TResult}"/> error value.</summary>
        public ValueTask<Result<T, TNewError>> MapErrorAsync<TNewError>(Func<TError, ValueTask<TNewError>> mapErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(mapErrorAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.MapErrorValueTaskAsync(mapErrorAsync)
                : CoreAsync(task, mapErrorAsync);

            static async ValueTask<Result<T, TNewError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<TError, ValueTask<TNewError>> mapErrorAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return new Result<T, TNewError>(r.UnsafeValue);
                if (r.IsError) return new Result<T, TNewError>(await mapErrorAsync(r.UnsafeError).ConfigureAwait(false));
                return ResultThrowHelper.ThrowUninitialized<Result<T, TNewError>>("Result<T, TError>");
            }
        }

        /// <summary>Binds the awaited <see cref="ValueTask{TResult}"/> success value synchronously.</summary>
        public ValueTask<Result<TOut, TError>> BindAsync<TOut>(Func<T, Result<TOut, TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(bind);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Bind(bind))
                : CoreAsync(task, bind);

            static async ValueTask<Result<TOut, TError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<T, Result<TOut, TError>> bind) =>
                (await task.ConfigureAwait(false)).Bind(bind);
        }

        /// <summary>Binds the awaited <see cref="ValueTask{TResult}"/> success value asynchronously.</summary>
        public ValueTask<Result<TOut, TError>> BindAsync<TOut>(Func<T, ValueTask<Result<TOut, TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(bindAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.BindValueTaskAsync(bindAsync)
                : CoreAsync(task, bindAsync);

            static async ValueTask<Result<TOut, TError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<T, ValueTask<Result<TOut, TError>>> bindAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return EnsureInitialized(await bindAsync(r.UnsafeValue).ConfigureAwait(false));
                if (r.IsError) return new Result<TOut, TError>(r.UnsafeError);
                return ResultThrowHelper.ThrowUninitialized<Result<TOut, TError>>("Result<T, TError>");
            }
        }

        /// <summary>Binds the awaited <see cref="ValueTask{TResult}"/> success value synchronously into a void-equivalent result.</summary>
        public ValueTask<Result<TError>> BindAsync(Func<T, Result<TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(bind);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Bind(bind))
                : CoreAsync(task, bind);

            static async ValueTask<Result<TError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<T, Result<TError>> bind) =>
                (await task.ConfigureAwait(false)).Bind(bind);
        }

        /// <summary>Binds the awaited <see cref="ValueTask{TResult}"/> success value asynchronously into a void-equivalent result.</summary>
        public ValueTask<Result<TError>> BindAsync(Func<T, ValueTask<Result<TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(bindAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.BindValueTaskAsync(bindAsync)
                : CoreAsync(task, bindAsync);

            static async ValueTask<Result<TError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<T, ValueTask<Result<TError>>> bindAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return EnsureInitialized(await bindAsync(r.UnsafeValue).ConfigureAwait(false));
                if (r.IsError) return new Result<TError>(r.UnsafeError);
                return ResultThrowHelper.ThrowUninitialized<Result<TError>>("Result<T, TError>");
            }
        }

        /// <summary>Ensures <paramref name="predicate"/> holds on the awaited <see cref="ValueTask{TResult}"/> result.</summary>
        public ValueTask<Result<T, TError>> EnsureAsync(Func<T, bool> predicate, Func<T, TError> onFail)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            ArgumentNullException.ThrowIfNull(onFail);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Ensure(predicate, onFail))
                : CoreAsync(task, predicate, onFail);

            static async ValueTask<Result<T, TError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<T, bool> predicate, Func<T, TError> onFail) =>
                (await task.ConfigureAwait(false)).Ensure(predicate, onFail);
        }

        /// <summary>Ensures <paramref name="predicate"/> holds on the awaited <see cref="ValueTask{TResult}"/> result, returning <paramref name="error"/> on failure.</summary>
        public ValueTask<Result<T, TError>> EnsureAsync(Func<T, bool> predicate, TError error)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Ensure(predicate, error))
                : CoreAsync(task, predicate, error);

            static async ValueTask<Result<T, TError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<T, bool> predicate, TError error) =>
                (await task.ConfigureAwait(false)).Ensure(predicate, error);
        }

        /// <summary>Asynchronously ensures <paramref name="predicateAsync"/> holds on the awaited <see cref="ValueTask{TResult}"/> result.</summary>
        public ValueTask<Result<T, TError>> EnsureAsync(Func<T, ValueTask<bool>> predicateAsync, TError error)
        {
            ArgumentNullException.ThrowIfNull(predicateAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.EnsureValueTaskAsync(predicateAsync, error)
                : CoreAsync(task, predicateAsync, error);

            static async ValueTask<Result<T, TError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<T, ValueTask<bool>> predicateAsync, TError error)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return await predicateAsync(r.UnsafeValue).ConfigureAwait(false) ? r : new Result<T, TError>(error);
                if (r.IsError) return r;
                return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<T, TError>");
            }
        }

        /// <summary>Asynchronously ensures <paramref name="predicateAsync"/> holds on the awaited <see cref="ValueTask{TResult}"/> result, lazily creating an error.</summary>
        public ValueTask<Result<T, TError>> EnsureAsync(Func<T, ValueTask<bool>> predicateAsync, Func<T, TError> onFail)
        {
            ArgumentNullException.ThrowIfNull(predicateAsync);
            ArgumentNullException.ThrowIfNull(onFail);
            return task.IsCompletedSuccessfully
                ? task.Result.EnsureValueTaskAsync(predicateAsync, onFail)
                : CoreAsync(task, predicateAsync, onFail);

            static async ValueTask<Result<T, TError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<T, ValueTask<bool>> predicateAsync, Func<T, TError> onFail)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return await predicateAsync(r.UnsafeValue).ConfigureAwait(false) ? r : new Result<T, TError>(onFail(r.UnsafeValue));
                if (r.IsError) return r;
                return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<T, TError>");
            }
        }

        /// <summary>Executes <paramref name="action"/> on the awaited <see cref="ValueTask{TResult}"/> success value.</summary>
        public ValueTask<Result<T, TError>> TapAsync(Action<T> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Tap(action))
                : CoreAsync(task, action);

            static async ValueTask<Result<T, TError>> CoreAsync(ValueTask<Result<T, TError>> task, Action<T> action) =>
                (await task.ConfigureAwait(false)).Tap(action);
        }

        /// <summary>Asynchronously executes <paramref name="actionAsync"/> on the awaited <see cref="ValueTask{TResult}"/> success value.</summary>
        public ValueTask<Result<T, TError>> TapAsync(Func<T, ValueTask> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(actionAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.TapValueTaskAsync(actionAsync)
                : CoreAsync(task, actionAsync);

            static async ValueTask<Result<T, TError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<T, ValueTask> actionAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) await actionAsync(r.UnsafeValue).ConfigureAwait(false);
                else if (r.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
                return r;
            }
        }

        /// <summary>Executes <paramref name="action"/> on the awaited <see cref="ValueTask{TResult}"/> error value.</summary>
        public ValueTask<Result<T, TError>> TapErrorAsync(Action<TError> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.TapError(action))
                : CoreAsync(task, action);

            static async ValueTask<Result<T, TError>> CoreAsync(ValueTask<Result<T, TError>> task, Action<TError> action) =>
                (await task.ConfigureAwait(false)).TapError(action);
        }

        /// <summary>Asynchronously executes <paramref name="actionAsync"/> on the awaited <see cref="ValueTask{TResult}"/> error value.</summary>
        public ValueTask<Result<T, TError>> TapErrorAsync(Func<TError, ValueTask> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(actionAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.TapErrorValueTaskAsync(actionAsync)
                : CoreAsync(task, actionAsync);

            static async ValueTask<Result<T, TError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<TError, ValueTask> actionAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsError) await actionAsync(r.UnsafeError).ConfigureAwait(false);
                else if (r.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
                return r;
            }
        }

        /// <summary>Matches the awaited <see cref="ValueTask{TResult}"/> result into <typeparamref name="TOut"/>.</summary>
        public ValueTask<TOut> MatchAsync<TOut>(Func<T, TOut> onOk, Func<TError, TOut> onError)
        {
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Match(onOk, onError))
                : CoreAsync(task, onOk, onError);

            static async ValueTask<TOut> CoreAsync(ValueTask<Result<T, TError>> task, Func<T, TOut> onOk, Func<TError, TOut> onError) =>
                (await task.ConfigureAwait(false)).Match(onOk, onError);
        }

        /// <summary>Asynchronously matches the awaited <see cref="ValueTask{TResult}"/> result into <typeparamref name="TOut"/>.</summary>
        public ValueTask<TOut> MatchAsync<TOut>(Func<T, ValueTask<TOut>> onOkAsync, Func<TError, ValueTask<TOut>> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.MatchValueTaskAsync(onOkAsync, onErrorAsync)
                : CoreAsync(task, onOkAsync, onErrorAsync);

            static async ValueTask<TOut> CoreAsync(ValueTask<Result<T, TError>> task, Func<T, ValueTask<TOut>> onOkAsync, Func<TError, ValueTask<TOut>> onErrorAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return await onOkAsync(r.UnsafeValue).ConfigureAwait(false);
                if (r.IsError) return await onErrorAsync(r.UnsafeError).ConfigureAwait(false);
                return ResultThrowHelper.ThrowUninitialized<TOut>("Result<T, TError>");
            }
        }

        /// <summary>Invokes either <paramref name="onOk"/> or <paramref name="onError"/> on the awaited <see cref="ValueTask{TResult}"/> result.</summary>
        public ValueTask SwitchAsync(Action<T> onOk, Action<TError> onError)
        {
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            if (task.IsCompletedSuccessfully) { task.Result.Switch(onOk, onError); return ValueTask.CompletedTask; }
            return CoreAsync(task, onOk, onError);

            static async ValueTask CoreAsync(ValueTask<Result<T, TError>> task, Action<T> onOk, Action<TError> onError) =>
                (await task.ConfigureAwait(false)).Switch(onOk, onError);
        }

        /// <summary>Asynchronously invokes either <paramref name="onOkAsync"/> or <paramref name="onErrorAsync"/> on the awaited <see cref="ValueTask{TResult}"/> result.</summary>
        public ValueTask SwitchAsync(Func<T, ValueTask> onOkAsync, Func<TError, ValueTask> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.SwitchValueTaskAsync(onOkAsync, onErrorAsync)
                : CoreAsync(task, onOkAsync, onErrorAsync);

            static async ValueTask CoreAsync(ValueTask<Result<T, TError>> task, Func<T, ValueTask> onOkAsync, Func<TError, ValueTask> onErrorAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) await onOkAsync(r.UnsafeValue).ConfigureAwait(false);
                else if (r.IsError) await onErrorAsync(r.UnsafeError).ConfigureAwait(false);
                else ResultThrowHelper.ThrowUninitialized("Result<T, TError>");
            }
        }

        /// <summary>Recovers a fallback value from a failed <see cref="ValueTask{TResult}"/> result.</summary>
        public ValueTask<T> RecoverAsync(Func<TError, T> fallback)
        {
            ArgumentNullException.ThrowIfNull(fallback);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Recover(fallback))
                : CoreAsync(task, fallback);

            static async ValueTask<T> CoreAsync(ValueTask<Result<T, TError>> task, Func<TError, T> fallback) =>
                (await task.ConfigureAwait(false)).Recover(fallback);
        }

        /// <summary>Recovers <paramref name="fallbackValue"/> from a failed <see cref="ValueTask{TResult}"/> result.</summary>
        public ValueTask<T> RecoverAsync(T fallbackValue)
        {
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Recover(fallbackValue))
                : CoreAsync(task, fallbackValue);

            static async ValueTask<T> CoreAsync(ValueTask<Result<T, TError>> task, T fallbackValue) =>
                (await task.ConfigureAwait(false)).Recover(fallbackValue);
        }

        /// <summary>Asynchronously recovers a fallback value from a failed <see cref="ValueTask{TResult}"/> result.</summary>
        public ValueTask<T> RecoverAsync(Func<TError, ValueTask<T>> fallbackAsync)
        {
            ArgumentNullException.ThrowIfNull(fallbackAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.RecoverValueTaskAsync(fallbackAsync)
                : CoreAsync(task, fallbackAsync);

            static async ValueTask<T> CoreAsync(ValueTask<Result<T, TError>> task, Func<TError, ValueTask<T>> fallbackAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return r.UnsafeValue;
                if (r.IsError) return await fallbackAsync(r.UnsafeError).ConfigureAwait(false);
                return ResultThrowHelper.ThrowUninitialized<T>("Result<T, TError>");
            }
        }

        /// <summary>Recovers from a failed <see cref="ValueTask{TResult}"/> result by producing a replacement result.</summary>
        public ValueTask<Result<T, TNewError>> OrElseAsync<TNewError>(Func<TError, Result<T, TNewError>> recover)
        {
            ArgumentNullException.ThrowIfNull(recover);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.OrElse(recover))
                : CoreAsync(task, recover);

            static async ValueTask<Result<T, TNewError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<TError, Result<T, TNewError>> recover) =>
                (await task.ConfigureAwait(false)).OrElse(recover);
        }

        /// <summary>Asynchronously recovers from a failed <see cref="ValueTask{TResult}"/> result by producing a replacement result.</summary>
        public ValueTask<Result<T, TNewError>> OrElseAsync<TNewError>(Func<TError, ValueTask<Result<T, TNewError>>> recoverAsync)
        {
            ArgumentNullException.ThrowIfNull(recoverAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.OrElseValueTaskAsync(recoverAsync)
                : CoreAsync(task, recoverAsync);

            static async ValueTask<Result<T, TNewError>> CoreAsync(ValueTask<Result<T, TError>> task, Func<TError, ValueTask<Result<T, TNewError>>> recoverAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return new Result<T, TNewError>(r.UnsafeValue);
                if (r.IsError) return EnsureInitialized(await recoverAsync(r.UnsafeError).ConfigureAwait(false));
                return ResultThrowHelper.ThrowUninitialized<Result<T, TNewError>>("Result<T, TError>");
            }
        }

        /// <summary>Discards the awaited success payload, converting to <see cref="ValueTask{TResult}"/> of <see cref="Result{TError}"/>.</summary>
        public ValueTask<Result<TError>> DiscardValueAsync()
        {
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.DiscardValue())
                : CoreAsync(task);

            static async ValueTask<Result<TError>> CoreAsync(ValueTask<Result<T, TError>> task) =>
                (await task.ConfigureAwait(false)).DiscardValue();
        }

        /// <summary>Unwraps the awaited <see cref="ValueTask{TResult}"/> result or throws via <paramref name="toException"/>.</summary>
        public ValueTask<T> OrThrowAsync(Func<TError, Exception> toException)
        {
            ArgumentNullException.ThrowIfNull(toException);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.OrThrow(toException))
                : CoreAsync(task, toException);

            static async ValueTask<T> CoreAsync(ValueTask<Result<T, TError>> task, Func<TError, Exception> toException) =>
                (await task.ConfigureAwait(false)).OrThrow(toException);
        }
    }

    extension<TError>(ValueTask<Result<TError>> task)
    {
        /// <summary>Maps an awaited void-equivalent <see cref="ValueTask{TResult}"/> success into a value result.</summary>
        public ValueTask<Result<T, TError>> MapAsync<T>(Func<T> map)
        {
            ArgumentNullException.ThrowIfNull(map);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Map(map))
                : CoreAsync(task, map);

            static async ValueTask<Result<T, TError>> CoreAsync(ValueTask<Result<TError>> task, Func<T> map) =>
                (await task.ConfigureAwait(false)).Map(map);
        }

        /// <summary>Asynchronously maps an awaited void-equivalent <see cref="ValueTask{TResult}"/> success into a value result.</summary>
        public ValueTask<Result<T, TError>> MapAsync<T>(Func<ValueTask<T>> mapAsync)
        {
            ArgumentNullException.ThrowIfNull(mapAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.MapValueTaskAsync(mapAsync)
                : CoreAsync(task, mapAsync);

            static async ValueTask<Result<T, TError>> CoreAsync(ValueTask<Result<TError>> task, Func<ValueTask<T>> mapAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return new Result<T, TError>(await mapAsync().ConfigureAwait(false));
                if (r.IsError) return new Result<T, TError>(r.UnsafeError);
                return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<TError>");
            }
        }

        /// <summary>Maps an awaited void-equivalent <see cref="ValueTask{TResult}"/> error value.</summary>
        public ValueTask<Result<TNewError>> MapErrorAsync<TNewError>(Func<TError, TNewError> mapError)
        {
            ArgumentNullException.ThrowIfNull(mapError);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.MapError(mapError))
                : CoreAsync(task, mapError);

            static async ValueTask<Result<TNewError>> CoreAsync(ValueTask<Result<TError>> task, Func<TError, TNewError> mapError) =>
                (await task.ConfigureAwait(false)).MapError(mapError);
        }

        /// <summary>Asynchronously maps an awaited void-equivalent <see cref="ValueTask{TResult}"/> error value.</summary>
        public ValueTask<Result<TNewError>> MapErrorAsync<TNewError>(Func<TError, ValueTask<TNewError>> mapErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(mapErrorAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.MapErrorValueTaskAsync(mapErrorAsync)
                : CoreAsync(task, mapErrorAsync);

            static async ValueTask<Result<TNewError>> CoreAsync(ValueTask<Result<TError>> task, Func<TError, ValueTask<TNewError>> mapErrorAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return new Result<TNewError>(Unit.Value);
                if (r.IsError) return new Result<TNewError>(await mapErrorAsync(r.UnsafeError).ConfigureAwait(false));
                return ResultThrowHelper.ThrowUninitialized<Result<TNewError>>("Result<TError>");
            }
        }

        /// <summary>Binds an awaited void-equivalent <see cref="ValueTask{TResult}"/> into a value result.</summary>
        public ValueTask<Result<T, TError>> BindAsync<T>(Func<Result<T, TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(bind);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Bind(bind))
                : CoreAsync(task, bind);

            static async ValueTask<Result<T, TError>> CoreAsync(ValueTask<Result<TError>> task, Func<Result<T, TError>> bind) =>
                (await task.ConfigureAwait(false)).Bind(bind);
        }

        /// <summary>Asynchronously binds an awaited void-equivalent <see cref="ValueTask{TResult}"/> into a value result.</summary>
        public ValueTask<Result<T, TError>> BindAsync<T>(Func<ValueTask<Result<T, TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(bindAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.BindValueTaskAsync(bindAsync)
                : CoreAsync(task, bindAsync);

            static async ValueTask<Result<T, TError>> CoreAsync(ValueTask<Result<TError>> task, Func<ValueTask<Result<T, TError>>> bindAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return EnsureInitialized(await bindAsync().ConfigureAwait(false));
                if (r.IsError) return new Result<T, TError>(r.UnsafeError);
                return ResultThrowHelper.ThrowUninitialized<Result<T, TError>>("Result<TError>");
            }
        }

        /// <summary>Binds an awaited void-equivalent <see cref="ValueTask{TResult}"/> synchronously.</summary>
        public ValueTask<Result<TError>> BindAsync(Func<Result<TError>> bind)
        {
            ArgumentNullException.ThrowIfNull(bind);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Bind(bind))
                : CoreAsync(task, bind);

            static async ValueTask<Result<TError>> CoreAsync(ValueTask<Result<TError>> task, Func<Result<TError>> bind) =>
                (await task.ConfigureAwait(false)).Bind(bind);
        }

        /// <summary>Binds an awaited void-equivalent <see cref="ValueTask{TResult}"/> asynchronously.</summary>
        public ValueTask<Result<TError>> BindAsync(Func<ValueTask<Result<TError>>> bindAsync)
        {
            ArgumentNullException.ThrowIfNull(bindAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.BindValueTaskAsync(bindAsync)
                : CoreAsync(task, bindAsync);

            static async ValueTask<Result<TError>> CoreAsync(ValueTask<Result<TError>> task, Func<ValueTask<Result<TError>>> bindAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return EnsureInitialized(await bindAsync().ConfigureAwait(false));
                if (r.IsError) return r;
                return ResultThrowHelper.ThrowUninitialized<Result<TError>>("Result<TError>");
            }
        }

        /// <summary>Ensures <paramref name="predicate"/> holds on the awaited <see cref="ValueTask{TResult}"/> result.</summary>
        public ValueTask<Result<TError>> EnsureAsync(Func<bool> predicate, TError error)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Ensure(predicate, error))
                : CoreAsync(task, predicate, error);

            static async ValueTask<Result<TError>> CoreAsync(ValueTask<Result<TError>> task, Func<bool> predicate, TError error) =>
                (await task.ConfigureAwait(false)).Ensure(predicate, error);
        }

        /// <summary>Ensures <paramref name="predicate"/> holds on the awaited <see cref="ValueTask{TResult}"/> result, lazily building an error.</summary>
        public ValueTask<Result<TError>> EnsureAsync(Func<bool> predicate, Func<TError> onFail)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            ArgumentNullException.ThrowIfNull(onFail);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Ensure(predicate, onFail))
                : CoreAsync(task, predicate, onFail);

            static async ValueTask<Result<TError>> CoreAsync(ValueTask<Result<TError>> task, Func<bool> predicate, Func<TError> onFail) =>
                (await task.ConfigureAwait(false)).Ensure(predicate, onFail);
        }

        /// <summary>Executes <paramref name="action"/> on a succeeded <see cref="ValueTask{TResult}"/> result.</summary>
        public ValueTask<Result<TError>> TapAsync(Action action)
        {
            ArgumentNullException.ThrowIfNull(action);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Tap(action))
                : CoreAsync(task, action);

            static async ValueTask<Result<TError>> CoreAsync(ValueTask<Result<TError>> task, Action action) =>
                (await task.ConfigureAwait(false)).Tap(action);
        }

        /// <summary>Asynchronously executes <paramref name="actionAsync"/> on a succeeded <see cref="ValueTask{TResult}"/> result.</summary>
        public ValueTask<Result<TError>> TapAsync(Func<ValueTask> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(actionAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.TapValueTaskAsync(actionAsync)
                : CoreAsync(task, actionAsync);

            static async ValueTask<Result<TError>> CoreAsync(ValueTask<Result<TError>> task, Func<ValueTask> actionAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) await actionAsync().ConfigureAwait(false);
                else if (r.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
                return r;
            }
        }

        /// <summary>Executes <paramref name="action"/> on a failed <see cref="ValueTask{TResult}"/> result.</summary>
        public ValueTask<Result<TError>> TapErrorAsync(Action<TError> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.TapError(action))
                : CoreAsync(task, action);

            static async ValueTask<Result<TError>> CoreAsync(ValueTask<Result<TError>> task, Action<TError> action) =>
                (await task.ConfigureAwait(false)).TapError(action);
        }

        /// <summary>Asynchronously executes <paramref name="actionAsync"/> on a failed <see cref="ValueTask{TResult}"/> result.</summary>
        public ValueTask<Result<TError>> TapErrorAsync(Func<TError, ValueTask> actionAsync)
        {
            ArgumentNullException.ThrowIfNull(actionAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.TapErrorValueTaskAsync(actionAsync)
                : CoreAsync(task, actionAsync);

            static async ValueTask<Result<TError>> CoreAsync(ValueTask<Result<TError>> task, Func<TError, ValueTask> actionAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsError) await actionAsync(r.UnsafeError).ConfigureAwait(false);
                else if (r.IsUninitialized) ResultThrowHelper.ThrowUninitialized("Result<TError>");
                return r;
            }
        }

        /// <summary>Matches an awaited void-equivalent <see cref="ValueTask{TResult}"/> result into <typeparamref name="TOut"/>.</summary>
        public ValueTask<TOut> MatchAsync<TOut>(Func<TOut> onOk, Func<TError, TOut> onError)
        {
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.Match(onOk, onError))
                : CoreAsync(task, onOk, onError);

            static async ValueTask<TOut> CoreAsync(ValueTask<Result<TError>> task, Func<TOut> onOk, Func<TError, TOut> onError) =>
                (await task.ConfigureAwait(false)).Match(onOk, onError);
        }

        /// <summary>Asynchronously matches an awaited void-equivalent <see cref="ValueTask{TResult}"/> result into <typeparamref name="TOut"/>.</summary>
        public ValueTask<TOut> MatchAsync<TOut>(Func<ValueTask<TOut>> onOkAsync, Func<TError, ValueTask<TOut>> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.MatchValueTaskAsync(onOkAsync, onErrorAsync)
                : CoreAsync(task, onOkAsync, onErrorAsync);

            static async ValueTask<TOut> CoreAsync(ValueTask<Result<TError>> task, Func<ValueTask<TOut>> onOkAsync, Func<TError, ValueTask<TOut>> onErrorAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return await onOkAsync().ConfigureAwait(false);
                if (r.IsError) return await onErrorAsync(r.UnsafeError).ConfigureAwait(false);
                return ResultThrowHelper.ThrowUninitialized<TOut>("Result<TError>");
            }
        }

        /// <summary>Invokes either <paramref name="onOk"/> or <paramref name="onError"/> on the awaited void-equivalent <see cref="ValueTask{TResult}"/>.</summary>
        public ValueTask SwitchAsync(Action onOk, Action<TError> onError)
        {
            ArgumentNullException.ThrowIfNull(onOk);
            ArgumentNullException.ThrowIfNull(onError);
            if (task.IsCompletedSuccessfully) { task.Result.Switch(onOk, onError); return ValueTask.CompletedTask; }
            return CoreAsync(task, onOk, onError);

            static async ValueTask CoreAsync(ValueTask<Result<TError>> task, Action onOk, Action<TError> onError) =>
                (await task.ConfigureAwait(false)).Switch(onOk, onError);
        }

        /// <summary>Asynchronously invokes either <paramref name="onOkAsync"/> or <paramref name="onErrorAsync"/> on the awaited void-equivalent <see cref="ValueTask{TResult}"/>.</summary>
        public ValueTask SwitchAsync(Func<ValueTask> onOkAsync, Func<TError, ValueTask> onErrorAsync)
        {
            ArgumentNullException.ThrowIfNull(onOkAsync);
            ArgumentNullException.ThrowIfNull(onErrorAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.SwitchValueTaskAsync(onOkAsync, onErrorAsync)
                : CoreAsync(task, onOkAsync, onErrorAsync);

            static async ValueTask CoreAsync(ValueTask<Result<TError>> task, Func<ValueTask> onOkAsync, Func<TError, ValueTask> onErrorAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) await onOkAsync().ConfigureAwait(false);
                else if (r.IsError) await onErrorAsync(r.UnsafeError).ConfigureAwait(false);
                else ResultThrowHelper.ThrowUninitialized("Result<TError>");
            }
        }

        /// <summary>Recovers from a failed void-equivalent <see cref="ValueTask{TResult}"/> by producing a replacement result.</summary>
        public ValueTask<Result<TNewError>> OrElseAsync<TNewError>(Func<TError, Result<TNewError>> recover)
        {
            ArgumentNullException.ThrowIfNull(recover);
            return task.IsCompletedSuccessfully
                ? ValueTask.FromResult(task.Result.OrElse(recover))
                : CoreAsync(task, recover);

            static async ValueTask<Result<TNewError>> CoreAsync(ValueTask<Result<TError>> task, Func<TError, Result<TNewError>> recover) =>
                (await task.ConfigureAwait(false)).OrElse(recover);
        }

        /// <summary>Asynchronously recovers from a failed void-equivalent <see cref="ValueTask{TResult}"/> by producing a replacement result.</summary>
        public ValueTask<Result<TNewError>> OrElseAsync<TNewError>(Func<TError, ValueTask<Result<TNewError>>> recoverAsync)
        {
            ArgumentNullException.ThrowIfNull(recoverAsync);
            return task.IsCompletedSuccessfully
                ? task.Result.OrElseValueTaskAsync(recoverAsync)
                : CoreAsync(task, recoverAsync);

            static async ValueTask<Result<TNewError>> CoreAsync(ValueTask<Result<TError>> task, Func<TError, ValueTask<Result<TNewError>>> recoverAsync)
            {
                var r = await task.ConfigureAwait(false);
                if (r.IsOk) return new Result<TNewError>(Unit.Value);
                if (r.IsError) return EnsureInitialized(await recoverAsync(r.UnsafeError).ConfigureAwait(false));
                return ResultThrowHelper.ThrowUninitialized<Result<TNewError>>("Result<TError>");
            }
        }

        /// <summary>Throws via <paramref name="toException"/> when the awaited void-equivalent <see cref="ValueTask{TResult}"/> failed.</summary>
        public ValueTask OrThrowAsync(Func<TError, Exception> toException)
        {
            ArgumentNullException.ThrowIfNull(toException);
            if (task.IsCompletedSuccessfully) { task.Result.OrThrow(toException); return ValueTask.CompletedTask; }
            return CoreAsync(task, toException);

            static async ValueTask CoreAsync(ValueTask<Result<TError>> task, Func<TError, Exception> toException) =>
                (await task.ConfigureAwait(false)).OrThrow(toException);
        }
    }
}
