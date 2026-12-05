using System.Diagnostics;
using RailwayForge;
using RailwayForge.OpenTelemetry;

// ---------------------------------------------------------------------------
// 1. Domain Checkout Pipeline (C# 15 closed hierarchy + [Union] switch)
// ---------------------------------------------------------------------------
Console.WriteLine("=== 1. Domain Checkout Pipeline ([Union] switch + TState) ===");

static Result<decimal, CheckoutError> ApplyCoupon(decimal subtotal, string? coupon) =>
    coupon switch
    {
        null or "" => subtotal,
        "SAVE15" => Math.Round(subtotal * 0.85m, 2),
        _ => new CheckoutError.InvalidCoupon(coupon),
    };

static Result<decimal, CheckoutError> Checkout(string sku, decimal price, string? coupon) =>
    Result.FromCondition(!string.IsNullOrWhiteSpace(sku), price, (CheckoutError)new CheckoutError.EmptyCart())
          .Ensure(static p => p > 0m, static p => new CheckoutError.InvalidAmount(p))
          .Bind(coupon, static (p, code) => ApplyCoupon(p, code))
          .Map(1.0825m, static (discounted, taxRate) => Math.Round(discounted * taxRate, 2))
          .Tap(static total => Console.WriteLine($"  [tap] Computed taxed total: ${total:F2}"));

foreach (var (sku, price, coupon) in new[]
{
    ("RF-PRO-100", 120.00m, (string?)"SAVE15"),
    ("RF-PRO-100", 120.00m, (string?)"EXPIRED"),
    ("", 0m, null),
})
{
    string summary = Checkout(sku, price, coupon) switch
    {
        decimal total => $"OK -> Charged ${total:F2}",
        CheckoutError err => err switch
        {
            CheckoutError.EmptyCart e => $"ERR [{e.Code}] -> {e.Message}",
            CheckoutError.InvalidAmount e => $"ERR [{e.Code}] -> {e.Message}",
            CheckoutError.InvalidCoupon e => $"ERR [{e.Code}] -> {e.Message}",
        },
        null => "ERR [UNINITIALIZED]",
    };
    Console.WriteLine($"  {summary}");
}

// ---------------------------------------------------------------------------
// 2. Multi-Error Input Validation (ValidationBag<ForgeError>)
// ---------------------------------------------------------------------------
Console.WriteLine("\n=== 2. ValidationBag Multi-Error Accumulation ===");

static Result<SignupDto, IReadOnlyList<ForgeError>> ValidateSignup(string email, int age, Result<ForgeError> tosAccepted)
{
    var bag = new ValidationBag<ForgeError>();
    bag.Check(!string.IsNullOrWhiteSpace(email) && email.Contains('@'),
            new ForgeError.Validation("email", "Valid email address is required."))
       .Check(age >= 18,
            new ForgeError.Validation("age", "Caller must be 18 or older."))
       .Merge(tosAccepted);

    return bag.Build((email, age), static s => new SignupDto(s.email.Trim(), s.age));
}

var invalidSignup = ValidateSignup("bad-email", 15, Result.Fail<ForgeError>(new ForgeError.Validation("tos", "Must accept Terms.")));
invalidSignup.Switch(
    ok => Console.WriteLine($"  Created user {ok.Email}"),
    errors => Console.WriteLine($"  Rejected with {errors.Count} errors: {string.Join(" | ", errors.Select(static e => e.Message))}"));

var validSignup = ValidateSignup("alice@forge.io", 29, Result.Ok<ForgeError>());
Console.WriteLine($"  Valid signup: {validSignup}");

// ---------------------------------------------------------------------------
// 3. Batch Aggregation & Exception Boundaries (Combine, Zip, Partition, ValueTask)
// ---------------------------------------------------------------------------
Console.WriteLine("\n=== 3. Batch Aggregation & TryValueTaskAsync ===");

var step1 = Result.Ok<int, ForgeError>(10);
var step2 = Result.Ok<string, ForgeError>("us-west-2");
var zipped = Result.Zip(step1, step2, static (port, region) => $"{region}:{port}");
Console.WriteLine($"  Zip result: {zipped}");

var inputs = new[] { 10, -3, 25, 0 };
var parsed = inputs.Select(static n =>
    n > 0
        ? Result.Ok<int, ForgeError>(n)
        : Result.Fail<int, ForgeError>(new ForgeError.Validation("n", $"Invalid sample {n}")))
    .ToArray();

var (values, errs) = Result.Partition(parsed);
Console.WriteLine($"  Partition -> {values.Count} ok, {errs.Count} errors");

var travFast = Result.Traverse(inputs, static n =>
    n > 0 ? Result.Ok<int, ForgeError>(n * 2) : Result.Fail<int, ForgeError>(new ForgeError.Validation("n", $"Failed on {n}")));
var travAll = Result.TraverseAll(inputs, static n =>
    n > 0 ? Result.Ok<int, ForgeError>(n * 2) : Result.Fail<int, ForgeError>(new ForgeError.Validation("n", $"Failed on {n}")));
Console.WriteLine($"  Traverse fail-fast: {travFast}");
Console.WriteLine($"  TraverseAll count:  {travAll.Match(_ => 0, static e => e.Count)} errors");

var vtParsed = await Result.TryValueTaskAsync(
    "not-an-int",
    static s => ValueTask.FromResult(int.Parse(s)),
    static ex => ForgeError.Unexpected.FromException(ex));
Console.WriteLine($"  TryValueTaskAsync caught: {vtParsed}");

// ---------------------------------------------------------------------------
// 4. OpenTelemetry Instrumentation (ActivitySource.TraceAsync / TraceValueTaskAsync)
// ---------------------------------------------------------------------------
Console.WriteLine("\n=== 4. OpenTelemetry Tracing Example ===");

using var source = new ActivitySource("RailwayForge.Examples");
using var listener = new ActivityListener
{
    ShouldListenTo = s => s.Name == source.Name,
    Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
    ActivityStopped = activity =>
        Console.WriteLine($"  [span] {activity.OperationName} outcome={activity.GetTagItem("railway.outcome")} error={activity.GetTagItem("error.code") ?? "none"}"),
};
ActivitySource.AddActivityListener(listener);

var tracedOk = await source.TraceValueTaskAsync("inventory.reserve", static () =>
    ValueTask.FromResult(Result.Ok<int, ForgeError>(5)));
var tracedErr = await source.TraceAsync("payment.capture", static () =>
    Task.FromResult(Result.Fail<ForgeError>(new ForgeError.Unavailable("PaymentGateway", "Upstream timeout"))));
Console.WriteLine($"  Traced outcomes: {tracedOk.IsOk} / {tracedErr.IsError}");

public sealed record SignupDto(string Email, int Age);

public closed record class CheckoutError(string Code, string Message) : IForgeError
{
    public sealed record class EmptyCart() : CheckoutError("EMPTY_CART", "Cart SKU is required.");
    public sealed record class InvalidAmount(decimal Amount) : CheckoutError("INVALID_AMOUNT", $"Amount ${Amount:F2} must be positive.");
    public sealed record class InvalidCoupon(string Coupon) : CheckoutError("INVALID_COUPON", $"Coupon '{Coupon}' is invalid.");
}
