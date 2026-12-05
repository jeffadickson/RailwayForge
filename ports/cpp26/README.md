# RailwayForge C++26 Port

Header-only, zero-dependency C++26 implementation of RailwayForge (`-std=c++26`, tested with Clang 23.1.6).

## Key Features
- `Result<T, E>` & `UnitResult<E>`: `[[nodiscard]]`, C++26 `= delete("...")` default construction guard (`RF0002`), `static_assert(!std::same_as<T, E>)` (`RF0003`), `constexpr` stack storage (`std::variant`), and `std::expected<T, E>` interoperability.
- C++26 **`deducing this`** combinators (`map`, `map_error`, `bind`, `and_then`, `ensure`, `tap`, `tap_error`, `recover`, `or_else`, `match`, `switch_on`, `discard_value`, `or_throw`) supporting move-only types cleanly.
- `combine` (2/3/4-arg), `zip` (2/3/4-arg + selector), `collect`, `partition`, fail-fast `traverse`, `traverse_all`, and `ValidationBag<E>`.
- `ForgeError` (7 closed variants), RFC 9457 `ProblemDetails` with default `Unexpected` redaction & JSON serialization, and `TelemetrySink` (`trace(...)`).

## Build, Test & Run Examples

```bash
cmake -S ports/cpp26 -B ports/cpp26/build -G Ninja -DCMAKE_CXX_COMPILER=clang++ -DCMAKE_BUILD_TYPE=Release
cmake --build ports/cpp26/build
ctest --test-dir ports/cpp26/build --output-on-failure --verbose
```

Included runnable examples (`examples/`):
- `order_pipeline` — move-only `Result<T, E>` pipelines, `UnitResult<E>`, `and_then`/`map`/`ensure`/`tap`, and `std::expected` interop
- `validation_and_batch` — `ValidationBag<E>`, `combine`, `zip`, `partition`, fail-fast `traverse`, and `traverse_all`
- `problem_details_and_telemetry` — RFC 9457 `ProblemDetails` JSON serialization with `Unexpected` redaction and `TelemetrySink` tracing
