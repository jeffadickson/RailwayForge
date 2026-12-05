# RailwayForge Rust Port

Zero-dependency Rust (Edition 2024, `#![forbid(unsafe_code)]`) implementation of RailwayForge.

## Features
- `ForgeResult<T, E>` & `UnitResult<E>`: `#[must_use]` (`RF0001`), disjoint typed `enum` storage (`Ok`/`Err` with zero heap boxing), seamless `From` / `Into` conversion with `std::result::Result`, and `RailwayExt` combinators on both types.
- `combine2`/`3`/`4`, `zip2`/`3`/`4`, `collect`, `partition`, fail-fast `traverse`, `traverse_all`, and `ValidationBag<E>`.
- `ForgeError` (7 closed domain variants implementing `std::error::Error` and `Display`), RFC 9457 `ProblemDetails` with default redaction of `ForgeError::Unexpected`, and `TelemetryRecorder` (`trace(...)`).

## Build, Lint, Test & Run Examples

```bash
cargo fmt --check
cargo clippy --all-targets -- -D warnings
cargo test
cargo test --release

cargo run --example order_pipeline
cargo run --example validation_and_batch
cargo run --example problem_details_and_telemetry
```

Included runnable examples (`examples/`):
- `order_pipeline` — typed `ForgeResult<T, E>` / `UnitResult<E>` chains (`map`, `and_then`, `ensure`, `tap`, `or_else`) and `std::result::Result` interop
- `validation_and_batch` — `ValidationBag<E>`, `combine3`, `zip3`, `partition`, fail-fast `traverse`, and `traverse_all`
- `problem_details_and_telemetry` — RFC 9457 `ProblemDetails` JSON output with `ForgeError::Unexpected` redaction and `TelemetryRecorder` tracing
