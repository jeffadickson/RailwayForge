//! Orthogonal contextual error wrapping with strongly-typed causes and Go-style root-cause inspection.

use std::any::{Any, TypeId};
use std::borrow::Cow;
use std::error::Error;
use std::fmt;
use std::sync::Arc;

use crate::error::{ForgeError, ForgeErrorInfo};

/// Structured key-value diagnostic metadata attached to an [`ErrorContextFrame`].
#[derive(Debug, Clone, PartialEq, Eq, Hash)]
pub struct ErrorMetadata {
    /// Metadata key (for example, `"uart"`, `"reg"`, or `"row"`).
    pub key: Cow<'static, str>,
    /// Formatted metadata value.
    pub value: Cow<'static, str>,
}

impl ErrorMetadata {
    /// Creates a new [`ErrorMetadata`] entry.
    #[must_use]
    pub fn new(key: impl Into<Cow<'static, str>>, value: impl Into<Cow<'static, str>>) -> Self {
        Self {
            key: key.into(),
            value: value.into(),
        }
    }
}

impl From<(&'static str, &'static str)> for ErrorMetadata {
    fn from((key, value): (&'static str, &'static str)) -> Self {
        Self::new(key, value)
    }
}

impl From<(&'static str, String)> for ErrorMetadata {
    fn from((key, value): (&'static str, String)) -> Self {
        Self::new(key, value)
    }
}

impl From<(String, String)> for ErrorMetadata {
    fn from((key, value): (String, String)) -> Self {
        Self::new(key, value)
    }
}

impl fmt::Display for ErrorMetadata {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        write!(f, "{}={}", self.key, self.value)
    }
}

#[derive(Clone)]
struct InnerCause {
    type_id: TypeId,
    summary: String,
    value: Arc<dyn Any + Send + Sync>,
}

impl InnerCause {
    fn new<E: fmt::Debug + Send + Sync + 'static>(cause: E) -> Self {
        let value: Arc<dyn Any + Send + Sync> = Arc::new(cause);
        let summary = if let Some(fe) = value.downcast_ref::<ForgeError>() {
            fe.to_string()
        } else if let Some(dbg) = value.downcast_ref::<E>() {
            format!("{dbg:?}")
        } else {
            String::from("cause")
        };
        Self {
            type_id: TypeId::of::<E>(),
            summary,
            value,
        }
    }

    fn downcast_ref<C: 'static>(&self) -> Option<&C> {
        self.value.downcast_ref::<C>()
    }
}

impl fmt::Debug for InnerCause {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        f.debug_struct("InnerCause")
            .field("summary", &self.summary)
            .finish()
    }
}

impl PartialEq for InnerCause {
    fn eq(&self, other: &Self) -> bool {
        self.type_id == other.type_id && self.summary == other.summary
    }
}

impl Eq for InnerCause {}

/// Immutable context frame attached as an error bubbles up through subsystem or ETL layers.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ErrorContextFrame {
    /// Human-readable operation or layer label (for example, `"init uart0"`).
    pub context: Cow<'static, str>,
    /// Optional structured key-value metadata attached to this frame.
    pub metadata: Vec<ErrorMetadata>,
    inner_cause: Option<InnerCause>,
}

impl ErrorContextFrame {
    /// Formats this frame as `context` or `context [k1=v1, k2=v2]`.
    #[must_use]
    pub fn format_frame(&self) -> String {
        if self.metadata.is_empty() {
            return self.context.to_string();
        }
        let mut out = String::from(self.context.as_ref());
        out.push_str(" [");
        for (idx, meta) in self.metadata.iter().enumerate() {
            if idx > 0 {
                out.push_str(", ");
            }
            out.push_str(meta.key.as_ref());
            out.push('=');
            out.push_str(meta.value.as_ref());
        }
        out.push(']');
        out
    }
}

impl fmt::Display for ErrorContextFrame {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        f.write_str(&self.format_frame())
    }
}

/// Orthogonal contextual error wrapper pairing a strongly-typed `E` cause with an immutable
/// breadcrumb trail of [`ErrorContextFrame`]s and optional preserved inner causes.
///
/// Unwrapped errors (`ContextualError::new(err)`) allocate zero heap bytes (`Vec::new()` does not allocate),
/// and callers can still exhaustively `match err.cause()` while inspecting cross-layer causes with
/// [`ContextualError::has_cause`] and [`ContextualError::try_find_cause`].
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ContextualError<E> {
    cause: E,
    // Stored innermost-first so wrapping is O(1) amortized; exposed outermost-first via iter_frames().
    frames: Vec<ErrorContextFrame>,
}

impl<E> ContextualError<E> {
    /// Creates an unwrapped [`ContextualError`] carrying `cause` (zero heap allocation).
    #[inline]
    #[must_use]
    pub const fn new(cause: E) -> Self {
        Self {
            cause,
            frames: Vec::new(),
        }
    }

    /// Creates a [`ContextualError`] with a single context frame.
    #[must_use]
    pub fn with_context(cause: E, context: impl Into<Cow<'static, str>>) -> Self {
        Self::new(cause).wrap(context)
    }

    /// Creates a [`ContextualError`] with a single context frame and structured metadata.
    #[must_use]
    pub fn with_context_meta(
        cause: E,
        context: impl Into<Cow<'static, str>>,
        metadata: impl IntoIterator<Item = ErrorMetadata>,
    ) -> Self {
        Self::new(cause).wrap_with_metadata(context, metadata)
    }

    /// Returns a reference to the strongly-typed underlying cause for exhaustive `match`ing.
    #[inline]
    #[must_use]
    pub const fn cause(&self) -> &E {
        &self.cause
    }

    /// Consumes the wrapper and returns the underlying typed cause.
    #[inline]
    #[must_use]
    pub fn into_cause(self) -> E {
        self.cause
    }

    /// Returns `true` when at least one context frame has been attached.
    #[inline]
    #[must_use]
    pub const fn has_context(&self) -> bool {
        !self.frames.is_empty()
    }

    /// Returns the number of context frames attached to this error.
    #[inline]
    #[must_use]
    pub const fn context_depth(&self) -> usize {
        self.frames.len()
    }

    /// Iterates over attached context frames from outermost to innermost.
    pub fn iter_frames(&self) -> impl DoubleEndedIterator<Item = &ErrorContextFrame> {
        self.frames.iter().rev()
    }

    /// Attaches an outer context frame while preserving the exact typed cause `E`.
    #[must_use]
    pub fn wrap(mut self, context: impl Into<Cow<'static, str>>) -> Self {
        self.frames.push(ErrorContextFrame {
            context: context.into(),
            metadata: Vec::new(),
            inner_cause: None,
        });
        self
    }

    /// Attaches an outer context frame with structured metadata while preserving the exact typed cause `E`.
    #[must_use]
    pub fn wrap_with_metadata(
        mut self,
        context: impl Into<Cow<'static, str>>,
        metadata: impl IntoIterator<Item = ErrorMetadata>,
    ) -> Self {
        self.frames.push(ErrorContextFrame {
            context: context.into(),
            metadata: metadata.into_iter().collect(),
            inner_cause: None,
        });
        self
    }

    /// Translates this error into a higher-layer `E2` while attaching `context` and preserving
    /// both the existing context trail and the prior `E` cause for Go-style inspection.
    #[must_use]
    pub fn wrap_cause<E2>(
        mut self,
        outer_cause: E2,
        context: impl Into<Cow<'static, str>>,
    ) -> ContextualError<E2>
    where
        E: fmt::Debug + Send + Sync + 'static,
    {
        self.frames.push(ErrorContextFrame {
            context: context.into(),
            metadata: Vec::new(),
            inner_cause: Some(InnerCause::new(self.cause)),
        });
        ContextualError {
            cause: outer_cause,
            frames: self.frames,
        }
    }

    /// Translates this error into a higher-layer `E2` with structured metadata while preserving
    /// both the existing context trail and the prior `E` cause.
    #[must_use]
    pub fn wrap_cause_with_metadata<E2>(
        mut self,
        outer_cause: E2,
        context: impl Into<Cow<'static, str>>,
        metadata: impl IntoIterator<Item = ErrorMetadata>,
    ) -> ContextualError<E2>
    where
        E: fmt::Debug + Send + Sync + 'static,
    {
        self.frames.push(ErrorContextFrame {
            context: context.into(),
            metadata: metadata.into_iter().collect(),
            inner_cause: Some(InnerCause::new(self.cause)),
        });
        ContextualError {
            cause: outer_cause,
            frames: self.frames,
        }
    }

    /// Finds the outermost cause in the chain matching `C` (Go `errors.As` equivalent).
    #[must_use]
    pub fn try_find_cause<C: 'static>(&self) -> Option<&C>
    where
        E: 'static,
    {
        if let Some(direct) = (&self.cause as &dyn Any).downcast_ref::<C>() {
            return Some(direct);
        }
        for frame in self.iter_frames() {
            if let Some(ref inner) = frame.inner_cause
                && let Some(found) = inner.downcast_ref::<C>()
            {
                return Some(found);
            }
        }
        None
    }

    /// Finds the deepest (root) cause in the chain matching `C`.
    #[must_use]
    pub fn try_find_root_cause<C: 'static>(&self) -> Option<&C>
    where
        E: 'static,
    {
        let mut found = (&self.cause as &dyn Any).downcast_ref::<C>();
        for frame in self.iter_frames() {
            if let Some(ref inner) = frame.inner_cause
                && let Some(inner_match) = inner.downcast_ref::<C>()
            {
                found = Some(inner_match);
            }
        }
        found
    }

    /// Returns `true` when the immediate cause or any preserved inner cause equals `expected`
    /// (Go `errors.Is` equivalent).
    #[must_use]
    pub fn has_cause<C: PartialEq + 'static>(&self, expected: &C) -> bool
    where
        E: 'static,
    {
        if let Some(direct) = (&self.cause as &dyn Any).downcast_ref::<C>()
            && direct == expected
        {
            return true;
        }
        for frame in self.iter_frames() {
            if let Some(ref inner) = frame.inner_cause
                && let Some(inner_match) = inner.downcast_ref::<C>()
                && inner_match == expected
            {
                return true;
            }
        }
        false
    }

    /// Formats only the context breadcrumb trail from outermost to innermost.
    #[must_use]
    pub fn format_context_trail(&self, separator: &str) -> String {
        if self.frames.is_empty() {
            return String::new();
        }
        let mut out = String::new();
        for (idx, frame) in self.iter_frames().enumerate() {
            if idx > 0 {
                out.push_str(separator);
            }
            out.push_str(&frame.format_frame());
        }
        out
    }

    fn format_chain_with(&self, separator: &str, cause_text: &str) -> String {
        let mut out = String::new();
        for frame in self.iter_frames() {
            out.push_str(&frame.format_frame());
            out.push_str(separator);
        }
        out.push_str(cause_text);

        let mut has_inner = false;
        for frame in self.iter_frames() {
            if let Some(ref inner) = frame.inner_cause {
                if !has_inner {
                    out.push_str(" (caused by: ");
                    has_inner = true;
                } else {
                    out.push_str(" -> ");
                }
                out.push_str(&inner.summary);
            }
        }
        if has_inner {
            out.push(')');
        }
        out
    }

    /// Formats the full diagnostic chain using `Display` for the immediate cause.
    #[must_use]
    pub fn format_chain(&self) -> String
    where
        E: fmt::Display,
    {
        self.format_chain_with(": ", &self.cause.to_string())
    }

    /// Formats the full diagnostic chain using `Debug` for the immediate cause (ideal for plain enums).
    #[must_use]
    pub fn format_chain_debug(&self) -> String
    where
        E: fmt::Debug,
    {
        self.format_chain_with(": ", &format!("{:?}", self.cause))
    }
}

impl<E> From<E> for ContextualError<E> {
    #[inline]
    fn from(cause: E) -> Self {
        Self::new(cause)
    }
}

impl<E: ForgeErrorInfo> ForgeErrorInfo for ContextualError<E> {
    fn code(&self) -> &str {
        self.cause.code()
    }

    fn message(&self) -> &str {
        self.cause.message()
    }
}

impl<E: fmt::Display> fmt::Display for ContextualError<E> {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        f.write_str(&self.format_chain())
    }
}

impl<E: Error + 'static> Error for ContextualError<E> {
    fn source(&self) -> Option<&(dyn Error + 'static)> {
        Some(&self.cause)
    }
}
