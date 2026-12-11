#pragma once

#include "error.hpp"
#include "result.hpp"

#include <chrono>
#include <cstdint>
#include <exception>
#include <functional>
#include <string>
#include <string_view>
#include <typeinfo>
#include <vector>

namespace railwayforge {

enum class Outcome {
    Ok,
    Error,
    Exception,
};

struct TelemetryEvent final {
    std::string operation;
    Outcome outcome;
    std::string error_code{};
    double duration_ms{0.0};
};

class TelemetrySink final {
    std::uint64_t total_{0};
    std::uint64_t errors_{0};
    std::uint64_t exceptions_{0};
    std::vector<TelemetryEvent> events_{};

public:
    void record_ok(std::string_view operation, double duration_ms) {
        ++total_;
        events_.push_back(TelemetryEvent{std::string(operation), Outcome::Ok, {}, duration_ms});
    }

    void record_error(std::string_view operation, std::string_view error_code, double duration_ms) {
        ++total_;
        ++errors_;
        events_.push_back(TelemetryEvent{
            std::string(operation),
            Outcome::Error,
            error_code.empty() ? "unknown" : std::string(error_code),
            duration_ms,
        });
    }

    void record_exception(std::string_view operation, std::string_view ex_name, double duration_ms) {
        ++total_;
        ++errors_;
        ++exceptions_;
        events_.push_back(TelemetryEvent{
            std::string(operation),
            Outcome::Exception,
            std::string(ex_name),
            duration_ms,
        });
    }

    [[nodiscard]] std::uint64_t total_count() const noexcept { return total_; }
    [[nodiscard]] std::uint64_t error_count() const noexcept { return errors_; }
    [[nodiscard]] std::uint64_t exception_count() const noexcept { return exceptions_; }
    [[nodiscard]] const std::vector<TelemetryEvent>& events() const noexcept { return events_; }
};

namespace detail {

template <typename E>
inline std::string extract_error_code(const E& err) {
    if constexpr (detail::is_contextual_error_v<E>) {
        return extract_error_code(err.cause());
    } else if constexpr (std::same_as<std::remove_cvref_t<E>, ForgeError>) {
        return std::string(err.code());
    } else if constexpr (requires { err.code(); }) {
        return std::string(err.code());
    } else if constexpr (std::ranges::range<E>) {
        return "VALIDATION_MULTIPLE";
    } else {
        return typeid(E).name();
    }
}

} // namespace detail

template <typename Fn>
[[nodiscard]] auto trace(std::string_view operation_name, TelemetrySink& sink, Fn&& work) {
    const auto start = std::chrono::steady_clock::now();
    try {
        auto result = std::invoke(std::forward<Fn>(work));
        const double ms = std::chrono::duration<double, std::milli>(std::chrono::steady_clock::now() - start).count();
        if (result.is_ok()) {
            sink.record_ok(operation_name, ms);
        } else {
            sink.record_error(operation_name, detail::extract_error_code(result.error()), ms);
        }
        return result;
    } catch (const std::exception& ex) {
        const double ms = std::chrono::duration<double, std::milli>(std::chrono::steady_clock::now() - start).count();
        sink.record_exception(operation_name, typeid(ex).name(), ms);
        throw;
    } catch (...) {
        const double ms = std::chrono::duration<double, std::milli>(std::chrono::steady_clock::now() - start).count();
        sink.record_exception(operation_name, "unknown_exception", ms);
        throw;
    }
}

} // namespace railwayforge
