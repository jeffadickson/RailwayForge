//! RFC 9457 ProblemDetails projection and JSON formatting with default redaction of Unexpected errors.

use std::collections::BTreeMap;
use std::fmt::Write as _;

use crate::contextual::ContextualError;
use crate::error::ForgeError;

/// Individual error summary item inside aggregated multi-error ProblemDetails payloads.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ProblemErrorItem {
    /// Machine-readable error code.
    pub code: String,
    /// Human-readable error message (redacted when unexpected unless opted in).
    pub message: String,
}

/// RFC 9457 ProblemDetails representation.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ProblemDetails {
    /// Optional RFC 9457 problem type URI.
    pub type_uri: Option<String>,
    /// Short, human-readable ProblemDetails title.
    pub title: String,
    /// HTTP status code (100..=599).
    pub status: u16,
    /// Detailed error description.
    pub detail: String,
    /// Optional RFC 9457 problem instance URI.
    pub instance: Option<String>,
    /// Canonical machine-readable code.
    pub code: String,
    /// Structured RFC 9457 extension members.
    pub extensions: BTreeMap<String, String>,
    /// Aggregated multi-error items (empty for single-error payloads).
    pub errors: Vec<ProblemErrorItem>,
}

impl ProblemDetails {
    /// Escapes a string according to RFC 8259 JSON string rules.
    #[must_use]
    pub fn escape_json(input: &str) -> String {
        let mut out = String::with_capacity(input.len() + 8);
        for ch in input.chars() {
            match ch {
                '"' => out.push_str("\\\""),
                '\\' => out.push_str("\\\\"),
                '\x08' => out.push_str("\\b"),
                '\x0C' => out.push_str("\\f"),
                '\n' => out.push_str("\\n"),
                '\r' => out.push_str("\\r"),
                '\t' => out.push_str("\\t"),
                c if (c as u32) < 0x20 => {
                    let _ = write!(out, "\\u{:04X}", c as u32);
                }
                c => out.push(c),
            }
        }
        out
    }

    /// Serializes this ProblemDetails payload to valid RFC 8259 JSON.
    #[must_use]
    pub fn to_json(&self) -> String {
        let mut json = String::from("{");
        let mut first = true;

        let push_str = |buf: &mut String, first_flag: &mut bool, key: &str, val: &str| {
            if !*first_flag {
                buf.push(',');
            }
            *first_flag = false;
            buf.push('"');
            buf.push_str(&Self::escape_json(key));
            buf.push_str("\":\"");
            buf.push_str(&Self::escape_json(val));
            buf.push('"');
        };

        if let Some(ref ty) = self.type_uri {
            push_str(&mut json, &mut first, "type", ty);
        }
        push_str(&mut json, &mut first, "title", &self.title);
        if !first {
            json.push(',');
        }
        first = false;
        let _ = write!(json, "\"status\":{}", self.status);
        push_str(&mut json, &mut first, "detail", &self.detail);
        if let Some(ref inst) = self.instance {
            push_str(&mut json, &mut first, "instance", inst);
        }
        push_str(&mut json, &mut first, "code", &self.code);

        for (k, v) in &self.extensions {
            push_str(&mut json, &mut first, k, v);
        }

        if !self.errors.is_empty() {
            json.push(',');
            json.push_str("\"errors\":[");
            for (idx, item) in self.errors.iter().enumerate() {
                if idx > 0 {
                    json.push(',');
                }
                let _ = write!(
                    json,
                    "{{\"code\":\"{}\",\"message\":\"{}\"}}",
                    Self::escape_json(&item.code),
                    Self::escape_json(&item.message)
                );
            }
            json.push(']');
        }

        json.push('}');
        json
    }
}

/// Converts a single [`ForgeError`] into [`ProblemDetails`], redacting [`ForgeError::Unexpected`] unless
/// `include_exception_details` is `true`.
#[must_use]
pub fn to_problem_details(error: &ForgeError, include_exception_details: bool) -> ProblemDetails {
    let mut extensions = BTreeMap::new();
    let mut detail = error.message().to_owned();

    match error {
        ForgeError::Validation { field, .. } => {
            extensions.insert("field".to_owned(), field.to_string());
        }
        ForgeError::NotFound { resource, id, .. } => {
            extensions.insert("resource".to_owned(), resource.to_string());
            extensions.insert("id".to_owned(), id.to_string());
        }
        ForgeError::Conflict { target, .. } => {
            extensions.insert("target".to_owned(), target.to_string());
        }
        ForgeError::Unauthorized { .. } => {}
        ForgeError::Forbidden { operation, .. } => {
            extensions.insert("operation".to_owned(), operation.to_string());
        }
        ForgeError::Unavailable { dependency, .. } => {
            extensions.insert("dependency".to_owned(), dependency.to_string());
        }
        ForgeError::Unexpected { exception_type, .. } => {
            if !include_exception_details {
                detail = "An unexpected error occurred.".to_owned();
            } else if let Some(ex_ty) = exception_type {
                extensions.insert("exceptionType".to_owned(), ex_ty.to_string());
            }
        }
    }

    ProblemDetails {
        type_uri: None,
        title: error.title().to_owned(),
        status: error.http_status(),
        detail,
        instance: None,
        code: error.code().to_owned(),
        extensions,
        errors: Vec::new(),
    }
}

/// Converts a [`ContextualError<ForgeError>`] into [`ProblemDetails`], redacting operational context
/// breadcrumbs by default unless `include_context_details` is `true`.
#[must_use]
pub fn to_problem_details_contextual(
    error: &ContextualError<ForgeError>,
    include_exception_details: bool,
    include_context_details: bool,
) -> ProblemDetails {
    let mut pd = to_problem_details(error.cause(), include_exception_details);
    if include_context_details && error.has_context() {
        pd.extensions
            .insert("context".to_owned(), error.format_context_trail(" -> "));
    }
    pd
}

/// Converts a non-empty slice of [`ForgeError`] values into RFC 9457 [`ProblemDetails`].
pub fn to_problem_details_list(
    errors: &[ForgeError],
    include_exception_details: bool,
) -> Result<ProblemDetails, &'static str> {
    if errors.is_empty() {
        return Err("Error list cannot be empty.");
    }
    if errors.len() == 1 {
        return Ok(to_problem_details(&errors[0], include_exception_details));
    }

    let items = errors
        .iter()
        .map(|err| ProblemErrorItem {
            code: err.code().to_owned(),
            message: if !include_exception_details && err.is_unexpected() {
                "An unexpected error occurred.".to_owned()
            } else {
                err.message().to_owned()
            },
        })
        .collect();

    Ok(ProblemDetails {
        type_uri: None,
        title: "One or more validation errors occurred.".to_owned(),
        status: 400,
        detail: format!("{} errors occurred.", errors.len()),
        instance: None,
        code: "VALIDATION_MULTIPLE".to_owned(),
        extensions: BTreeMap::new(),
        errors: items,
    })
}
