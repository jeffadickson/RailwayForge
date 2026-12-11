//! Zero-boxing Errors-as-Values and Railway-Oriented Programming library for Rust,
//! maintaining full semantic parity with RailwayForge (.NET 11 / C# 15) and C++26.

#![forbid(unsafe_code)]
#![warn(missing_docs)]

pub mod aggregation;
pub mod contextual;
pub mod error;
pub mod problem_details;
pub mod result;
pub mod telemetry;
pub mod unit;
pub mod validation_bag;

pub use aggregation::{
    PartitionResult, collect, combine2, combine3, combine4, partition, traverse, traverse_all,
    zip2, zip2_with, zip3, zip3_with, zip4, zip4_with,
};
pub use contextual::{ContextualError, ErrorContextFrame, ErrorMetadata};
pub use error::{ForgeError, ForgeErrorInfo};
pub use problem_details::{
    ProblemDetails, ProblemErrorItem, to_problem_details, to_problem_details_contextual,
    to_problem_details_list,
};
pub use result::{
    ForgeResult, RailwayExt, UnitResult, from_condition, from_condition_unit, from_option,
    from_std_result,
};
pub use telemetry::{InMemoryTelemetry, Outcome, TelemetryEvent, TelemetryRecorder, trace};
pub use unit::{UNIT, Unit};
pub use validation_bag::ValidationBag;
