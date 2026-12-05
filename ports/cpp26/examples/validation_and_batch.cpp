#include <railwayforge/railwayforge.hpp>

#include <iostream>
#include <string>
#include <vector>

using namespace railwayforge;

int main() {
    std::cout << "=== C++26 ValidationBag & Batch Aggregation Example ===\n";

    ValidationBag<ForgeError> bag;
    std::string email = "invalid-email";
    int age = 16;

    bag.check(email.find('@') != std::string::npos,
            ForgeError::validation("email", "Valid email is required."))
       .check(age >= 18,
            ForgeError::validation("age", "Age must be at least 18."))
       .merge(err_unit(ForgeError::conflict("Account", "Username is already reserved.")));

    auto invalid = bag.build(std::string("ok"));
    invalid.switch_on(
        [](const std::string& val) { std::cout << "  Unexpected ok: " << val << '\n'; },
        [](const std::vector<ForgeError>& errs) {
            std::cout << "  ValidationBag failed with " << errs.size() << " errors:\n";
            for (const auto& e : errs) {
                std::cout << "    - [" << e.code() << "] " << e.message() << '\n';
            }
        });

    auto combined = combine(
        ok<ForgeError>(10),
        err<int>(ForgeError::not_found("Sku", "RF-999", "Unknown SKU.")),
        err<int>(ForgeError::unavailable("Pricing", "Service offline.")));
    std::cout << "  Combine error count: " << combined.error().size() << '\n';

    auto zipped = zip(ok<ForgeError>(2), ok<ForgeError>(3), ok<ForgeError>(5),
        [](int a, int b, int c) { return a + b + c; });
    std::cout << "  Zip(3) sum: " << zipped.value() << '\n';

    std::vector<int> samples{10, -1, 20, -2};
    auto fast = traverse(samples, [](int x) {
        return x > 0
            ? ok<ForgeError>(x * 2)
            : err<int>(ForgeError::validation("sample", "Must be positive"));
    });
    auto all = traverse_all(samples, [](int x) {
        return x > 0
            ? ok<ForgeError>(x * 2)
            : err<int>(ForgeError::validation("sample", "Must be positive"));
    });
    std::cout << "  Traverse fast failed: " << fast.error().code()
              << ", TraverseAll accumulated: " << all.error().size() << " errors\n";

    std::vector<Result<int, std::string>> mixed{
        Result<int, std::string>::ok(1),
        Result<int, std::string>::err("bad"),
        Result<int, std::string>::ok(2),
    };
    auto part = partition(mixed);
    std::cout << "  Partition -> values=" << part.values.size()
              << ", errors=" << part.errors.size() << '\n';
    return 0;
}
