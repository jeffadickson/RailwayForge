use railwayforge::{
    ForgeError, ForgeResult, RailwayExt, UNIT, UnitResult, from_condition, from_std_result,
};

fn apply_coupon(subtotal: i64, coupon: Option<&str>) -> ForgeResult<i64, ForgeError> {
    match coupon {
        None => ForgeResult::Ok(subtotal),
        Some("SAVE15") => ForgeResult::Ok((subtotal * 85) / 100),
        Some(code) => ForgeResult::Err(ForgeError::validation(
            "coupon",
            format!("Coupon '{code}' is not recognized."),
        )),
    }
}

fn checkout_pipeline(sku: &str, cents: i64, coupon: Option<&str>) -> ForgeResult<i64, ForgeError> {
    from_condition(!sku.trim().is_empty(), cents, || {
        ForgeError::validation("sku", "SKU cannot be blank.")
    })
    .ensure(
        |&amount| amount > 0,
        |_| ForgeError::validation("amount", "Order amount must be positive."),
    )
    .tap(|&amount| println!("  [tap] validated base cents: {amount}"))
    .bind(|amount| apply_coupon(amount, coupon))
    .map(|discounted| discounted + (discounted * 825) / 10_000)
}

fn std_result_interop() -> Result<i64, ForgeError> {
    let parsed: Result<i64, _> = "250".parse::<i64>();
    let forge = from_std_result(parsed, |e| ForgeError::from_error(&e)).ensure_res(
        |&x| x >= 100,
        |_| ForgeError::validation("min", "Must be >= 100"),
    );

    // Interoperate back with std::result::Result and native `?`
    let value = forge.into_std()?;
    Ok(value * 2)
}

fn main() {
    println!("=== Rust RailwayForge Order Pipeline Example ===");

    for (sku, cents, coupon) in [
        ("RF-PRO-100", 12_000, Some("SAVE15")),
        ("RF-PRO-100", 12_000, Some("BAD")),
        ("", 500, None),
    ] {
        let line = checkout_pipeline(sku, cents, coupon).match_res(
            |total| format!("OK -> charged {total} cents"),
            |err| format!("ERR [{}] -> {}", err.code(), err.message()),
        );
        println!("  {line}");
    }

    let health: UnitResult<ForgeError> = ForgeResult::Ok(UNIT);
    println!("  Health check UnitResult ok: {}", health.is_ok());

    match std_result_interop() {
        Ok(v) => println!("  std::result::Result + `?` interop value: {v}"),
        Err(e) => println!("  std::result::Result error: {e}"),
    }
}
