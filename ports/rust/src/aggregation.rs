//! Multi-error accumulation (`combine`, `collect`, `partition`, `traverse_all`)
//! and fail-fast aggregation (`zip`, `traverse`).

use crate::result::ForgeResult;

/// Result of splitting a sequence of results into successes and errors.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct PartitionResult<T, E> {
    /// Collected success values in input order.
    pub values: Vec<T>,
    /// Collected error values in input order.
    pub errors: Vec<E>,
}

/// Combines 2 results, accumulating all errors if any fail.
pub fn combine2<T1, T2, E>(
    r1: ForgeResult<T1, E>,
    r2: ForgeResult<T2, E>,
) -> ForgeResult<(T1, T2), Vec<E>> {
    match (r1, r2) {
        (ForgeResult::Ok(v1), ForgeResult::Ok(v2)) => ForgeResult::Ok((v1, v2)),
        (a, b) => {
            let mut errs = Vec::new();
            if let ForgeResult::Err(e) = a {
                errs.push(e);
            }
            if let ForgeResult::Err(e) = b {
                errs.push(e);
            }
            ForgeResult::Err(errs)
        }
    }
}

/// Combines 3 results, accumulating all errors if any fail.
pub fn combine3<T1, T2, T3, E>(
    r1: ForgeResult<T1, E>,
    r2: ForgeResult<T2, E>,
    r3: ForgeResult<T3, E>,
) -> ForgeResult<(T1, T2, T3), Vec<E>> {
    match (r1, r2, r3) {
        (ForgeResult::Ok(v1), ForgeResult::Ok(v2), ForgeResult::Ok(v3)) => {
            ForgeResult::Ok((v1, v2, v3))
        }
        (a, b, c) => {
            let mut errs = Vec::new();
            if let ForgeResult::Err(e) = a {
                errs.push(e);
            }
            if let ForgeResult::Err(e) = b {
                errs.push(e);
            }
            if let ForgeResult::Err(e) = c {
                errs.push(e);
            }
            ForgeResult::Err(errs)
        }
    }
}

/// Combines 4 results, accumulating all errors if any fail.
pub fn combine4<T1, T2, T3, T4, E>(
    r1: ForgeResult<T1, E>,
    r2: ForgeResult<T2, E>,
    r3: ForgeResult<T3, E>,
    r4: ForgeResult<T4, E>,
) -> ForgeResult<(T1, T2, T3, T4), Vec<E>> {
    match (r1, r2, r3, r4) {
        (ForgeResult::Ok(v1), ForgeResult::Ok(v2), ForgeResult::Ok(v3), ForgeResult::Ok(v4)) => {
            ForgeResult::Ok((v1, v2, v3, v4))
        }
        (a, b, c, d) => {
            let mut errs = Vec::new();
            if let ForgeResult::Err(e) = a {
                errs.push(e);
            }
            if let ForgeResult::Err(e) = b {
                errs.push(e);
            }
            if let ForgeResult::Err(e) = c {
                errs.push(e);
            }
            if let ForgeResult::Err(e) = d {
                errs.push(e);
            }
            ForgeResult::Err(errs)
        }
    }
}

/// Short-circuiting zip of 2 results, returning the first error or tuple `(T1, T2)`.
pub fn zip2<T1, T2, E>(r1: ForgeResult<T1, E>, r2: ForgeResult<T2, E>) -> ForgeResult<(T1, T2), E> {
    match r1 {
        ForgeResult::Err(e) => ForgeResult::Err(e),
        ForgeResult::Ok(v1) => match r2 {
            ForgeResult::Err(e) => ForgeResult::Err(e),
            ForgeResult::Ok(v2) => ForgeResult::Ok((v1, v2)),
        },
    }
}

/// Short-circuiting zip of 2 results projected via `selector`.
pub fn zip2_with<T1, T2, U, E>(
    r1: ForgeResult<T1, E>,
    r2: ForgeResult<T2, E>,
    selector: impl FnOnce(T1, T2) -> U,
) -> ForgeResult<U, E> {
    zip2(r1, r2).map(|(a, b)| selector(a, b))
}

/// Short-circuiting zip of 3 results.
pub fn zip3<T1, T2, T3, E>(
    r1: ForgeResult<T1, E>,
    r2: ForgeResult<T2, E>,
    r3: ForgeResult<T3, E>,
) -> ForgeResult<(T1, T2, T3), E> {
    match (r1, r2, r3) {
        (ForgeResult::Err(e), _, _) => ForgeResult::Err(e),
        (_, ForgeResult::Err(e), _) => ForgeResult::Err(e),
        (_, _, ForgeResult::Err(e)) => ForgeResult::Err(e),
        (ForgeResult::Ok(v1), ForgeResult::Ok(v2), ForgeResult::Ok(v3)) => {
            ForgeResult::Ok((v1, v2, v3))
        }
    }
}

/// Short-circuiting zip of 3 results projected via `selector`.
pub fn zip3_with<T1, T2, T3, U, E>(
    r1: ForgeResult<T1, E>,
    r2: ForgeResult<T2, E>,
    r3: ForgeResult<T3, E>,
    selector: impl FnOnce(T1, T2, T3) -> U,
) -> ForgeResult<U, E> {
    zip3(r1, r2, r3).map(|(a, b, c)| selector(a, b, c))
}

/// Short-circuiting zip of 4 results.
pub fn zip4<T1, T2, T3, T4, E>(
    r1: ForgeResult<T1, E>,
    r2: ForgeResult<T2, E>,
    r3: ForgeResult<T3, E>,
    r4: ForgeResult<T4, E>,
) -> ForgeResult<(T1, T2, T3, T4), E> {
    match (r1, r2, r3, r4) {
        (ForgeResult::Err(e), _, _, _) => ForgeResult::Err(e),
        (_, ForgeResult::Err(e), _, _) => ForgeResult::Err(e),
        (_, _, ForgeResult::Err(e), _) => ForgeResult::Err(e),
        (_, _, _, ForgeResult::Err(e)) => ForgeResult::Err(e),
        (ForgeResult::Ok(v1), ForgeResult::Ok(v2), ForgeResult::Ok(v3), ForgeResult::Ok(v4)) => {
            ForgeResult::Ok((v1, v2, v3, v4))
        }
    }
}

/// Short-circuiting zip of 4 results projected via `selector`.
pub fn zip4_with<T1, T2, T3, T4, U, E>(
    r1: ForgeResult<T1, E>,
    r2: ForgeResult<T2, E>,
    r3: ForgeResult<T3, E>,
    r4: ForgeResult<T4, E>,
    selector: impl FnOnce(T1, T2, T3, T4) -> U,
) -> ForgeResult<U, E> {
    zip4(r1, r2, r3, r4).map(|(a, b, c, d)| selector(a, b, c, d))
}

/// Collects an iterator of [`ForgeResult<T, E>`], returning all values or all accumulated errors.
pub fn collect<T, E>(
    results: impl IntoIterator<Item = ForgeResult<T, E>>,
) -> ForgeResult<Vec<T>, Vec<E>> {
    let iter = results.into_iter();
    let (lower, _) = iter.size_hint();
    let mut values = Vec::with_capacity(lower);
    let mut errors = Vec::new();

    for res in iter {
        match res {
            ForgeResult::Ok(v) if errors.is_empty() => values.push(v),
            ForgeResult::Ok(_) => {}
            ForgeResult::Err(e) => errors.push(e),
        }
    }

    if errors.is_empty() {
        ForgeResult::Ok(values)
    } else {
        ForgeResult::Err(errors)
    }
}

/// Partitions an iterator of [`ForgeResult<T, E>`] into values and errors (`values.len() + errors.len() == inputs`).
#[must_use]
pub fn partition<T, E>(
    results: impl IntoIterator<Item = ForgeResult<T, E>>,
) -> PartitionResult<T, E> {
    let iter = results.into_iter();
    let (lower, _) = iter.size_hint();
    let mut values = Vec::with_capacity(lower);
    let mut errors = Vec::new();

    for res in iter {
        match res {
            ForgeResult::Ok(v) => values.push(v),
            ForgeResult::Err(e) => errors.push(e),
        }
    }

    PartitionResult { values, errors }
}

/// Applies `selector` sequentially over `items`, short-circuiting on the first error.
pub fn traverse<In, Out, E>(
    items: impl IntoIterator<Item = In>,
    mut selector: impl FnMut(In) -> ForgeResult<Out, E>,
) -> ForgeResult<Vec<Out>, E> {
    let iter = items.into_iter();
    let (lower, _) = iter.size_hint();
    let mut values = Vec::with_capacity(lower);

    for item in iter {
        match selector(item) {
            ForgeResult::Ok(v) => values.push(v),
            ForgeResult::Err(e) => return ForgeResult::Err(e),
        }
    }
    ForgeResult::Ok(values)
}

/// Applies `selector` sequentially over `items`, accumulating all errors.
pub fn traverse_all<In, Out, E>(
    items: impl IntoIterator<Item = In>,
    mut selector: impl FnMut(In) -> ForgeResult<Out, E>,
) -> ForgeResult<Vec<Out>, Vec<E>> {
    let iter = items.into_iter();
    let (lower, _) = iter.size_hint();
    let mut values = Vec::with_capacity(lower);
    let mut errors = Vec::new();

    for item in iter {
        match selector(item) {
            ForgeResult::Ok(v) if errors.is_empty() => values.push(v),
            ForgeResult::Ok(_) => {}
            ForgeResult::Err(e) => errors.push(e),
        }
    }

    if errors.is_empty() {
        ForgeResult::Ok(values)
    } else {
        ForgeResult::Err(errors)
    }
}
