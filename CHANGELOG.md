# Changelog

All notable changes to RailwayForge are documented in this file.

## [1.1.0] - 2026-12-05

### Added
- **Zero-Allocation `TState` Overloads & Full Combinator Symmetry:** Added closure-free state-passing overloads across `Result`, `ResultCombinators`, `ResultAggregation`, and `ValidationBag`, plus 3/4-arg `Combine`/`Zip` (with selectors and unit variants), `ZipAsync`, `CollectAsync` (`Task` & `IAsyncEnumerable`), and `TraverseValueTaskAsync`/`TraverseAllAsync`.
- **NativeAOT & Trimming Readiness:** Enabled `<IsTrimmable>true</IsTrimmable>` and `<IsAotCompatible>true</IsAotCompatible>` on `RailwayForge`, `RailwayForge.AspNetCore`, and `RailwayForge.OpenTelemetry`; replaced reflection-based `ProblemErrorItem[]` serialization with source-generated `ProblemErrorJsonContext`.
- **ASP.NET Core & OpenTelemetry Polish:** Replaced closure allocations in `ToHttpResult` / `ToCreatedHttpResult` with non-boxing `TryGetValue`, added `IHttpError.Type`/`Instance` and RFC 9457 reserved-key / `StatusCode` guards, added `TraceValueTaskAsync`, `ActivityKind` & `CancellationToken` support, zero-listener fast-paths, `outcome` duration tags, and `activity.AddException(ex)`.
- **C++26 Port (`ports/cpp26/`):** Header-only zero-dependency C++26 implementation (`Result<T, E>` with `deducing this`, `= delete("...")`, `constexpr` laws, `std::expected` interop, `ForgeError`, `ValidationBag`, `ProblemDetails` JSON, `TelemetrySink`, CMake + CTest suite).
- **Rust Port (`ports/rust/`):** Zero-dependency Rust Edition 2024 crate (`#![forbid(unsafe_code)]`, `#[must_use]` `ForgeResult<T, E>`, `RailwayExt`, `ForgeError`, `ValidationBag`, `ProblemDetails` JSON, `TelemetryRecorder`, property/fuzz tests, and `cargo-fuzz` harness).
- **Property, Fuzz & Mutation Verification:** Added `CsCheck` & `Hedgehog` property suites, C# & Rust fuzz targets, and hardened tests with `dotnet-stryker` and `cargo-mutants` (64/67 viable Rust mutants caught / 95.5%).

### Changed & Fixed
- **Async Exception Boundary Safety:** Fixed `TryAsync` and `TryValueTaskAsync` cancellation propagation across mixed/nested `AggregateException`s and already-faulted `IValueTaskSource`s, and moved `mapException` invocation outside outer `try` blocks.
- **Roslyn Analyzer Hardening (`RF0001`–`RF0003`):** Expanded detection for unawaited `Task`/`ValueTask`/`Configured*Awaitable`/`Nullable`, arrow methods, lambdas, local functions, non-empty `Result` arrays & `stackalloc`, `var` declarators, type aliases, discards, `dynamic`/`struct`/`Nullable<T>` overlaps, and fixed `CrefTypeParameterSymbol` `AD0001` crash risks. Promoted `RF0001`–`RF0003` to `AnalyzerReleases.Shipped.md`.
- **Packaging & CI:** Added `PackageReadmeFile`, SourceLink (`PublishRepositoryUrl`, `EmbedUntrackedSources`, `ContinuousIntegrationBuild`), `.snupkg` symbols, `PrivateAssets="all"` on analyzer references, fixed `release.yml` SemVer resolution, and multi-targeted `RailwayForge.Tests` to `net10.0;net11.0`.
- **WebDemo:** Fixed XSS via HTML escaping in `wwwroot/index.html`, added atomic stock reservation with `_inventoryEpoch` compensation protection, and token masking.

## [1.0.0]
- Initial release of `RailwayForge`, `RailwayForge.Analyzers`, `RailwayForge.AspNetCore`, `RailwayForge.OpenTelemetry`, `formal/RailwayLaws.dfy`, `benchmarks/RailwayForge.Bench`, and `samples/RailwayForge.WebDemo`.
