#include <railwayforge/railwayforge.hpp>

#include <iostream>
#include <stdexcept>
#include <vector>

using namespace railwayforge;

int main() {
    std::cout << "=== C++26 ProblemDetails & Telemetry Example ===\n";

    TelemetrySink sink;

    auto boundary = trace("db.query_order", sink, [] {
        return try_invoke([]() -> int {
            throw std::runtime_error("connection string secret=pass123");
        }, ForgeError::unexpected_from_exception);
    });

    // Production RFC 9457 output redacts Unexpected details by default
    auto redacted = to_problem_details(boundary.error(), false);
    std::cout << "  Redacted ProblemDetails JSON:\n  " << redacted.to_json() << '\n';

    // Opt-in detailed diagnostics (e.g. development environment)
    auto detailed = to_problem_details(boundary.error(), true);
    std::cout << "  Detailed ProblemDetails JSON:\n  " << detailed.to_json() << '\n';

    std::vector<ForgeError> multi{
        ForgeError::validation("customerEmail", "Invalid email format."),
        boundary.error(),
    };
    std::cout << "  Multi-error ProblemDetails JSON:\n  " << to_problem_details(multi, false).to_json() << '\n';

    auto ok_res = trace("order.commit", sink, [] { return ok<ForgeError>(101); });
    std::cout << "  Commit result ok: " << (ok_res.is_ok() ? "true" : "false") << '\n';
    std::cout << "  Telemetry totals: calls=" << sink.total_count()
              << ", errors=" << sink.error_count()
              << ", exceptions=" << sink.exception_count() << '\n';
    return 0;
}
