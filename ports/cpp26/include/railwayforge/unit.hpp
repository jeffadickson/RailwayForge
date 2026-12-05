#pragma once

#include <compare>
#include <cstddef>
#include <functional>

namespace railwayforge {

/// Zero-size unit payload equivalent to void for Result<Unit, E>.
struct Unit {
    constexpr auto operator<=>(const Unit&) const noexcept = default;
    constexpr bool operator==(const Unit&) const noexcept = default;
};

inline constexpr Unit unit{};

} // namespace railwayforge

template <>
struct std::hash<railwayforge::Unit> {
    constexpr std::size_t operator()(railwayforge::Unit) const noexcept {
        return 0;
    }
};
