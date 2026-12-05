//! Closed domain error hierarchy and metadata trait matching C# `ForgeError`.

use std::borrow::Cow;
use std::error::Error;
use std::fmt;

/// Lightweight error contract used by telemetry and boundary adapters.
pub trait ForgeErrorInfo {
    /// Machine-readable error code.
    fn code(&self) -> &str;

    /// Human-readable error detail message.
    fn message(&self) -> &str;
}

/// Closed domain error hierarchy matching C# `ForgeError`.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum ForgeError {
    /// Input or invariant validation failure (HTTP 400).
    Validation {
        /// Field or parameter name that failed validation.
        field: Cow<'static, str>,
        /// Validation failure description.
        message: Cow<'static, str>,
    },
    /// Requested resource was not found (HTTP 404).
    NotFound {
        /// Resource kind.
        resource: Cow<'static, str>,
        /// Missing identifier.
        id: Cow<'static, str>,
        /// Not-found description.
        message: Cow<'static, str>,
    },
    /// State or concurrency conflict (HTTP 409).
    Conflict {
        /// Target resource or invariant in conflict.
        target: Cow<'static, str>,
        /// Conflict description.
        message: Cow<'static, str>,
    },
    /// Authentication failure (HTTP 401).
    Unauthorized {
        /// Authentication failure description.
        message: Cow<'static, str>,
    },
    /// Authorization failure (HTTP 403).
    Forbidden {
        /// Forbidden operation name.
        operation: Cow<'static, str>,
        /// Forbidden description.
        message: Cow<'static, str>,
    },
    /// Downstream dependency unavailable (HTTP 503).
    Unavailable {
        /// Dependency name.
        dependency: Cow<'static, str>,
        /// Availability error description.
        message: Cow<'static, str>,
    },
    /// Unexpected internal fault (HTTP 500; redacted by default at HTTP boundaries).
    Unexpected {
        /// Internal error description.
        message: Cow<'static, str>,
        /// Optional exception or fault type name.
        exception_type: Option<Cow<'static, str>>,
    },
}

impl ForgeError {
    /// Creates a [`ForgeError::Validation`].
    #[must_use]
    pub fn validation(
        field: impl Into<Cow<'static, str>>,
        message: impl Into<Cow<'static, str>>,
    ) -> Self {
        Self::Validation {
            field: field.into(),
            message: message.into(),
        }
    }

    /// Creates a [`ForgeError::NotFound`].
    #[must_use]
    pub fn not_found(
        resource: impl Into<Cow<'static, str>>,
        id: impl Into<Cow<'static, str>>,
        message: impl Into<Cow<'static, str>>,
    ) -> Self {
        Self::NotFound {
            resource: resource.into(),
            id: id.into(),
            message: message.into(),
        }
    }

    /// Creates a [`ForgeError::Conflict`].
    #[must_use]
    pub fn conflict(
        target: impl Into<Cow<'static, str>>,
        message: impl Into<Cow<'static, str>>,
    ) -> Self {
        Self::Conflict {
            target: target.into(),
            message: message.into(),
        }
    }

    /// Creates a [`ForgeError::Unauthorized`].
    #[must_use]
    pub fn unauthorized(message: impl Into<Cow<'static, str>>) -> Self {
        Self::Unauthorized {
            message: message.into(),
        }
    }

    /// Creates a [`ForgeError::Forbidden`].
    #[must_use]
    pub fn forbidden(
        operation: impl Into<Cow<'static, str>>,
        message: impl Into<Cow<'static, str>>,
    ) -> Self {
        Self::Forbidden {
            operation: operation.into(),
            message: message.into(),
        }
    }

    /// Creates a [`ForgeError::Unavailable`].
    #[must_use]
    pub fn unavailable(
        dependency: impl Into<Cow<'static, str>>,
        message: impl Into<Cow<'static, str>>,
    ) -> Self {
        Self::Unavailable {
            dependency: dependency.into(),
            message: message.into(),
        }
    }

    /// Creates a [`ForgeError::Unexpected`].
    #[must_use]
    pub fn unexpected(
        message: impl Into<Cow<'static, str>>,
        exception_type: Option<Cow<'static, str>>,
    ) -> Self {
        Self::Unexpected {
            message: message.into(),
            exception_type,
        }
    }

    /// Creates a [`ForgeError::Unexpected`] from any standard error value.
    #[must_use]
    pub fn from_error(err: &dyn Error) -> Self {
        Self::Unexpected {
            message: Cow::Owned(err.to_string()),
            exception_type: Some(Cow::Borrowed("std::error::Error")),
        }
    }

    /// Stable machine-readable error code.
    #[must_use]
    pub const fn code(&self) -> &'static str {
        match self {
            Self::Validation { .. } => "VALIDATION",
            Self::NotFound { .. } => "NOT_FOUND",
            Self::Conflict { .. } => "CONFLICT",
            Self::Unauthorized { .. } => "UNAUTHORIZED",
            Self::Forbidden { .. } => "FORBIDDEN",
            Self::Unavailable { .. } => "UNAVAILABLE",
            Self::Unexpected { .. } => "UNEXPECTED",
        }
    }

    /// Human-readable error detail message.
    #[must_use]
    pub fn message(&self) -> &str {
        match self {
            Self::Validation { message, .. }
            | Self::NotFound { message, .. }
            | Self::Conflict { message, .. }
            | Self::Unauthorized { message }
            | Self::Forbidden { message, .. }
            | Self::Unavailable { message, .. }
            | Self::Unexpected { message, .. } => message.as_ref(),
        }
    }

    /// Canonical HTTP status code for RFC 9457 ProblemDetails mapping.
    #[must_use]
    pub const fn http_status(&self) -> u16 {
        match self {
            Self::Validation { .. } => 400,
            Self::Unauthorized { .. } => 401,
            Self::Forbidden { .. } => 403,
            Self::NotFound { .. } => 404,
            Self::Conflict { .. } => 409,
            Self::Unavailable { .. } => 503,
            Self::Unexpected { .. } => 500,
        }
    }

    /// Canonical RFC 9457 ProblemDetails title.
    #[must_use]
    pub const fn title(&self) -> &'static str {
        match self {
            Self::Validation { .. } => "Validation Error",
            Self::Unauthorized { .. } => "Unauthorized",
            Self::Forbidden { .. } => "Forbidden",
            Self::NotFound { .. } => "Not Found",
            Self::Conflict { .. } => "Conflict",
            Self::Unavailable { .. } => "Service Unavailable",
            Self::Unexpected { .. } => "Internal Server Error",
        }
    }

    /// Returns `true` when this error is an internal [`ForgeError::Unexpected`].
    #[must_use]
    pub const fn is_unexpected(&self) -> bool {
        matches!(self, Self::Unexpected { .. })
    }
}

impl ForgeErrorInfo for ForgeError {
    fn code(&self) -> &str {
        self.code()
    }

    fn message(&self) -> &str {
        self.message()
    }
}

impl fmt::Display for ForgeError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        write!(f, "[{}] {}", self.code(), self.message())
    }
}

impl Error for ForgeError {}
