#pragma once

#include <any>
#include <concepts>
#include <cstddef>
#include <memory>
#include <sstream>
#include <stdexcept>
#include <string>
#include <string_view>
#include <type_traits>
#include <typeinfo>
#include <utility>
#include <vector>

namespace railwayforge {

template <typename E>
class ContextualError;

namespace detail {

template <typename X>
struct is_contextual_error : std::false_type {};

template <typename E>
struct is_contextual_error<ContextualError<E>> : std::true_type {};

template <typename X>
inline constexpr bool is_contextual_error_v = is_contextual_error<std::remove_cvref_t<X>>::value;

template <typename E>
[[nodiscard]] inline std::string format_cause_summary(const E& cause) {
    if constexpr (requires {
                      { cause.code() } -> std::convertible_to<std::string_view>;
                      { cause.message() } -> std::convertible_to<std::string_view>;
                  }) {
        std::string out;
        out.push_back('[');
        out += std::string_view(cause.code());
        out += "] ";
        out += std::string_view(cause.message());
        return out;
    } else if constexpr (std::convertible_to<const E&, std::string_view>) {
        return std::string(std::string_view(cause));
    } else if constexpr (requires(std::ostringstream& os, const E& v) { os << v; }) {
        std::ostringstream os;
        os << cause;
        return os.str();
    } else if constexpr (std::is_enum_v<E>) {
        return std::to_string(std::to_underlying(cause));
    } else {
        return typeid(E).name();
    }
}

} // namespace detail

/// Structured key-value diagnostic metadata attached to an ErrorContextFrame.
struct ErrorMetadata final {
    std::string key;
    std::string value;

    friend bool operator==(const ErrorMetadata&, const ErrorMetadata&) = default;
};

/// Immutable context frame attached as an error bubbles up through subsystem or ETL layers.
struct ErrorContextFrame final {
    std::string context;
    std::vector<ErrorMetadata> metadata{};
    std::shared_ptr<const ErrorContextFrame> next{};
    std::any inner_cause{};
    std::string inner_cause_summary{};

    [[nodiscard]] std::string format_frame() const {
        if (metadata.empty()) {
            return context;
        }
        std::string out = context;
        out += " [";
        for (std::size_t i = 0; i < metadata.size(); ++i) {
            if (i > 0) out += ", ";
            out += metadata[i].key;
            out.push_back('=');
            out += metadata[i].value;
        }
        out.push_back(']');
        return out;
    }
};

/// Orthogonal contextual error wrapper pairing a strongly-typed E cause with an immutable
/// breadcrumb trail of ErrorContextFrames and optional preserved inner causes.
///
/// Unwrapped errors (ContextualError(cause)) allocate zero heap memory (head_ == nullptr),
/// while callers retain full static typing on cause() and Go-style inspection via
/// try_find_cause<C>() and has_cause(expected).
template <typename E>
class ContextualError final {
    static_assert(!detail::is_contextual_error_v<E>,
        "Nested ContextualError<ContextualError<E>> is prohibited; call wrap(...) to append a context frame.");

    E cause_;
    std::shared_ptr<const ErrorContextFrame> head_{};

    ContextualError(E cause, std::shared_ptr<const ErrorContextFrame> head)
        : cause_(std::move(cause)), head_(std::move(head)) {}

    template <typename OtherE>
    friend class ContextualError;

public:
    using cause_type = E;

    ContextualError() = delete("ContextualError<E> must be constructed from a typed cause");

    /// Implicitly lifts a bare cause E into an unwrapped ContextualError<E> (zero heap allocation).
    constexpr ContextualError(E cause) noexcept(std::is_nothrow_move_constructible_v<E>)
        : cause_(std::move(cause)), head_(nullptr) {}

    ContextualError(E cause, std::string context, std::vector<ErrorMetadata> metadata = {})
        : cause_(std::move(cause))
        , head_(std::make_shared<const ErrorContextFrame>(ErrorContextFrame{
              .context = std::move(context),
              .metadata = std::move(metadata),
              .next = nullptr,
              .inner_cause = {},
              .inner_cause_summary = {},
          })) {}

    [[nodiscard]] constexpr const E& cause() const& noexcept { return cause_; }
    [[nodiscard]] constexpr E&& cause() && noexcept { return std::move(cause_); }

    /// Forwards machine-readable error codes (e.g., ForgeError::code()) for low-cardinality telemetry.
    [[nodiscard]] constexpr std::string_view code() const noexcept
        requires requires(const E& e) {
            { e.code() } -> std::convertible_to<std::string_view>;
        }
    {
        return cause_.code();
    }

    [[nodiscard]] bool has_context() const noexcept { return head_ != nullptr; }

    [[nodiscard]] std::size_t context_depth() const noexcept {
        std::size_t depth = 0;
        for (const auto* cur = head_.get(); cur != nullptr; cur = cur->next.get()) {
            ++depth;
        }
        return depth;
    }

    /// Returns pointers to attached context frames ordered outermost -> innermost.
    [[nodiscard]] std::vector<const ErrorContextFrame*> frames() const {
        std::vector<const ErrorContextFrame*> out;
        out.reserve(context_depth());
        for (const auto* cur = head_.get(); cur != nullptr; cur = cur->next.get()) {
            out.push_back(cur);
        }
        return out;
    }

    /// Prepends an outer context frame while preserving the strongly-typed cause E.
    [[nodiscard]] ContextualError<E> wrap(std::string context, std::vector<ErrorMetadata> metadata = {}) const& {
        auto frame = std::make_shared<const ErrorContextFrame>(ErrorContextFrame{
            .context = std::move(context),
            .metadata = std::move(metadata),
            .next = head_,
            .inner_cause = {},
            .inner_cause_summary = {},
        });
        return ContextualError<E>(cause_, std::move(frame));
    }

    [[nodiscard]] ContextualError<E> wrap(std::string context, std::vector<ErrorMetadata> metadata = {}) && {
        auto frame = std::make_shared<const ErrorContextFrame>(ErrorContextFrame{
            .context = std::move(context),
            .metadata = std::move(metadata),
            .next = std::move(head_),
            .inner_cause = {},
            .inner_cause_summary = {},
        });
        return ContextualError<E>(std::move(cause_), std::move(frame));
    }

    /// Translates to a higher-layer cause E2 while preserving the full context trail and prior cause E.
    template <typename E2>
    [[nodiscard]] ContextualError<std::remove_cvref_t<E2>> wrap_cause(
        E2&& outer_cause,
        std::string context,
        std::vector<ErrorMetadata> metadata = {}) const&
    {
        using CleanE2 = std::remove_cvref_t<E2>;
        auto summary = detail::format_cause_summary(cause_);
        auto frame = std::make_shared<const ErrorContextFrame>(ErrorContextFrame{
            .context = std::move(context),
            .metadata = std::move(metadata),
            .next = head_,
            .inner_cause = std::any(cause_),
            .inner_cause_summary = std::move(summary),
        });
        return ContextualError<CleanE2>(std::forward<E2>(outer_cause), std::move(frame));
    }

    template <typename E2>
    [[nodiscard]] ContextualError<std::remove_cvref_t<E2>> wrap_cause(
        E2&& outer_cause,
        std::string context,
        std::vector<ErrorMetadata> metadata = {}) &&
    {
        using CleanE2 = std::remove_cvref_t<E2>;
        auto summary = detail::format_cause_summary(cause_);
        auto frame = std::make_shared<const ErrorContextFrame>(ErrorContextFrame{
            .context = std::move(context),
            .metadata = std::move(metadata),
            .next = std::move(head_),
            .inner_cause = std::any(std::move(cause_)),
            .inner_cause_summary = std::move(summary),
        });
        return ContextualError<CleanE2>(std::forward<E2>(outer_cause), std::move(frame));
    }

    /// Finds the outermost cause in the chain matching CauseT (Go errors.As equivalent).
    template <typename CauseT>
    [[nodiscard]] const CauseT* try_find_cause() const noexcept {
        if constexpr (std::same_as<std::remove_cvref_t<CauseT>, E>) {
            return &cause_;
        }
        for (const auto* cur = head_.get(); cur != nullptr; cur = cur->next.get()) {
            if (const auto* found = std::any_cast<CauseT>(&cur->inner_cause)) {
                return found;
            }
        }
        return nullptr;
    }

    /// Finds the deepest (root) cause in the chain matching CauseT.
    template <typename CauseT>
    [[nodiscard]] const CauseT* try_find_root_cause() const noexcept {
        const CauseT* found = nullptr;
        if constexpr (std::same_as<std::remove_cvref_t<CauseT>, E>) {
            found = &cause_;
        }
        for (const auto* cur = head_.get(); cur != nullptr; cur = cur->next.get()) {
            if (const auto* inner = std::any_cast<CauseT>(&cur->inner_cause)) {
                found = inner;
            }
        }
        return found;
    }

    /// Returns true when the immediate cause or any preserved inner cause equals expected (Go errors.Is equivalent).
    template <typename CauseT>
    [[nodiscard]] bool has_cause(const CauseT& expected) const {
        if constexpr (std::same_as<std::remove_cvref_t<CauseT>, E>) {
            if (cause_ == expected) {
                return true;
            }
        }
        for (const auto* cur = head_.get(); cur != nullptr; cur = cur->next.get()) {
            if (const auto* inner = std::any_cast<CauseT>(&cur->inner_cause)) {
                if (*inner == expected) {
                    return true;
                }
            }
        }
        return false;
    }

    /// Formats only the context breadcrumb trail from outermost to innermost.
    [[nodiscard]] std::string format_context_trail(std::string_view separator = " -> ") const {
        if (!head_) {
            return {};
        }
        std::string out;
        bool first = true;
        for (const auto* cur = head_.get(); cur != nullptr; cur = cur->next.get()) {
            if (!first) {
                out += separator;
            }
            first = false;
            out += cur->format_frame();
        }
        return out;
    }

    /// Formats the full diagnostic chain from outermost context to typed cause and any inner causes.
    [[nodiscard]] std::string format_chain(std::string_view separator = ": ") const {
        std::string out;
        for (const auto* cur = head_.get(); cur != nullptr; cur = cur->next.get()) {
            out += cur->format_frame();
            out += separator;
        }
        out += detail::format_cause_summary(cause_);

        bool has_inner = false;
        for (const auto* cur = head_.get(); cur != nullptr; cur = cur->next.get()) {
            if (!cur->inner_cause.has_value()) {
                continue;
            }
            if (!has_inner) {
                out += " (caused by: ";
                has_inner = true;
            } else {
                out += " -> ";
            }
            out += cur->inner_cause_summary;
        }
        if (has_inner) {
            out.push_back(')');
        }
        return out;
    }

    friend bool operator==(const ContextualError& a, const ContextualError& b)
        requires std::equality_comparable<E>
    {
        if (!(a.cause_ == b.cause_)) {
            return false;
        }
        const auto* fa = a.head_.get();
        const auto* fb = b.head_.get();
        while (fa != nullptr && fb != nullptr) {
            if (fa == fb) {
                return true;
            }
            if (fa->context != fb->context ||
                fa->metadata != fb->metadata ||
                fa->inner_cause.type() != fb->inner_cause.type() ||
                fa->inner_cause_summary != fb->inner_cause_summary) {
                return false;
            }
            fa = fa->next.get();
            fb = fb->next.get();
        }
        return fa == nullptr && fb == nullptr;
    }
};

} // namespace railwayforge
