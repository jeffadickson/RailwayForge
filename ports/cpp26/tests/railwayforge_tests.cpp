#include <railwayforge/railwayforge.hpp>

#include <cstdint>
#include <cstdlib>
#include <iostream>
#include <memory>
#include <optional>
#include <stdexcept>
#include <string>
#include <vector>

#define RF_CHECK(expr)                                                                 \
    do {                                                                               \
        if (!(expr)) {                                                                 \
            std::cerr << "FAILED (" << __FILE__ << ":" << __LINE__ << "): " #expr "\n"; \
            std::abort();                                                              \
        }                                                                              \
    } while (false)

using namespace railwayforge;

namespace {

enum class TestErr { Negative = 1, TooBig = 2, Odd = 3 };

// Compile-time (constexpr) algebraic law checks!
consteval bool verify_constexpr_algebraic_laws() {
    constexpr auto ok7 = Result<int, TestErr>::ok(7);
    constexpr auto err1 = Result<int, TestErr>::err(TestErr::Negative);

    // Functor identity & composition
    auto id = [](int x) { return x; };
    auto f = [](int x) { return x + 3; };
    auto g = [](int x) { return x * 2; };
    if (ok7.map(id) != ok7) return false;
    if (ok7.map(f).map(g) != ok7.map([&](int x) { return g(f(x)); })) return false;
    if (err1.map(f) != err1) return false;

    // Monad left identity, right identity, associativity
    auto m1 = [](int x) { return Result<int, TestErr>::ok(x + 5); };
    auto m2 = [](int x) { return x > 10 ? Result<int, TestErr>::ok(x * 2) : Result<int, TestErr>::err(TestErr::Odd); };
    if (Result<int, TestErr>::ok(6).bind(m1) != m1(6)) return false;
    if (ok7.bind([](int x) { return Result<int, TestErr>::ok(x); }) != ok7) return false;
    if (ok7.bind(m1).bind(m2) != ok7.bind([&](int x) { return m1(x).bind(m2); })) return false;

    // Ensure, Recover, OrElse, discard_value, std::expected interop
    if (ok7.ensure([](int x) { return x > 10; }, TestErr::Negative) != err1) return false;
    if (err1.recover(42) != 42) return false;
    if (err1.or_else([](TestErr) { return Result<int, TestErr>::ok(99); }).value() != 99) return false;
    if (!ok7.discard_value().is_ok()) return false;
    if (Result<int, TestErr>::from_expected(ok7.to_expected()) != ok7) return false;
    if (Result<int, TestErr>::from_expected(err1.to_expected()) != err1) return false;

    return true;
}

static_assert(verify_constexpr_algebraic_laws(), "Constexpr railway laws failed");
static_assert(std::is_same_v<UnitResult<TestErr>, Result<Unit, TestErr>>);
static_assert(!std::is_default_constructible_v<Result<int, TestErr>>);
static_assert(!std::is_default_constructible_v<ForgeError>);

struct NonDefaultTracked final {
    inline static int alive_count = 0;
    int val;

    NonDefaultTracked() = delete;
    explicit NonDefaultTracked(int v) : val(v) { ++alive_count; }
    NonDefaultTracked(const NonDefaultTracked& o) : val(o.val) { ++alive_count; }
    NonDefaultTracked(NonDefaultTracked&& o) noexcept : val(o.val) { ++alive_count; }
    NonDefaultTracked& operator=(const NonDefaultTracked&) = default;
    NonDefaultTracked& operator=(NonDefaultTracked&&) noexcept = default;
    ~NonDefaultTracked() { --alive_count; }
};

void test_move_only_and_destructor_balance() {
    RF_CHECK(NonDefaultTracked::alive_count == 0);
    {
        auto r = Result<std::unique_ptr<int>, TestErr>::ok(std::make_unique<int>(21));
        auto doubled = std::move(r)
            .map([](std::unique_ptr<int> p) { *p *= 2; return p; })
            .bind([](std::unique_ptr<int> p) {
                return Result<int, TestErr>::ok(*p);
            });
        RF_CHECK(doubled.is_ok() && doubled.value() == 42);

        auto t = Result<NonDefaultTracked, TestErr>::ok(NonDefaultTracked(10))
            .map([](NonDefaultTracked x) { return NonDefaultTracked(x.val + 5); });
        RF_CHECK(t.is_ok() && t.value().val == 15);
    }
    RF_CHECK(NonDefaultTracked::alive_count == 0);
}

void test_property_laws_deterministic() {
    std::uint64_t state = 0x9E3779B97F4A7C15ULL;
    auto next_u32 = [&]() -> std::uint32_t {
        state ^= state >> 12;
        state ^= state << 25;
        state ^= state >> 27;
        return static_cast<std::uint32_t>((state * 0x2545F4914F6CDD1DULL) >> 32);
    };

    for (int iter = 0; iter < 1000; ++iter) {
        int raw = static_cast<int>(next_u32() % 200U) - 50;
        bool fail = (next_u32() % 3U) == 0;
        auto r = fail ? Result<int, TestErr>::err(TestErr::Odd) : Result<int, TestErr>::ok(raw);

        auto f = [](int x) { return x + 7; };
        auto g = [](int x) { return x * 3; };
        auto m1 = [](int x) {
            return (x & 1) == 0 ? Result<int, TestErr>::ok(x / 2) : Result<int, TestErr>::err(TestErr::Odd);
        };
        auto m2 = [](int x) {
            return x >= 0 ? Result<int, TestErr>::ok(x + 11) : Result<int, TestErr>::err(TestErr::Negative);
        };

        RF_CHECK(r.map([](int x) { return x; }) == r);
        RF_CHECK(r.map(f).map(g) == r.map([&](int x) { return g(f(x)); }));
        RF_CHECK(r.bind([](int x) { return Result<int, TestErr>::ok(x); }) == r);
        RF_CHECK(r.bind(m1).bind(m2) == r.bind([&](int x) { return m1(x).bind(m2); }));

        // Partition conservation: |Values| + |Errors| == |Inputs|
        std::size_t n = static_cast<std::size_t>(next_u32() % 12U);
        std::vector<Result<int, TestErr>> vec;
        vec.reserve(n);
        for (std::size_t i = 0; i < n; ++i) {
            vec.push_back((next_u32() % 2U) == 0
                ? Result<int, TestErr>::ok(static_cast<int>(i))
                : Result<int, TestErr>::err(TestErr::TooBig));
        }
        auto part = partition(vec);
        RF_CHECK(part.values.size() + part.errors.size() == vec.size());

        auto col = collect(vec);
        if (part.errors.empty()) {
            RF_CHECK(col.is_ok() && col.value() == part.values);
        } else {
            RF_CHECK(col.is_err() && col.error() == part.errors);
        }
    }
}

void test_aggregation_and_validation_bag() {
    auto c2 = combine(ok<TestErr>(1), ok<TestErr>(2));
    RF_CHECK(c2.is_ok() && std::get<0>(c2.value()) == 1 && std::get<1>(c2.value()) == 2);

    auto c4_err = combine(
        ok<TestErr>(1),
        err<int>(TestErr::Negative),
        ok<TestErr>(3),
        err<int>(TestErr::TooBig));
    RF_CHECK(c4_err.is_err() && c4_err.error().size() == 2);

    auto z4 = zip(ok<TestErr>(1), ok<TestErr>(2), ok<TestErr>(3), ok<TestErr>(4),
        [](int a, int b, int c, int d) { return a + b + c + d; });
    RF_CHECK(z4.is_ok() && z4.value() == 10);

    std::vector<int> inputs{1, 2, 3, 4};
    auto trav_fail = traverse(inputs, [](int x) {
        return x == 3 ? Result<int, TestErr>::err(TestErr::Odd) : Result<int, TestErr>::ok(x * 10);
    });
    RF_CHECK(trav_fail.is_err() && trav_fail.error() == TestErr::Odd);

    auto trav_all_err = traverse_all(inputs, [](int x) {
        return (x % 2 == 1) ? Result<int, TestErr>::err(TestErr::Odd) : Result<int, TestErr>::ok(x);
    });
    RF_CHECK(trav_all_err.is_err() && trav_all_err.error().size() == 2);

    ValidationBag<TestErr> bag;
    bag.check(false, TestErr::Negative)
       .check(true, TestErr::TooBig)
       .merge(err<int>(TestErr::Odd));
    bag.merge(bag); // Self-merge must be a no-op
    RF_CHECK(bag.has_errors() && bag.count() == 2);
    RF_CHECK(bag.build(99).is_err());

    bag.clear();
    RF_CHECK(bag.is_valid() && bag.build(99).value() == 99);
}

void test_boundary_problem_details_and_telemetry() {
    auto fc = from_condition(false, 10, [] { return TestErr::Negative; });
    RF_CHECK(fc.is_err() && fc.error() == TestErr::Negative);

    std::optional<int> empty_opt;
    auto fo = from_optional(empty_opt, [] { return TestErr::TooBig; });
    RF_CHECK(fo.is_err());

    auto thrown_res = try_invoke([]() -> int {
        throw std::runtime_error("secret internal detail");
    }, ForgeError::unexpected_from_exception);
    RF_CHECK(thrown_res.is_err());

    // Redaction default on Unexpected
    auto redacted_pd = to_problem_details(thrown_res.error());
    RF_CHECK(redacted_pd.status == 500);
    RF_CHECK(redacted_pd.detail == "An unexpected error occurred.");
    RF_CHECK(!redacted_pd.extensions.contains("exceptionType"));
    RF_CHECK(redacted_pd.to_json().find("secret internal detail") == std::string::npos);

    auto detailed_pd = to_problem_details(thrown_res.error(), true);
    RF_CHECK(detailed_pd.detail == "secret internal detail");
    RF_CHECK(detailed_pd.extensions.at("exceptionType") == "std::exception");

    // Multi-error & JSON escaping
    std::vector<ForgeError> errs{
        ForgeError::validation("name\n\"line\"", "bad \"quote\"\\slash"),
        thrown_res.error(),
    };
    auto multi_pd = to_problem_details(errs);
    RF_CHECK(multi_pd.status == 400 && multi_pd.code == "VALIDATION_MULTIPLE" && multi_pd.errors.size() == 2);
    auto json = multi_pd.to_json();
    RF_CHECK(json.find("secret internal detail") == std::string::npos);
    RF_CHECK(json.find("\\\"quote\\\"\\\\slash") != std::string::npos);

    // Telemetry trace
    TelemetrySink sink;
    auto tr_ok = trace("op.ok", sink, [] { return ok<ForgeError>(42); });
    RF_CHECK(tr_ok.is_ok());
    auto tr_err = trace("op.err", sink, [] { return err<int>(ForgeError::not_found("Order", "1", "missing")); });
    RF_CHECK(tr_err.is_err());

    bool rethrown = false;
    try {
        (void)trace("op.ex", sink, []() -> Result<int, ForgeError> { throw std::runtime_error("boom"); });
    } catch (const std::runtime_error&) {
        rethrown = true;
    }
    RF_CHECK(rethrown);
    RF_CHECK(sink.total_count() == 3);
    RF_CHECK(sink.error_count() == 2);
    RF_CHECK(sink.exception_count() == 1);
    RF_CHECK(sink.events()[1].error_code == "NOT_FOUND");
}

} // namespace

int main() {
    test_move_only_and_destructor_balance();
    test_property_laws_deterministic();
    test_aggregation_and_validation_bag();
    test_boundary_problem_details_and_telemetry();
    std::cout << "railwayforge_cpp26_tests: ALL PASSED\n";
    return 0;
}
