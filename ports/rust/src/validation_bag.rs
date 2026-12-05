//! Multi-error accumulating builder matching C# `ValidationBag<TError>`.

use crate::result::{ForgeResult, UnitResult};
use crate::unit::UNIT;

/// Zero-heap-until-error validation error accumulator.
#[derive(Debug, Clone, Default)]
pub struct ValidationBag<E> {
    errors: Vec<E>,
}

impl<E> ValidationBag<E> {
    /// Creates an empty [`ValidationBag`] with zero heap allocation until the first error.
    #[must_use]
    pub const fn new() -> Self {
        Self { errors: Vec::new() }
    }

    /// Creates an empty [`ValidationBag`] pre-sized for `capacity` errors.
    #[must_use]
    pub fn with_capacity(capacity: usize) -> Self {
        Self {
            errors: Vec::with_capacity(capacity),
        }
    }

    /// Returns `true` when zero errors have been recorded.
    #[must_use]
    pub fn is_valid(&self) -> bool {
        self.errors.is_empty()
    }

    /// Returns `true` when at least one error has been recorded.
    #[must_use]
    pub fn has_errors(&self) -> bool {
        !self.errors.is_empty()
    }

    /// Number of accumulated errors.
    #[must_use]
    pub fn len(&self) -> usize {
        self.errors.len()
    }

    /// Returns `true` when `len() == 0`.
    #[must_use]
    pub fn is_empty(&self) -> bool {
        self.errors.is_empty()
    }

    /// Read-only slice of accumulated errors.
    #[must_use]
    pub fn errors(&self) -> &[E] {
        &self.errors
    }

    /// Records `error` when `condition` is `false`.
    pub fn check(&mut self, condition: bool, error: E) -> &mut Self {
        if !condition {
            self.errors.push(error);
        }
        self
    }

    /// Records `on_false()` when `condition` is `false`.
    pub fn check_with(&mut self, condition: bool, on_false: impl FnOnce() -> E) -> &mut Self {
        if !condition {
            self.errors.push(on_false());
        }
        self
    }

    /// Unconditionally appends an error.
    pub fn add(&mut self, error: E) -> &mut Self {
        self.errors.push(error);
        self
    }

    /// Appends multiple errors.
    pub fn add_range(&mut self, errors: impl IntoIterator<Item = E>) -> &mut Self {
        self.errors.extend(errors);
        self
    }

    /// Merges a single-error [`ForgeResult`] into the bag.
    pub fn merge_result<T>(&mut self, result: ForgeResult<T, E>) -> &mut Self {
        if let ForgeResult::Err(e) = result {
            self.errors.push(e);
        }
        self
    }

    /// Merges a multi-error [`ForgeResult`] into the bag.
    pub fn merge_multi<T>(&mut self, result: ForgeResult<T, Vec<E>>) -> &mut Self {
        if let ForgeResult::Err(errs) = result {
            self.errors.extend(errs);
        }
        self
    }

    /// Merges another [`ValidationBag`] into `self`.
    pub fn merge_bag(&mut self, other: &Self) -> &mut Self
    where
        E: Clone,
    {
        self.errors.extend(other.errors.iter().cloned());
        self
    }

    /// Clears all accumulated errors.
    pub fn clear(&mut self) {
        self.errors.clear();
    }

    /// Builds `ForgeResult::Ok(value)` when valid, or `ForgeResult::Err(errors)` otherwise.
    pub fn build<T>(self, value: T) -> ForgeResult<T, Vec<E>> {
        if self.errors.is_empty() {
            ForgeResult::Ok(value)
        } else {
            ForgeResult::Err(self.errors)
        }
    }

    /// Builds `ForgeResult::Ok(factory())` when valid, skipping `factory` when errors exist.
    pub fn build_with<T>(self, factory: impl FnOnce() -> T) -> ForgeResult<T, Vec<E>> {
        if self.errors.is_empty() {
            ForgeResult::Ok(factory())
        } else {
            ForgeResult::Err(self.errors)
        }
    }

    /// Builds a [`UnitResult<Vec<E>>`].
    pub fn build_unit(self) -> UnitResult<Vec<E>> {
        if self.errors.is_empty() {
            ForgeResult::Ok(UNIT)
        } else {
            ForgeResult::Err(self.errors)
        }
    }
}
