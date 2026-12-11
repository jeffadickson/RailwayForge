//! Zero-boxing `#[must_use]` result type, boundary constructors, and Railway extension trait.

use std::borrow::Cow;
use std::fmt;

use crate::contextual::{ContextualError, ErrorMetadata};
use crate::unit::{UNIT, Unit};

/// Zero-boxing Errors-as-Values discriminated union with `#[must_use]` compile-time safety (`RF0001`).
#[must_use = "ForgeResult<T, E> must be inspected, matched, or propagated (RF0001)"]
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash)]
pub enum ForgeResult<T, E> {
    /// Success branch carrying `T`.
    Ok(T),
    /// Error branch carrying `E`.
    Err(E),
}

/// Void-equivalent result carrying [`Unit`] on success and `E` on failure.
pub type UnitResult<E> = ForgeResult<Unit, E>;

impl<T, E> ForgeResult<T, E> {
    /// Creates a success [`ForgeResult`].
    #[inline]
    pub const fn ok(value: T) -> Self {
        Self::Ok(value)
    }

    /// Creates a failure [`ForgeResult`].
    #[inline]
    pub const fn err(error: E) -> Self {
        Self::Err(error)
    }

    /// Returns `true` when the result holds a success value.
    #[inline]
    #[must_use]
    pub const fn is_ok(&self) -> bool {
        matches!(self, Self::Ok(_))
    }

    /// Returns `true` when the result holds an error value.
    #[inline]
    #[must_use]
    pub const fn is_err(&self) -> bool {
        matches!(self, Self::Err(_))
    }

    /// Returns a reference to the success value if present.
    #[inline]
    #[must_use]
    pub const fn try_ok(&self) -> Option<&T> {
        match self {
            Self::Ok(v) => Some(v),
            Self::Err(_) => None,
        }
    }

    /// Returns a reference to the error value if present.
    #[inline]
    #[must_use]
    pub const fn try_err(&self) -> Option<&E> {
        match self {
            Self::Ok(_) => None,
            Self::Err(e) => Some(e),
        }
    }

    /// Converts into standard [`std::result::Result`], enabling native `?` propagation.
    #[inline]
    pub fn into_std(self) -> Result<T, E> {
        match self {
            Self::Ok(v) => Ok(v),
            Self::Err(e) => Err(e),
        }
    }

    /// Transforms the success value with `f`, leaving errors untouched.
    #[inline]
    pub fn map<U, F>(self, f: F) -> ForgeResult<U, E>
    where
        F: FnOnce(T) -> U,
    {
        match self {
            Self::Ok(v) => ForgeResult::Ok(f(v)),
            Self::Err(e) => ForgeResult::Err(e),
        }
    }

    /// Transforms the error value with `f`, leaving successes untouched.
    #[inline]
    pub fn map_error<E2, F>(self, f: F) -> ForgeResult<T, E2>
    where
        F: FnOnce(E) -> E2,
    {
        match self {
            Self::Ok(v) => ForgeResult::Ok(v),
            Self::Err(e) => ForgeResult::Err(f(e)),
        }
    }

    /// Monadic bind: invokes `f` on success or short-circuits existing errors.
    #[inline]
    pub fn bind<U, F>(self, f: F) -> ForgeResult<U, E>
    where
        F: FnOnce(T) -> ForgeResult<U, E>,
    {
        match self {
            Self::Ok(v) => f(v),
            Self::Err(e) => ForgeResult::Err(e),
        }
    }

    /// Guard combinator: keeps success when `pred(&value)` holds, else produces an error.
    #[inline]
    pub fn ensure<P, M>(self, pred: P, on_false: M) -> Self
    where
        P: FnOnce(&T) -> bool,
        M: FnOnce(&T) -> E,
    {
        match self {
            Self::Ok(v) if pred(&v) => Self::Ok(v),
            Self::Ok(v) => Self::Err(on_false(&v)),
            Self::Err(e) => Self::Err(e),
        }
    }

    /// Side-effect inspector on success, returning `self` unchanged.
    #[inline]
    pub fn tap<F>(self, f: F) -> Self
    where
        F: FnOnce(&T),
    {
        if let Self::Ok(ref v) = self {
            f(v);
        }
        self
    }

    /// Side-effect inspector on failure, returning `self` unchanged.
    #[inline]
    pub fn tap_error<F>(self, f: F) -> Self
    where
        F: FnOnce(&E),
    {
        if let Self::Err(ref e) = self {
            f(e);
        }
        self
    }

    /// Total recovery to `T` via `fallback`.
    #[inline]
    #[must_use]
    pub fn recover<F>(self, fallback: F) -> T
    where
        F: FnOnce(E) -> T,
    {
        match self {
            Self::Ok(v) => v,
            Self::Err(e) => fallback(e),
        }
    }

    /// Recovers from an error by computing a fallback [`ForgeResult<T, E2>`].
    #[inline]
    pub fn or_else_res<E2, F>(self, recover: F) -> ForgeResult<T, E2>
    where
        F: FnOnce(E) -> ForgeResult<T, E2>,
    {
        match self {
            Self::Ok(v) => ForgeResult::Ok(v),
            Self::Err(e) => recover(e),
        }
    }

    /// Exhaustive branch projection.
    #[inline]
    #[must_use]
    pub fn match_res<Out, FOk, FErr>(self, on_ok: FOk, on_err: FErr) -> Out
    where
        FOk: FnOnce(T) -> Out,
        FErr: FnOnce(E) -> Out,
    {
        match self {
            Self::Ok(v) => on_ok(v),
            Self::Err(e) => on_err(e),
        }
    }

    /// Discards the success payload, producing a [`UnitResult<E>`].
    #[inline]
    pub fn discard_value(self) -> UnitResult<E> {
        match self {
            Self::Ok(_) => ForgeResult::Ok(UNIT),
            Self::Err(e) => ForgeResult::Err(e),
        }
    }

    /// Extracts the success value or panics with the message formatted by `to_msg`.
    #[inline]
    #[must_use]
    pub fn expect_with<F>(self, to_msg: F) -> T
    where
        F: FnOnce(E) -> String,
    {
        match self {
            Self::Ok(v) => v,
            Self::Err(e) => panic!("{}", to_msg(e)),
        }
    }
}

impl<T, E> ForgeResult<T, ContextualError<E>> {
    /// Prepends a context frame onto an existing [`ContextualError<E>`] without double-wrapping.
    #[inline]
    pub fn with_context(self, context: impl Into<Cow<'static, str>>) -> Self {
        match self {
            Self::Ok(v) => Self::Ok(v),
            Self::Err(err) => Self::Err(err.wrap(context)),
        }
    }

    /// Prepends a context frame and structured metadata onto an existing [`ContextualError<E>`].
    #[inline]
    pub fn with_context_meta(
        self,
        context: impl Into<Cow<'static, str>>,
        metadata: impl IntoIterator<Item = ErrorMetadata>,
    ) -> Self {
        match self {
            Self::Ok(v) => Self::Ok(v),
            Self::Err(err) => Self::Err(err.wrap_with_metadata(context, metadata)),
        }
    }

    /// Lazily computes and prepends a context frame onto an existing [`ContextualError<E>`] only on error.
    #[inline]
    pub fn with_context_lazy<F, S>(self, make_context: F) -> Self
    where
        F: FnOnce() -> S,
        S: Into<Cow<'static, str>>,
    {
        match self {
            Self::Ok(v) => Self::Ok(v),
            Self::Err(err) => Self::Err(err.wrap(make_context())),
        }
    }

    /// Translates the underlying cause to `E2` while preserving the full context trail and prior cause.
    #[inline]
    pub fn wrap_cause<E2>(
        self,
        outer_cause: E2,
        context: impl Into<Cow<'static, str>>,
    ) -> ForgeResult<T, ContextualError<E2>>
    where
        E: fmt::Debug + Send + Sync + 'static,
    {
        match self {
            Self::Ok(v) => ForgeResult::Ok(v),
            Self::Err(err) => ForgeResult::Err(err.wrap_cause(outer_cause, context)),
        }
    }

    /// Translates the underlying cause to `E2` with structured metadata while preserving prior causes.
    #[inline]
    pub fn wrap_cause_meta<E2>(
        self,
        outer_cause: E2,
        context: impl Into<Cow<'static, str>>,
        metadata: impl IntoIterator<Item = ErrorMetadata>,
    ) -> ForgeResult<T, ContextualError<E2>>
    where
        E: fmt::Debug + Send + Sync + 'static,
    {
        match self {
            Self::Ok(v) => ForgeResult::Ok(v),
            Self::Err(err) => {
                ForgeResult::Err(err.wrap_cause_with_metadata(outer_cause, context, metadata))
            }
        }
    }
}

impl<T, E> From<Result<T, E>> for ForgeResult<T, E> {
    #[inline]
    fn from(value: Result<T, E>) -> Self {
        match value {
            Ok(v) => Self::Ok(v),
            Err(e) => Self::Err(e),
        }
    }
}

impl<T, E> From<ForgeResult<T, E>> for Result<T, E> {
    #[inline]
    fn from(value: ForgeResult<T, E>) -> Self {
        value.into_std()
    }
}

/// Extension combinators implemented on both [`ForgeResult<T, E>`] and [`std::result::Result<T, E>`].
pub trait RailwayExt<T, E>: Sized {
    /// Converts to [`ForgeResult<T, E>`].
    fn into_forge(self) -> ForgeResult<T, E>;

    /// Guard combinator matching RailwayForge's `Ensure`.
    fn ensure_res<P, M>(self, pred: P, on_false: M) -> ForgeResult<T, E>
    where
        P: FnOnce(&T) -> bool,
        M: FnOnce(&T) -> E,
    {
        self.into_forge().ensure(pred, on_false)
    }

    /// Total recovery matching RailwayForge's `Recover`.
    fn recover_res<F>(self, fallback: F) -> T
    where
        F: FnOnce(E) -> T,
    {
        self.into_forge().recover(fallback)
    }

    /// Drops the success value, returning [`UnitResult<E>`].
    fn discard_value_res(self) -> UnitResult<E> {
        self.into_forge().discard_value()
    }

    /// Attaches a context frame on error, lifting `E` into [`ContextualError<E>`].
    fn with_context(
        self,
        context: impl Into<Cow<'static, str>>,
    ) -> ForgeResult<T, ContextualError<E>> {
        self.into_forge()
            .map_error(|err| ContextualError::with_context(err, context))
    }

    /// Attaches a context frame with structured metadata on error, lifting `E` into [`ContextualError<E>`].
    fn with_context_meta(
        self,
        context: impl Into<Cow<'static, str>>,
        metadata: impl IntoIterator<Item = ErrorMetadata>,
    ) -> ForgeResult<T, ContextualError<E>> {
        self.into_forge()
            .map_error(|err| ContextualError::with_context_meta(err, context, metadata))
    }

    /// Lazily computes and attaches a context frame only when failed (zero formatting on `Ok`).
    fn with_context_lazy<F, S>(self, make_context: F) -> ForgeResult<T, ContextualError<E>>
    where
        F: FnOnce() -> S,
        S: Into<Cow<'static, str>>,
    {
        self.into_forge()
            .map_error(|err| ContextualError::with_context(err, make_context()))
    }

    /// Translates `E` into `E2` while preserving `E` as an inner cause for Go-style inspection.
    fn wrap_cause<E2>(
        self,
        outer_cause: E2,
        context: impl Into<Cow<'static, str>>,
    ) -> ForgeResult<T, ContextualError<E2>>
    where
        E: fmt::Debug + Send + Sync + 'static,
    {
        self.into_forge()
            .map_error(|err| ContextualError::new(err).wrap_cause(outer_cause, context))
    }

    /// Translates `E` into `E2` with structured metadata while preserving `E` as an inner cause.
    fn wrap_cause_meta<E2>(
        self,
        outer_cause: E2,
        context: impl Into<Cow<'static, str>>,
        metadata: impl IntoIterator<Item = ErrorMetadata>,
    ) -> ForgeResult<T, ContextualError<E2>>
    where
        E: fmt::Debug + Send + Sync + 'static,
    {
        self.into_forge().map_error(|err| {
            ContextualError::new(err).wrap_cause_with_metadata(outer_cause, context, metadata)
        })
    }
}

impl<T, E> RailwayExt<T, E> for ForgeResult<T, E> {
    #[inline]
    fn into_forge(self) -> ForgeResult<T, E> {
        self
    }
}

impl<T, E> RailwayExt<T, E> for Result<T, E> {
    #[inline]
    fn into_forge(self) -> ForgeResult<T, E> {
        ForgeResult::from(self)
    }
}

/// Converts a standard [`std::result::Result<T, Ex>`] at an error-mapping boundary into [`ForgeResult<T, E>`].
#[inline]
pub fn from_std_result<T, Ex, E>(
    res: Result<T, Ex>,
    map_err: impl FnOnce(Ex) -> E,
) -> ForgeResult<T, E> {
    match res {
        Ok(v) => ForgeResult::Ok(v),
        Err(ex) => ForgeResult::Err(map_err(ex)),
    }
}

/// Constructs [`ForgeResult<T, E>`] from a boolean condition and lazy error factory.
#[inline]
pub fn from_condition<T, E>(
    condition: bool,
    value: T,
    on_false: impl FnOnce() -> E,
) -> ForgeResult<T, E> {
    if condition {
        ForgeResult::Ok(value)
    } else {
        ForgeResult::Err(on_false())
    }
}

/// Constructs [`UnitResult<E>`] from a boolean condition and lazy error factory.
#[inline]
pub fn from_condition_unit<E>(condition: bool, on_false: impl FnOnce() -> E) -> UnitResult<E> {
    if condition {
        ForgeResult::Ok(UNIT)
    } else {
        ForgeResult::Err(on_false())
    }
}

/// Converts [`Option<T>`] into [`ForgeResult<T, E>`] using a lazy error factory on `None`.
#[inline]
pub fn from_option<T, E>(opt: Option<T>, on_none: impl FnOnce() -> E) -> ForgeResult<T, E> {
    match opt {
        Some(v) => ForgeResult::Ok(v),
        None => ForgeResult::Err(on_none()),
    }
}
