use railwayforge::{
    ForgeError, ForgeResult, InMemoryTelemetry, to_problem_details, to_problem_details_list, trace,
};

fn simulate_db_call(succeed: bool) -> ForgeResult<i32, ForgeError> {
    if succeed {
        ForgeResult::Ok(1001)
    } else {
        ForgeResult::Err(ForgeError::unexpected(
            "postgres://admin:top_secret@db/prod connection refused",
            Some("ConnectionError".into()),
        ))
    }
}

fn main() {
    println!("=== Rust ProblemDetails & Telemetry Example ===");

    let mut telemetry = InMemoryTelemetry::default();

    let fault = trace("db.insert_order", &mut telemetry, || {
        simulate_db_call(false)
    });
    if let ForgeResult::Err(ref err) = fault {
        let redacted = to_problem_details(err, false);
        println!("  Redacted ProblemDetails JSON:\n  {}", redacted.to_json());

        let detailed = to_problem_details(err, true);
        println!("  Detailed ProblemDetails JSON:\n  {}", detailed.to_json());

        let multi = [
            ForgeError::validation("email", "Must not be empty."),
            err.clone(),
        ];
        let multi_pd = to_problem_details_list(&multi, false).expect("non-empty error slice");
        println!(
            "  Multi-error ProblemDetails JSON:\n  {}",
            multi_pd.to_json()
        );
    }

    let ok = trace("db.insert_order", &mut telemetry, || simulate_db_call(true));
    println!("  Second call ok id: {:?}", ok.try_ok());
    println!(
        "  Telemetry summary: total={}, errors={}, events={}",
        telemetry.total_count,
        telemetry.error_count,
        telemetry.events.len()
    );
}
