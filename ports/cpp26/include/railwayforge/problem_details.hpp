#pragma once

#include "error.hpp"
#include "result.hpp"

#include <cstdio>
#include <map>
#include <optional>
#include <span>
#include <stdexcept>
#include <string>
#include <string_view>
#include <vector>

namespace railwayforge {

struct ProblemErrorItem final {
    std::string code;
    std::string message;
};

/// RFC 9457 ProblemDetails payload with JSON serialization and strict Unexpected exception redaction by default.
struct ProblemDetails final {
    std::optional<std::string> type{};
    std::string title;
    int status{500};
    std::string detail;
    std::optional<std::string> instance{};
    std::string code;
    std::map<std::string, std::string> extensions{};
    std::vector<ProblemErrorItem> errors{};

    [[nodiscard]] static std::string escape_json(std::string_view input) {
        std::string out;
        out.reserve(input.size() + 8);
        for (unsigned char ch : input) {
            switch (ch) {
            case '"': out += "\\\""; break;
            case '\\': out += "\\\\"; break;
            case '\b': out += "\\b"; break;
            case '\f': out += "\\f"; break;
            case '\n': out += "\\n"; break;
            case '\r': out += "\\r"; break;
            case '\t': out += "\\t"; break;
            default:
                if (ch < 0x20) {
                    char buf[7];
                    std::snprintf(buf, sizeof(buf), "\\u%04X", static_cast<unsigned int>(ch));
                    out += buf;
                } else {
                    out.push_back(static_cast<char>(ch));
                }
                break;
            }
        }
        return out;
    }

    [[nodiscard]] std::string to_json() const {
        std::string json = "{";
        bool first = true;
        auto comma = [&]() {
            if (!first) json += ',';
            first = false;
        };
        auto emit_str = [&](std::string_view k, std::string_view v) {
            comma();
            json += '"';
            json += escape_json(k);
            json += "\":\"";
            json += escape_json(v);
            json += '"';
        };

        if (type.has_value()) emit_str("type", *type);
        emit_str("title", title);
        comma();
        json += "\"status\":";
        json += std::to_string(status);
        emit_str("detail", detail);
        if (instance.has_value()) emit_str("instance", *instance);
        emit_str("code", code);

        for (const auto& [k, v] : extensions) {
            emit_str(k, v);
        }

        if (!errors.empty()) {
            comma();
            json += "\"errors\":[";
            for (std::size_t i = 0; i < errors.size(); ++i) {
                if (i > 0) json += ',';
                json += "{\"code\":\"";
                json += escape_json(errors[i].code);
                json += "\",\"message\":\"";
                json += escape_json(errors[i].message);
                json += "\"}";
            }
            json += ']';
        }
        json += '}';
        return json;
    }
};

[[nodiscard]] inline ProblemDetails to_problem_details(
    const ForgeError& error,
    bool include_exception_details = false)
{
    ProblemDetails pd{
        .type = std::nullopt,
        .title = std::string(error.title()),
        .status = error.http_status(),
        .detail = std::string(error.message()),
        .instance = std::nullopt,
        .code = std::string(error.code()),
    };

    error.visit([&]<typename V>(const V& v) {
        if constexpr (std::same_as<V, ForgeError::Validation>) {
            pd.extensions.emplace("field", v.field);
        } else if constexpr (std::same_as<V, ForgeError::NotFound>) {
            pd.extensions.emplace("resource", v.resource);
            pd.extensions.emplace("id", v.id);
        } else if constexpr (std::same_as<V, ForgeError::Conflict>) {
            pd.extensions.emplace("target", v.target);
        } else if constexpr (std::same_as<V, ForgeError::Forbidden>) {
            pd.extensions.emplace("operation", v.operation);
        } else if constexpr (std::same_as<V, ForgeError::Unavailable>) {
            pd.extensions.emplace("dependency", v.dependency);
        } else if constexpr (std::same_as<V, ForgeError::Unexpected>) {
            if (!include_exception_details) {
                pd.detail = "An unexpected error occurred.";
            } else if (v.exception_type.has_value()) {
                pd.extensions.emplace("exceptionType", *v.exception_type);
            }
        }
    });

    return pd;
}

/// Converts a ContextualError<ForgeError> into ProblemDetails, redacting operational context
/// breadcrumbs by default unless include_context_details is true.
[[nodiscard]] inline ProblemDetails to_problem_details(
    const ContextualError<ForgeError>& error,
    bool include_exception_details = false,
    bool include_context_details = false)
{
    auto pd = to_problem_details(error.cause(), include_exception_details);
    if (include_context_details && error.has_context()) {
        pd.extensions.emplace("context", error.format_context_trail(" -> "));
    }
    return pd;
}

[[nodiscard]] inline ProblemDetails to_problem_details(
    std::span<const ForgeError> errors,
    bool include_exception_details = false)
{
    if (errors.empty()) {
        throw std::invalid_argument("Error list cannot be empty.");
    }
    if (errors.size() == 1) {
        return to_problem_details(errors.front(), include_exception_details);
    }

    ProblemDetails pd{
        .type = std::nullopt,
        .title = "One or more validation errors occurred.",
        .status = 400,
        .detail = std::to_string(errors.size()) + " errors occurred.",
        .instance = std::nullopt,
        .code = "VALIDATION_MULTIPLE",
    };
    pd.errors.reserve(errors.size());
    for (const auto& err : errors) {
        std::string msg = (!include_exception_details && err.is_unexpected())
            ? "An unexpected error occurred."
            : std::string(err.message());
        pd.errors.push_back(ProblemErrorItem{std::string(err.code()), std::move(msg)});
    }
    return pd;
}

template <typename T>
[[nodiscard]] ProblemDetails result_to_problem_or_default(
    const Result<T, ForgeError>& result,
    bool include_exception_details = false)
{
    if (result.is_ok()) {
        throw std::logic_error("Result is Ok; no ProblemDetails to generate.");
    }
    return to_problem_details(result.error(), include_exception_details);
}

} // namespace railwayforge
