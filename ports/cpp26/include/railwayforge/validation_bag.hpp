#pragma once

#include "result.hpp"

#include <concepts>
#include <cstddef>
#include <functional>
#include <ranges>
#include <span>
#include <type_traits>
#include <utility>
#include <vector>

namespace railwayforge {

/// Accumulating multi-error validation builder with lazy zero-heap fast path on happy paths.
template <typename E>
class ValidationBag final {
    std::vector<E> errors_;

public:
    constexpr ValidationBag() noexcept = default;

    explicit constexpr ValidationBag(std::size_t capacity) {
        errors_.reserve(capacity);
    }

    [[nodiscard]] constexpr bool is_valid() const noexcept { return errors_.empty(); }
    [[nodiscard]] constexpr bool has_errors() const noexcept { return !errors_.empty(); }
    [[nodiscard]] constexpr std::size_t count() const noexcept { return errors_.size(); }
    [[nodiscard]] constexpr std::span<const E> errors() const noexcept { return errors_; }

    constexpr ValidationBag& check(bool condition, const E& err) {
        if (!condition) errors_.push_back(err);
        return *this;
    }

    template <typename MakeErr>
        requires std::invocable<MakeErr>
    constexpr ValidationBag& check_lazy(bool condition, MakeErr&& make_err) {
        if (!condition) errors_.push_back(std::invoke(std::forward<MakeErr>(make_err)));
        return *this;
    }

    constexpr ValidationBag& add(E err) {
        errors_.push_back(std::move(err));
        return *this;
    }

    template <std::ranges::input_range Range>
    constexpr ValidationBag& add_range(Range&& errs) {
        for (auto&& e : errs) {
            errors_.push_back(std::forward<decltype(e)>(e));
        }
        return *this;
    }

    template <typename T>
    constexpr ValidationBag& merge(const Result<T, E>& result) {
        if (result.is_err()) errors_.push_back(result.error());
        return *this;
    }

    template <typename T>
    constexpr ValidationBag& merge(const Result<T, std::vector<E>>& result) {
        if (result.is_err()) {
            const auto& errs = result.error();
            errors_.insert(errors_.end(), errs.begin(), errs.end());
        }
        return *this;
    }

    constexpr ValidationBag& merge(const ValidationBag& other) {
        if (this != &other && !other.errors_.empty()) {
            errors_.insert(errors_.end(), other.errors_.begin(), other.errors_.end());
        }
        return *this;
    }

    constexpr void clear() noexcept { errors_.clear(); }

    template <typename T>
    [[nodiscard]] constexpr Result<std::remove_cvref_t<T>, std::vector<E>> build(T&& value) const {
        using CleanT = std::remove_cvref_t<T>;
        if (errors_.empty()) {
            return Result<CleanT, std::vector<E>>::ok(std::forward<T>(value));
        }
        return Result<CleanT, std::vector<E>>::err(errors_);
    }

    template <typename Factory>
        requires std::invocable<Factory>
    [[nodiscard]] constexpr auto build_with(Factory&& factory) const {
        using T = std::remove_cvref_t<std::invoke_result_t<Factory>>;
        if (errors_.empty()) {
            return Result<T, std::vector<E>>::ok(std::invoke(std::forward<Factory>(factory)));
        }
        return Result<T, std::vector<E>>::err(errors_);
    }

    [[nodiscard]] constexpr Result<Unit, std::vector<E>> build_unit() const {
        if (errors_.empty()) {
            return Result<Unit, std::vector<E>>::ok(unit);
        }
        return Result<Unit, std::vector<E>>::err(errors_);
    }
};

} // namespace railwayforge
