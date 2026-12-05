//! Zero-dependency OpenTelemetry-style instrumentation helpers for [`crate::ForgeResult`].

use std::time::Instant;

use crate::error::ForgeErrorInfo;
use crate::result::ForgeResult;

/// Outcome tag emitted for traced operations.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Outcome {
    /// Operation returned [`ForgeResult::Ok`].
    Ok,
    /// Operation returned [`ForgeResult::Err`].
    Error,
    /// Operation panicked / raised an exception.
    Exception,
}

/// Structured telemetry event emitted by [`trace`].
#[derive(Debug, Clone, PartialEq)]
pub struct TelemetryEvent {
    /// Logical operation name.
    pub operation: String,
    /// Recorded outcome classification.
    pub outcome: Outcome,
    /// Optional error code when `outcome` is [`Outcome::Error`] or [`Outcome::Exception`].
    pub error_code: Option<String>,
    /// Elapsed wall-clock duration in milliseconds.
    pub duration_ms: f64,
}

/// Sink abstraction for recording RailwayForge operation outcomes and latencies.
pub trait TelemetryRecorder {
    /// Records a completed [`TelemetryEvent`].
    fn record(&mut self, event: TelemetryEvent);
}

/// Thread-local / in-memory telemetry sink ideal for deterministic testing and metrics inspection.
#[derive(Debug, Default)]
pub struct InMemoryTelemetry {
    /// Recorded events in chronological order.
    pub events: Vec<TelemetryEvent>,
    /// Total traced invocations.
    pub total_count: u64,
    /// Total failed invocations (`Error` + `Exception`).
    pub error_count: u64,
}

impl TelemetryRecorder for InMemoryTelemetry {
    fn record(&mut self, event: TelemetryEvent) {
        self.total_count += 1;
        if event.outcome != Outcome::Ok {
            self.error_count += 1;
        }
        self.events.push(event);
    }
}

/// Executes `work` while measuring duration and recording success/error telemetry.
pub fn trace<T, E: ForgeErrorInfo>(
    operation_name: &str,
    recorder: &mut impl TelemetryRecorder,
    work: impl FnOnce() -> ForgeResult<T, E>,
) -> ForgeResult<T, E> {
    let start = Instant::now();
    let result = work();
    let duration_ms = start.elapsed().as_secs_f64() * 1000.0;

    match &result {
        ForgeResult::Ok(_) => recorder.record(TelemetryEvent {
            operation: operation_name.to_owned(),
            outcome: Outcome::Ok,
            error_code: None,
            duration_ms,
        }),
        ForgeResult::Err(err) => {
            let raw = err.code();
            let code = if raw.trim().is_empty() {
                "unknown"
            } else {
                raw
            };
            recorder.record(TelemetryEvent {
                operation: operation_name.to_owned(),
                outcome: Outcome::Error,
                error_code: Some(code.to_owned()),
                duration_ms,
            });
        }
    }

    result
}
