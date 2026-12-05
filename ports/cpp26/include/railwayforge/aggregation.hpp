#pragma once

#include "result.hpp"

#include <concepts>
#include <functional>
#include <ranges>
#include <tuple>
#include <utility>
#include <vector>

namespace railwayforge {

template <typename T, typename E>
struct PartitionResult final {
    std::vector<T> values;
    std::vector<E> errors;
};

/// Combines 2 results, accumulating all errors if any fail.
template <typename T1, typename T2, typename E>
[[nodiscard]] constexpr Result<std::tuple<T1, T2>, std::vector<E>> combine(
    Result<T1, E> r1,
    Result<T2, E> r2)
{
    if (r1.is_ok() && r2.is_ok()) {
        return Result<std::tuple<T1, T2>, std::vector<E>>::ok(
            std::tuple<T1, T2>{std::move(r1).value(), std::move(r2).value()});
    }
    std::vector<E> errors;
    if (r1.is_err()) errors.push_back(std::move(r1).error());
    if (r2.is_err()) errors.push_back(std::move(r2).error());
    return Result<std::tuple<T1, T2>, std::vector<E>>::err(std::move(errors));
}

/// Combines 3 results, accumulating all errors if any fail.
template <typename T1, typename T2, typename T3, typename E>
[[nodiscard]] constexpr Result<std::tuple<T1, T2, T3>, std::vector<E>> combine(
    Result<T1, E> r1,
    Result<T2, E> r2,
    Result<T3, E> r3)
{
    if (r1.is_ok() && r2.is_ok() && r3.is_ok()) {
        return Result<std::tuple<T1, T2, T3>, std::vector<E>>::ok(
            std::tuple<T1, T2, T3>{std::move(r1).value(), std::move(r2).value(), std::move(r3).value()});
    }
    std::vector<E> errors;
    if (r1.is_err()) errors.push_back(std::move(r1).error());
    if (r2.is_err()) errors.push_back(std::move(r2).error());
    if (r3.is_err()) errors.push_back(std::move(r3).error());
    return Result<std::tuple<T1, T2, T3>, std::vector<E>>::err(std::move(errors));
}

/// Combines 4 results, accumulating all errors if any fail.
template <typename T1, typename T2, typename T3, typename T4, typename E>
[[nodiscard]] constexpr Result<std::tuple<T1, T2, T3, T4>, std::vector<E>> combine(
    Result<T1, E> r1,
    Result<T2, E> r2,
    Result<T3, E> r3,
    Result<T4, E> r4)
{
    if (r1.is_ok() && r2.is_ok() && r3.is_ok() && r4.is_ok()) {
        return Result<std::tuple<T1, T2, T3, T4>, std::vector<E>>::ok(
            std::tuple<T1, T2, T3, T4>{
                std::move(r1).value(), std::move(r2).value(), std::move(r3).value(), std::move(r4).value()});
    }
    std::vector<E> errors;
    if (r1.is_err()) errors.push_back(std::move(r1).error());
    if (r2.is_err()) errors.push_back(std::move(r2).error());
    if (r3.is_err()) errors.push_back(std::move(r3).error());
    if (r4.is_err()) errors.push_back(std::move(r4).error());
    return Result<std::tuple<T1, T2, T3, T4>, std::vector<E>>::err(std::move(errors));
}

/// Short-circuiting zip of 2 results, returning first error or tuple of values.
template <typename T1, typename T2, typename E>
[[nodiscard]] constexpr Result<std::tuple<T1, T2>, E> zip(Result<T1, E> r1, Result<T2, E> r2) {
    if (r1.is_err()) return Result<std::tuple<T1, T2>, E>::err(std::move(r1).error());
    if (r2.is_err()) return Result<std::tuple<T1, T2>, E>::err(std::move(r2).error());
    return Result<std::tuple<T1, T2>, E>::ok(std::tuple<T1, T2>{std::move(r1).value(), std::move(r2).value()});
}

template <typename T1, typename T2, typename E, typename Selector>
[[nodiscard]] constexpr auto zip(Result<T1, E> r1, Result<T2, E> r2, Selector&& sel) {
    using Out = std::remove_cvref_t<std::invoke_result_t<Selector, T1&&, T2&&>>;
    if (r1.is_err()) return Result<Out, E>::err(std::move(r1).error());
    if (r2.is_err()) return Result<Out, E>::err(std::move(r2).error());
    return Result<Out, E>::ok(std::invoke(std::forward<Selector>(sel), std::move(r1).value(), std::move(r2).value()));
}

template <typename T1, typename T2, typename T3, typename E>
[[nodiscard]] constexpr Result<std::tuple<T1, T2, T3>, E> zip(Result<T1, E> r1, Result<T2, E> r2, Result<T3, E> r3) {
    if (r1.is_err()) return Result<std::tuple<T1, T2, T3>, E>::err(std::move(r1).error());
    if (r2.is_err()) return Result<std::tuple<T1, T2, T3>, E>::err(std::move(r2).error());
    if (r3.is_err()) return Result<std::tuple<T1, T2, T3>, E>::err(std::move(r3).error());
    return Result<std::tuple<T1, T2, T3>, E>::ok(
        std::tuple<T1, T2, T3>{std::move(r1).value(), std::move(r2).value(), std::move(r3).value()});
}

template <typename T1, typename T2, typename T3, typename E, typename Selector>
[[nodiscard]] constexpr auto zip(Result<T1, E> r1, Result<T2, E> r2, Result<T3, E> r3, Selector&& sel) {
    using Out = std::remove_cvref_t<std::invoke_result_t<Selector, T1&&, T2&&, T3&&>>;
    if (r1.is_err()) return Result<Out, E>::err(std::move(r1).error());
    if (r2.is_err()) return Result<Out, E>::err(std::move(r2).error());
    if (r3.is_err()) return Result<Out, E>::err(std::move(r3).error());
    return Result<Out, E>::ok(std::invoke(
        std::forward<Selector>(sel), std::move(r1).value(), std::move(r2).value(), std::move(r3).value()));
}

template <typename T1, typename T2, typename T3, typename T4, typename E>
[[nodiscard]] constexpr Result<std::tuple<T1, T2, T3, T4>, E> zip(
    Result<T1, E> r1, Result<T2, E> r2, Result<T3, E> r3, Result<T4, E> r4)
{
    if (r1.is_err()) return Result<std::tuple<T1, T2, T3, T4>, E>::err(std::move(r1).error());
    if (r2.is_err()) return Result<std::tuple<T1, T2, T3, T4>, E>::err(std::move(r2).error());
    if (r3.is_err()) return Result<std::tuple<T1, T2, T3, T4>, E>::err(std::move(r3).error());
    if (r4.is_err()) return Result<std::tuple<T1, T2, T3, T4>, E>::err(std::move(r4).error());
    return Result<std::tuple<T1, T2, T3, T4>, E>::ok(
        std::tuple<T1, T2, T3, T4>{
            std::move(r1).value(), std::move(r2).value(), std::move(r3).value(), std::move(r4).value()});
}

template <typename T1, typename T2, typename T3, typename T4, typename E, typename Selector>
[[nodiscard]] constexpr auto zip(
    Result<T1, E> r1, Result<T2, E> r2, Result<T3, E> r3, Result<T4, E> r4, Selector&& sel)
{
    using Out = std::remove_cvref_t<std::invoke_result_t<Selector, T1&&, T2&&, T3&&, T4&&>>;
    if (r1.is_err()) return Result<Out, E>::err(std::move(r1).error());
    if (r2.is_err()) return Result<Out, E>::err(std::move(r2).error());
    if (r3.is_err()) return Result<Out, E>::err(std::move(r3).error());
    if (r4.is_err()) return Result<Out, E>::err(std::move(r4).error());
    return Result<Out, E>::ok(std::invoke(
        std::forward<Selector>(sel),
        std::move(r1).value(), std::move(r2).value(), std::move(r3).value(), std::move(r4).value()));
}

/// Collects a range of Results, returning all values or all accumulated errors.
template <std::ranges::input_range Range>
[[nodiscard]] constexpr auto collect(Range&& results) {
    using Res = std::remove_cvref_t<std::ranges::range_value_t<Range>>;
    static_assert(detail::is_result_v<Res>, "collect range elements must be railwayforge::Result<T, E>");
    using T = typename Res::value_type;
    using E = typename Res::error_type;

    std::vector<T> values;
    std::vector<E> errors;
    if constexpr (std::ranges::sized_range<Range>) {
        values.reserve(std::ranges::size(results));
    }

    for (auto&& r : results) {
        if (r.is_ok()) {
            if (errors.empty()) {
                values.push_back(std::forward<decltype(r)>(r).value());
            }
        } else {
            errors.push_back(std::forward<decltype(r)>(r).error());
        }
    }

    if (!errors.empty()) {
        return Result<std::vector<T>, std::vector<E>>::err(std::move(errors));
    }
    return Result<std::vector<T>, std::vector<E>>::ok(std::move(values));
}

/// Splits a range of Results into separate vectors of successes and errors (|values| + |errors| == |inputs|).
template <std::ranges::input_range Range>
[[nodiscard]] constexpr auto partition(Range&& results) {
    using Res = std::remove_cvref_t<std::ranges::range_value_t<Range>>;
    static_assert(detail::is_result_v<Res>, "partition range elements must be railwayforge::Result<T, E>");
    using T = typename Res::value_type;
    using E = typename Res::error_type;

    PartitionResult<T, E> out;
    if constexpr (std::ranges::sized_range<Range>) {
        out.values.reserve(std::ranges::size(results));
    }
    for (auto&& r : results) {
        if (r.is_ok()) {
            out.values.push_back(std::forward<decltype(r)>(r).value());
        } else {
            out.errors.push_back(std::forward<decltype(r)>(r).error());
        }
    }
    return out;
}

/// Applies a result-producing selector across a range, short-circuiting on first error.
template <std::ranges::input_range Range, typename Fn>
[[nodiscard]] constexpr auto traverse(Range&& items, Fn&& selector) {
    using ItemRef = std::ranges::range_reference_t<Range>;
    using Res = std::remove_cvref_t<std::invoke_result_t<Fn, ItemRef>>;
    static_assert(detail::is_result_v<Res>, "traverse selector must return railwayforge::Result<U, E>");
    using U = typename Res::value_type;
    using E = typename Res::error_type;

    std::vector<U> values;
    if constexpr (std::ranges::sized_range<Range>) {
        values.reserve(std::ranges::size(items));
    }
    for (auto&& item : items) {
        auto r = std::invoke(std::forward<Fn>(selector), std::forward<decltype(item)>(item));
        if (r.is_err()) {
            return Result<std::vector<U>, E>::err(std::move(r).error());
        }
        values.push_back(std::move(r).value());
    }
    return Result<std::vector<U>, E>::ok(std::move(values));
}

/// Applies a result-producing selector across a range, accumulating all errors.
template <std::ranges::input_range Range, typename Fn>
[[nodiscard]] constexpr auto traverse_all(Range&& items, Fn&& selector) {
    using ItemRef = std::ranges::range_reference_t<Range>;
    using Res = std::remove_cvref_t<std::invoke_result_t<Fn, ItemRef>>;
    static_assert(detail::is_result_v<Res>, "traverse_all selector must return railwayforge::Result<U, E>");
    using U = typename Res::value_type;
    using E = typename Res::error_type;

    std::vector<U> values;
    std::vector<E> errors;
    if constexpr (std::ranges::sized_range<Range>) {
        values.reserve(std::ranges::size(items));
    }
    for (auto&& item : items) {
        auto r = std::invoke(std::forward<Fn>(selector), std::forward<decltype(item)>(item));
        if (r.is_ok()) {
            if (errors.empty()) {
                values.push_back(std::move(r).value());
            }
        } else {
            errors.push_back(std::move(r).error());
        }
    }
    if (!errors.empty()) {
        return Result<std::vector<U>, std::vector<E>>::err(std::move(errors));
    }
    return Result<std::vector<U>, std::vector<E>>::ok(std::move(values));
}

} // namespace railwayforge
