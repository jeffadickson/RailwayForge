#include <railwayforge/railwayforge.hpp>

#include <iostream>
#include <memory>
#include <string>

using namespace railwayforge;

namespace {

struct OrderError final {
    std::string code;
    std::string message;
};

static_assert(std::is_same_v<UnitResult<OrderError>, Result<Unit, OrderError>>);

} // namespace

int main() {
    std::cout << "=== C++26 RailwayForge Order Pipeline Example ===\n";

    constexpr auto compile_time_discount = Result<int, unsigned>::ok(100)
        .map([](int price) { return price - 15; })
        .ensure([](int price) { return price > 0; }, 1U);
    static_assert(compile_time_discount.is_ok() && compile_time_discount.value() == 85);

    auto process_order = [](int quantity, double unit_price) -> Result<double, OrderError> {
        return from_condition(quantity > 0, quantity, [] {
                return OrderError{"INVALID_QTY", "Quantity must be positive."};
            })
            .ensure([](int q) { return q <= 100; }, OrderError{"MAX_QTY", "Quantity exceeds limit of 100."})
            .tap([](int q) { std::cout << "  [tap] validated quantity: " << q << '\n'; })
            .map([unit_price](int q) { return static_cast<double>(q) * unit_price * 1.0825; });
    };

    for (auto [qty, price] : {std::pair{3, 45.50}, std::pair{0, 45.50}, std::pair{250, 10.0}}) {
        auto line = process_order(qty, price).match(
            [](double total) { return "OK -> total $" + std::to_string(total); },
            [](const OrderError& err) { return "ERR [" + err.code + "] -> " + err.message; });
        std::cout << "  " << line << '\n';
    }

    // Move-only payload + std::expected interop
    auto owned = Result<std::unique_ptr<int>, OrderError>::ok(std::make_unique<int>(21))
        .map([](std::unique_ptr<int> p) { *p *= 2; return p; });
    std::cout << "  Move-only payload doubled: " << *owned.value() << '\n';

    auto exp = Result<int, std::string>::ok(42).to_expected();
    auto roundtrip = Result<int, std::string>::from_expected(std::move(exp));
    std::cout << "  std::expected roundtrip: " << roundtrip.recover(0) << '\n';
    return 0;
}
