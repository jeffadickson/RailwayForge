#pragma once

#include <exception>
#include <optional>
#include <stdexcept>
#include <string>
#include <string_view>
#include <utility>
#include <variant>

namespace railwayforge {

/// Closed discriminated domain error hierarchy matching C# RailwayForge ForgeError.
class ForgeError final {
public:
    struct Validation final {
        std::string field;
        std::string message;
        constexpr std::string_view code() const noexcept { return "VALIDATION"; }
    };

    struct NotFound final {
        std::string resource;
        std::string id;
        std::string message;
        constexpr std::string_view code() const noexcept { return "NOT_FOUND"; }
    };

    struct Conflict final {
        std::string target;
        std::string message;
        constexpr std::string_view code() const noexcept { return "CONFLICT"; }
    };

    struct Unauthorized final {
        std::string message;
        constexpr std::string_view code() const noexcept { return "UNAUTHORIZED"; }
    };

    struct Forbidden final {
        std::string operation;
        std::string message;
        constexpr std::string_view code() const noexcept { return "FORBIDDEN"; }
    };

    struct Unavailable final {
        std::string dependency;
        std::string message;
        constexpr std::string_view code() const noexcept { return "UNAVAILABLE"; }
    };

    struct Unexpected final {
        std::string message;
        std::optional<std::string> exception_type{};
        constexpr std::string_view code() const noexcept { return "UNEXPECTED"; }
    };

    using Variant = std::variant<
        Validation,
        NotFound,
        Conflict,
        Unauthorized,
        Forbidden,
        Unavailable,
        Unexpected>;

private:
    Variant data_;

public:
    ForgeError() = delete("ForgeError must be constructed with a concrete domain variant");

    template <typename V>
        requires std::constructible_from<Variant, V>
    constexpr ForgeError(V&& variant) noexcept(std::is_nothrow_constructible_v<Variant, V>)
        : data_(std::forward<V>(variant)) {}

    [[nodiscard]] static ForgeError validation(std::string field, std::string message) {
        return Validation{std::move(field), std::move(message)};
    }

    [[nodiscard]] static ForgeError not_found(std::string resource, std::string id, std::string message) {
        return NotFound{std::move(resource), std::move(id), std::move(message)};
    }

    [[nodiscard]] static ForgeError conflict(std::string target, std::string message) {
        return Conflict{std::move(target), std::move(message)};
    }

    [[nodiscard]] static ForgeError unauthorized(std::string message) {
        return Unauthorized{std::move(message)};
    }

    [[nodiscard]] static ForgeError forbidden(std::string operation, std::string message) {
        return Forbidden{std::move(operation), std::move(message)};
    }

    [[nodiscard]] static ForgeError unavailable(std::string dependency, std::string message) {
        return Unavailable{std::move(dependency), std::move(message)};
    }

    [[nodiscard]] static ForgeError unexpected(std::string message, std::optional<std::string> exception_type = std::nullopt) {
        return Unexpected{std::move(message), std::move(exception_type)};
    }

    [[nodiscard]] static ForgeError unexpected_from_exception(std::exception_ptr ex) {
        if (!ex) {
            return Unexpected{"An unexpected error occurred.", std::nullopt};
        }
        try {
            std::rethrow_exception(ex);
        } catch (const std::exception& e) {
            return Unexpected{e.what(), "std::exception"};
        } catch (...) {
            return Unexpected{"Unknown non-standard exception.", "unknown"};
        }
    }

    [[nodiscard]] constexpr const Variant& variant() const noexcept { return data_; }

    template <typename Visitor>
    constexpr decltype(auto) visit(Visitor&& vis) const {
        return std::visit(std::forward<Visitor>(vis), data_);
    }

    [[nodiscard]] constexpr std::string_view code() const noexcept {
        return std::visit([](const auto& v) noexcept { return v.code(); }, data_);
    }

    [[nodiscard]] constexpr std::string_view message() const noexcept {
        return std::visit([](const auto& v) noexcept -> std::string_view { return v.message; }, data_);
    }

    [[nodiscard]] constexpr int http_status() const noexcept {
        return std::visit([]<typename V>(const V&) noexcept -> int {
            if constexpr (std::same_as<V, Validation>) return 400;
            else if constexpr (std::same_as<V, Unauthorized>) return 401;
            else if constexpr (std::same_as<V, Forbidden>) return 403;
            else if constexpr (std::same_as<V, NotFound>) return 404;
            else if constexpr (std::same_as<V, Conflict>) return 409;
            else if constexpr (std::same_as<V, Unavailable>) return 503;
            else return 500;
        }, data_);
    }

    [[nodiscard]] constexpr std::string_view title() const noexcept {
        return std::visit([]<typename V>(const V&) noexcept -> std::string_view {
            if constexpr (std::same_as<V, Validation>) return "Validation Error";
            else if constexpr (std::same_as<V, Unauthorized>) return "Unauthorized";
            else if constexpr (std::same_as<V, Forbidden>) return "Forbidden";
            else if constexpr (std::same_as<V, NotFound>) return "Not Found";
            else if constexpr (std::same_as<V, Conflict>) return "Conflict";
            else if constexpr (std::same_as<V, Unavailable>) return "Service Unavailable";
            else return "Internal Server Error";
        }, data_);
    }

    [[nodiscard]] constexpr bool is_unexpected() const noexcept {
        return std::holds_alternative<Unexpected>(data_);
    }

    friend constexpr bool operator==(const ForgeError& a, const ForgeError& b) noexcept {
        if (a.data_.index() != b.data_.index()) return false;
        return std::visit([&]<typename V>(const V& va) noexcept -> bool {
            const auto& vb = std::get<V>(b.data_);
            if constexpr (std::same_as<V, Validation>) return va.field == vb.field && va.message == vb.message;
            else if constexpr (std::same_as<V, NotFound>) return va.resource == vb.resource && va.id == vb.id && va.message == vb.message;
            else if constexpr (std::same_as<V, Conflict>) return va.target == vb.target && va.message == vb.message;
            else if constexpr (std::same_as<V, Unauthorized>) return va.message == vb.message;
            else if constexpr (std::same_as<V, Forbidden>) return va.operation == vb.operation && va.message == vb.message;
            else if constexpr (std::same_as<V, Unavailable>) return va.dependency == vb.dependency && va.message == vb.message;
            else return va.message == vb.message && va.exception_type == vb.exception_type;
        }, a.data_);
    }
};

class ForgeException final : public std::runtime_error {
    ForgeError error_;

public:
    explicit ForgeException(ForgeError err)
        : std::runtime_error(std::string(err.message())), error_(std::move(err)) {}

    [[nodiscard]] const ForgeError& error() const noexcept { return error_; }
};

} // namespace railwayforge
