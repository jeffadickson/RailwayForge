//! Explicit zero-size unit value used for void-equivalent [`crate::UnitResult`] pipelines.

/// Zero-size unit value equivalent to void in RailwayForge result pipelines.
#[derive(Debug, Clone, Copy, PartialEq, Eq, PartialOrd, Ord, Hash, Default)]
pub struct Unit;

/// Canonical [`Unit`] constant.
pub const UNIT: Unit = Unit;
