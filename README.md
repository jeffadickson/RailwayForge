# RailwayForge

**Zero-boxing `.NET 10 / .NET 11 (C# 15)` Errors-as-Values & Railway-Oriented Programming suite**, backed by native C# 15 `[Union]` structs on .NET 11 (with identical zero-boxing stack layout on .NET 10), NativeAOT/Trimming readiness (`IsTrimmable`, `IsAotCompatible`), Roslyn compile-time `#[must_use]` analyzers, RFC 9457 ASP.NET Core `ProblemDetails`, zero-dependency OpenTelemetry instrumentation, **Dafny-verified core monad & functor laws**, and **C++26 & Rust ports**.

## Why RailwayForge?

C# 15 introduces native `union` types and `closed` hierarchies—but raw syntactic `union Result<T, E>(T, E)` declarations still leave critical production gaps:
1. **Value-type boxing:** Syntactic `union` types store values in `object?`, allocating on every hot-path `Result<int, TError>`. RailwayForge hand-implements C# 15's `[Union]` / `IUnion` protocol with typed struct fields, `[MethodImpl(AggressiveInlining)]`, `TryGetValue` / `TryGetOk` / `TryGetError` accessors, and closure-free `TState` state-passing combinators: **0 bytes allocated** across 1,000,000 iterations while preserving native C# 15 implicit conversions and exhaustive `switch` checking on .NET 11.
2. **Silent discards (`RF0001`), uninitialized structs (`RF0002`), and ambiguous same-type unions (`RF0003`):** `RailwayForge.Analyzers` catches ignored `Result`/`Task<Result>`/`ValueTask<Result>` values, uninitialized `default`/`new()`/`new Result[N]`/`stackalloc` unions, and overlapping `Result<T, T>` / subtype / nullable pairs at compile time.
3. **Sync, `Task`, `ValueTask`, and `IAsyncEnumerable` combinators:** C# 15 extension blocks for `Map`, `Bind`, `MapError`, `Ensure`, `Tap`, `TapError`, `Recover`, `OrElse`, `OrThrow`, `Match`, `Switch`, state-passing zero-alloc overloads, `Combine` (2/3/4-arg), `Zip` (2/3/4-arg), `Collect`/`CollectAsync`, `Partition`, `Traverse`/`TraverseAsync`/`TraverseAll`, `ValidationBag<TError>`, and `Result.FromCondition`/`FromNullable`/`FromTry`/`Try`/`TryAsync`/`TryValueTaskAsync`.
4. **Formally verified algebra + Polyglot parity:** [`formal/RailwayLaws.dfy`](formal/RailwayLaws.dfy) proves core Functor, Monad, Short-Circuit, Guard, Recovery, Multi-Error Accumulation, 3-state `[Union]` Uninitialized-Unreachability, `Partition` Conservation, `Traverse` Fail-Fast First-Error, `ValidationBag` Monotonicity, and Append-Only History invariants in Dafny 4.11 (**46 verified, 0 errors**). Full C++26 (`ports/cpp26/`) and Rust (`ports/rust/`) ports preserve the same core semantics.

## Benchmark (1,000,000 iterations, .NET 11.0.100 Release)

| Implementation | Time (1M ops) | Allocated |
|---|---|---|
| `RailwayForge` `[Union]` `switch` (`NoInline`) | **11.99 ms** | **0 B** |
| `RailwayForge` pipeline (`Map` + `Ensure` + `Recover`) | **6.97 ms** | **0 B** |
| `RailwayForge` `TState` pipeline (closure-free) | **16.08 ms** | **0 B** |
| `RailwayForge` `ValueTask` sync pipeline | **18.89 ms** | **0 B** |
| `RailwayForge` `Span` `Traverse` (100k x 8) | **42.50 ms** | **0 B** |
| `RailwayForge` `ValidationBag` (reused happy path) | **15.04 ms** | **0 B** |
| Syntactic boxed C# 15 `union` (`object?` backing, `NoInline`) | 17.60 ms | 24,000,000 B |
| `try`/`catch` exceptions (50,000 ops, 12.5% failure) | 23.33 ms | 1,850,000 B |

## Installation (NuGet)

```bash
dotnet add package RailwayForge
dotnet add package RailwayForge.Analyzers     # Compile-time RF0001/RF0002/RF0003 diagnostics
dotnet add package RailwayForge.AspNetCore    # RFC 9457 ProblemDetails & Minimal API adapters (.NET 11)
dotnet add package RailwayForge.OpenTelemetry # Zero-dep ActivitySource & Meter instrumentation
```

## Packages & Ports

| Component | Target / Toolchain | Dependencies | Purpose |
|---|---|---|---|
| `RailwayForge` | `net10.0;net11.0` (`IsTrimmable`, `IsAotCompatible`) | **Zero** | Zero-boxing `[Union]` `Result<T, TError>`, `Result<TError>`, `Unit`, sync/`TState`/`Task`/`ValueTask` combinators, aggregation, `ValidationBag`, `closed ForgeError` |
| `RailwayForge.Analyzers` | `netstandard2.0` | Roslyn (dev only) | Compile-time `RF0001`, `RF0002`, `RF0003` diagnostics |
| `RailwayForge.AspNetCore` | `net11.0` (`IsTrimmable`, `IsAotCompatible`) | `Microsoft.AspNetCore.App` | Zero-closure `TryGetValue` → RFC 9457 `ProblemDetails` with default `Unexpected` redaction & source-generated JSON serialization |
| `RailwayForge.OpenTelemetry` | `net10.0;net11.0` (`IsTrimmable`, `IsAotCompatible`) | **Zero** (BCL `System.Diagnostics`) | `Trace` / `TraceAsync` / `TraceValueTaskAsync` spans, duration `outcome` tags, exception events, zero-listener fast-paths |
| [`ports/cpp26`](ports/cpp26/README.md) | C++26 (Clang 23.1.6 `-std=c++26 -Werror`) | **Zero** (STL only) | Header-only `Result<T, E>` (`= delete("...")`, `deducing this`, `constexpr`, `std::expected`), `ForgeError`, `ValidationBag`, `ProblemDetails` JSON, `TelemetrySink` |
| [`ports/rust`](ports/rust/README.md) | Rust Edition 2024 (`#![forbid(unsafe_code)]`) | **Zero** (std only) | `#[must_use]` `ForgeResult<T, E>`, `RailwayExt` on `Result<T, E>`, 7-variant `ForgeError`, `ValidationBag`, `ProblemDetails` JSON, `TelemetryRecorder` |
| [`samples/RailwayForge.WebDemo`](samples/RailwayForge.WebDemo/) | ASP.NET Core 11 | Local workspace | Interactive Order Fulfillment pipeline with `_inventoryEpoch` race protection, token masking, and live RFC 9457 inspector |

## Quick Start

```csharp
using RailwayForge;

public closed record class OrderError(string Code, string Message) : IForgeError
{
    public sealed record class NotFound(string Id) : OrderError("NOT_FOUND", $"Order '{Id}' not found.");
    public sealed record class InvalidAmount(decimal Amount) : OrderError("INVALID_AMOUNT", $"Amount {Amount} must be > 0.");
}

static Result<decimal, OrderError> ValidateOrder(string id, decimal amount)
{
    if (string.IsNullOrWhiteSpace(id)) return new OrderError.NotFound(id);
    if (amount <= 0) return new OrderError.InvalidAmount(amount);
    return amount;
}

// Native C# 15 exhaustive switch — zero boxing, zero wildcard required!
string message = ValidateOrder("ord-1", 49.95m)
    .Map(a => a * 1.08m)
    .Ensure(total => total < 10_000m, total => new OrderError.InvalidAmount(total))
    switch
    {
        decimal total => $"Charged {total:C}",
        OrderError.NotFound e => $"404: {e.Message}",
        OrderError.InvalidAmount e => $"400: {e.Message}",
    };
```

### Multi-Error Validation (`ValidationBag<TError>`)

```csharp
var bag = new ValidationBag<ForgeError>();
bag.Check(!string.IsNullOrWhiteSpace(email), new ForgeError.Validation("email", "Email is required."))
   .Check(age >= 18, new ForgeError.Validation("age", "Must be 18 or older."));

Result<User, IReadOnlyList<ForgeError>> userResult = bag.Build(() => new User(email, age));
```

### ASP.NET Core Minimal APIs (`RailwayForge.AspNetCore`)

```csharp
app.MapGet("/orders/{id}", (string id) =>
    GetOrder(id).ToHttpResult()); // 200 OK or exhaustive RFC 9457 ProblemDetails
```

### OpenTelemetry (`RailwayForge.OpenTelemetry`)

```csharp
var result = await activitySource.TraceAsync("orders.charge", () => ChargeOrderAsync(id));
```

## Analyzer Rules (`RailwayForge.Analyzers`)

| Rule ID | Severity | Description |
|---|---|---|
| `RF0001` | Warning | Result value is discarded without inspection (use `_ = ...` to discard intentionally) |
| `RF0002` | Warning | Uninitialized `default`, parameterless `new()`, non-empty `new Result[N]`, or `stackalloc Result[N]` |
| `RF0003` | Warning | `Result<T, TError>` uses identical or implicitly overlapping types for `T` and `TError` |

## Testing, Property Verification, Fuzzing & Mutation Suites

- **C# Multi-Target Suite (`net10.0` & `net11.0`):** `61/61` tests passing on `.NET 10.0` and `80/80` tests passing on `.NET 11.0`, including **CsCheck 5.0.2**, **Hedgehog 2.0.4**, and adversarial byte-stream/JSON/analyzer **fuzz targets**.
- **C# Mutation Testing (`dotnet-stryker 5.2.0`):** Verified against `src/RailwayForge/RailwayForge.csproj` (`net10.0`): 3,106 mutants generated, 1,729 covered tested (`775 Killed`, `37 Timeout`, `ForgeError.cs` 100%, `Unit.cs` 100%, `ValidationBag.cs` 76.83%, `Result.cs` 64.19%, overall 33.64%).
- **C++26 Suite (`ports/cpp26/`):** `constexpr` `static_assert` functor/monad proofs, move-only destructor balance, 1,000-iteration property checks, `ValidationBag`, `ProblemDetails`, and `TelemetrySink` — **100% passing** under Clang 23.1.6 `-std=c++26 -Wall -Wextra -Wpedantic -Werror`.
- **Rust Suite (`ports/rust/`):** Unit/property tests + **55,000 adversarial fuzz iterations** (`tests/fuzz_targets.rs`) + `ports/rust/fuzz/` (`cargo-fuzz` harness), `cargo fmt --check`, `cargo clippy --all-targets -- -D warnings`, and **`cargo-mutants` 27.1.0**: **64/67 viable mutants caught (95.5% score; 100% of non-equivalent killable mutants)** across 145 tested mutants.

## Build & Verify

```bash
# C# (.NET 10 & 11)
dotnet build RailwayForge.sln -c Release /warnaserror
dotnet test RailwayForge.sln -c Release --no-build
dotnet run --project samples/RailwayForge.Examples
dotnet run --project samples/RailwayForge.WebDemo
dotnet run -c Release --project benchmarks/RailwayForge.Bench

# C++26 (Clang 23+)
cmake -S ports/cpp26 -B ports/cpp26/build -G Ninja -DCMAKE_CXX_COMPILER=clang++ -DCMAKE_BUILD_TYPE=Release
cmake --build ports/cpp26/build
ctest --test-dir ports/cpp26/build --output-on-failure --verbose

# Rust (Edition 2024)
cargo fmt --manifest-path ports/rust/Cargo.toml -- --check
cargo clippy --manifest-path ports/rust/Cargo.toml --all-targets -- -D warnings
cargo test --manifest-path ports/rust/Cargo.toml --release
cargo run --manifest-path ports/rust/Cargo.toml --example order_pipeline
cargo run --manifest-path ports/rust/Cargo.toml --example validation_and_batch
cargo run --manifest-path ports/rust/Cargo.toml --example problem_details_and_telemetry
```
