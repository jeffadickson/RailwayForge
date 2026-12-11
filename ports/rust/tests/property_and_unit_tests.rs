use railwayforge::{
    ContextualError, ErrorMetadata, ForgeError, ForgeErrorInfo, ForgeResult, InMemoryTelemetry,
    Outcome, ProblemDetails, RailwayExt, UNIT, UnitResult, ValidationBag, collect, combine2,
    combine3, combine4, from_condition, from_condition_unit, from_option, from_std_result,
    partition, to_problem_details, to_problem_details_contextual, to_problem_details_list, trace,
    traverse, traverse_all, zip2, zip2_with, zip3, zip4,
};

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
enum TestErr {
    Negative,
    Odd,
    TooBig,
}

impl ForgeErrorInfo for TestErr {
    fn code(&self) -> &str {
        match self {
            Self::Negative => "NEGATIVE",
            Self::Odd => "ODD",
            Self::TooBig => "TOO_BIG",
        }
    }

    fn message(&self) -> &str {
        match self {
            Self::Negative => "negative value",
            Self::Odd => "odd value",
            Self::TooBig => "too big",
        }
    }
}

fn next_u32(state: &mut u64) -> u32 {
    *state ^= *state >> 12;
    *state ^= *state << 25;
    *state ^= *state >> 27;
    ((*state).wrapping_mul(0x2545_F491_4F6C_DD1D) >> 32) as u32
}

#[test]
fn property_laws_1000_iterations() {
    let mut seed = 0x9E37_79B9_7F4A_7C15_u64;
    for _ in 0..1000 {
        let raw = (next_u32(&mut seed) % 200) as i32 - 50;
        let is_err = next_u32(&mut seed).is_multiple_of(3);
        let r: ForgeResult<i32, TestErr> = if is_err {
            ForgeResult::Err(TestErr::Odd)
        } else {
            ForgeResult::Ok(raw)
        };

        let f = |x: i32| x + 7;
        let g = |x: i32| x * 3;
        let m1 = |x: i32| {
            if x % 2 == 0 {
                ForgeResult::Ok(x / 2)
            } else {
                ForgeResult::Err(TestErr::Odd)
            }
        };
        let m2 = |x: i32| {
            if x >= 0 {
                ForgeResult::Ok(x + 11)
            } else {
                ForgeResult::Err(TestErr::Negative)
            }
        };

        assert_eq!(r.map(|x| x), r);
        assert_eq!(r.map(f).map(g), r.map(|x| g(f(x))));
        assert_eq!(r.bind(ForgeResult::Ok), r);
        assert_eq!(r.bind(m1).bind(m2), r.bind(|x| m1(x).bind(m2)));

        let n = (next_u32(&mut seed) % 12) as usize;
        let inputs: Vec<ForgeResult<i32, TestErr>> = (0..n)
            .map(|i| {
                if next_u32(&mut seed).is_multiple_of(2) {
                    ForgeResult::Ok(i as i32)
                } else {
                    ForgeResult::Err(TestErr::TooBig)
                }
            })
            .collect();

        let part = partition(inputs.iter().copied());
        assert_eq!(part.values.len() + part.errors.len(), inputs.len());

        let collected = collect(inputs);
        if part.errors.is_empty() {
            assert_eq!(collected, ForgeResult::Ok(part.values));
        } else {
            assert_eq!(collected, ForgeResult::Err(part.errors));
        }
    }
}

#[test]
fn std_result_interop_and_combinators_work() {
    let std_ok: Result<i32, TestErr> = Ok(21);
    let mapped = std_ok
        .into_forge()
        .map(|x| x * 2)
        .ensure(|&x| x == 42, |_| TestErr::TooBig);
    assert_eq!(mapped, ForgeResult::Ok(42));
    assert_eq!(mapped.try_ok(), Some(&42));
    assert_eq!(mapped.try_err(), None);
    let ensured_fail = mapped.ensure(|&x| x > 100, |_| TestErr::Negative);
    assert_eq!(ensured_fail, ForgeResult::Err(TestErr::Negative));
    assert_eq!(ensured_fail.try_ok(), None);
    assert_eq!(ensured_fail.try_err(), Some(&TestErr::Negative));

    let back_to_std: Result<i32, TestErr> = mapped.into();
    assert_eq!(back_to_std.recover_res(|_| -1), 42);

    let unit_ok: UnitResult<TestErr> = std_ok.discard_value_res();
    assert_eq!(unit_ok, ForgeResult::Ok(UNIT));

    let converted = from_std_result(Err::<i32, &str>("boom"), |_| TestErr::Negative);
    assert_eq!(converted, ForgeResult::Err(TestErr::Negative));
    assert_eq!(
        from_condition(false, 10, || TestErr::Odd),
        ForgeResult::Err(TestErr::Odd)
    );
    assert_eq!(
        from_condition_unit(true, || TestErr::Odd),
        ForgeResult::Ok(UNIT)
    );
    assert_eq!(
        from_option(None::<i32>, || TestErr::TooBig),
        ForgeResult::Err(TestErr::TooBig)
    );
}

#[test]
fn aggregation_and_validation_bag_work() {
    assert_eq!(
        combine2(ForgeResult::<_, TestErr>::Ok(1), ForgeResult::Ok(2)),
        ForgeResult::Ok((1, 2))
    );
    assert_eq!(
        combine3(
            ForgeResult::Ok(1),
            ForgeResult::<i32, _>::Err(TestErr::Negative),
            ForgeResult::<i32, _>::Err(TestErr::TooBig)
        ),
        ForgeResult::Err(vec![TestErr::Negative, TestErr::TooBig])
    );
    assert_eq!(
        combine4(
            ForgeResult::<_, TestErr>::Ok(1),
            ForgeResult::Ok(2),
            ForgeResult::Ok(3),
            ForgeResult::Ok(4)
        ),
        ForgeResult::Ok((1, 2, 3, 4))
    );

    assert_eq!(
        zip2(
            ForgeResult::<_, TestErr>::Ok(1),
            ForgeResult::<i32, _>::Err(TestErr::Odd)
        ),
        ForgeResult::Err(TestErr::Odd)
    );
    assert_eq!(
        zip2_with(
            ForgeResult::<_, TestErr>::Ok(3),
            ForgeResult::Ok(4),
            |a, b| a + b
        ),
        ForgeResult::Ok(7)
    );
    assert_eq!(
        zip3(
            ForgeResult::<_, TestErr>::Ok(1),
            ForgeResult::Ok(2),
            ForgeResult::Ok(3)
        ),
        ForgeResult::Ok((1, 2, 3))
    );
    assert_eq!(
        zip4(
            ForgeResult::<_, TestErr>::Ok(1),
            ForgeResult::Ok(2),
            ForgeResult::Ok(3),
            ForgeResult::Ok(4)
        ),
        ForgeResult::Ok((1, 2, 3, 4))
    );

    let fast_fail = traverse([1, 2, 3, 4], |x| {
        if x == 3 {
            ForgeResult::Err(TestErr::Odd)
        } else {
            ForgeResult::Ok(x * 10)
        }
    });
    assert_eq!(fast_fail, ForgeResult::Err(TestErr::Odd));

    let all_errs = traverse_all([1, 2, 3, 4], |x| {
        if x % 2 == 1 {
            ForgeResult::Err(TestErr::Odd)
        } else {
            ForgeResult::Ok(x)
        }
    });
    assert_eq!(all_errs, ForgeResult::Err(vec![TestErr::Odd, TestErr::Odd]));

    let mut bag = ValidationBag::new();
    bag.check(false, TestErr::Negative)
        .check_with(true, || TestErr::Odd)
        .merge_result(ForgeResult::<i32, _>::Err(TestErr::TooBig));
    assert!(bag.has_errors());
    assert_eq!(bag.len(), 2);

    let cloned = bag.clone();
    bag.merge_bag(&cloned);
    assert!(!bag.is_valid());
    assert!(!bag.is_empty());
    assert_eq!(bag.len(), 4);
    assert_eq!(
        bag.errors(),
        &[
            TestErr::Negative,
            TestErr::TooBig,
            TestErr::Negative,
            TestErr::TooBig
        ]
    );
    assert!(bag.build_with(|| 99).is_err());

    let mut clean = ValidationBag::<TestErr>::with_capacity(2);
    assert!(clean.is_valid());
    assert!(clean.is_empty());
    clean.add(TestErr::Negative);
    assert!(!clean.is_empty());
    clean.clear();
    assert!(clean.is_valid());
    assert!(clean.is_empty());
    assert_eq!(clean.build(42), ForgeResult::Ok(42));
}

#[test]
fn problem_details_redacts_unexpected_and_escapes_json() {
    let secret_err = ForgeError::unexpected(
        "db connection failed: password=123",
        Some("SqlException".into()),
    );

    assert_eq!(
        <ForgeError as ForgeErrorInfo>::message(&secret_err),
        "db connection failed: password=123"
    );
    assert_eq!(
        secret_err.to_string(),
        "[UNEXPECTED] db connection failed: password=123"
    );
    assert_eq!(secret_err.title(), "Internal Server Error");

    let mut redacted = to_problem_details(&secret_err, false);
    assert_eq!(redacted.status, 500);
    assert_eq!(redacted.title, "Internal Server Error");
    assert_eq!(redacted.detail, "An unexpected error occurred.");
    assert!(!redacted.extensions.contains_key("exceptionType"));
    let redacted_json = redacted.to_json();
    assert!(!redacted_json.contains("password=123"));
    assert!(redacted_json.starts_with("{\"title\":"));

    redacted.type_uri = Some("https://example.com/err".into());
    redacted.instance = Some("/orders/1".into());
    let full_json = redacted.to_json();
    assert_eq!(
        full_json,
        "{\"type\":\"https://example.com/err\",\"title\":\"Internal Server Error\",\"status\":500,\"detail\":\"An unexpected error occurred.\",\"instance\":\"/orders/1\",\"code\":\"UNEXPECTED\"}"
    );

    let detailed = to_problem_details(&secret_err, true);
    assert_eq!(detailed.detail, "db connection failed: password=123");
    assert_eq!(
        detailed.extensions.get("exceptionType").map(String::as_str),
        Some("SqlException")
    );

    let mut multi = to_problem_details_list(
        &[
            ForgeError::validation("email\n\"raw\"", "bad \"quote\"\\slash"),
            secret_err,
            ForgeError::unauthorized("missing auth"),
        ],
        false,
    )
    .expect("non-empty");
    multi.extensions.insert("traceId".into(), "t1".into());
    assert_eq!(multi.status, 400);
    assert_eq!(multi.code, "VALIDATION_MULTIPLE");
    assert_eq!(multi.errors.len(), 3);
    let json = multi.to_json();
    assert_eq!(
        json,
        "{\"title\":\"One or more validation errors occurred.\",\"status\":400,\"detail\":\"3 errors occurred.\",\"code\":\"VALIDATION_MULTIPLE\",\"traceId\":\"t1\",\"errors\":[{\"code\":\"VALIDATION\",\"message\":\"bad \\\"quote\\\"\\\\slash\"},{\"code\":\"UNEXPECTED\",\"message\":\"An unexpected error occurred.\"},{\"code\":\"UNAUTHORIZED\",\"message\":\"missing auth\"}]}"
    );
    assert!(!json.contains("password=123"));
    assert!(to_problem_details_list(&[], false).is_err());
    assert_eq!(ProblemDetails::escape_json("\x01 "), "\\u0001 ");
}

#[test]
fn telemetry_trace_records_ok_and_error() {
    let mut sink = InMemoryTelemetry::default();

    let ok_res = trace("rust.ok", &mut sink, || ForgeResult::<_, ForgeError>::Ok(7));
    assert!(ok_res.is_ok());

    let ok_res_2 = trace("rust.ok.timed", &mut sink, || {
        std::thread::sleep(std::time::Duration::from_millis(2));
        ForgeResult::<_, ForgeError>::Ok(9)
    });
    assert!(ok_res_2.is_ok());
    assert!(sink.events[1].duration_ms >= 1.0 && sink.events[1].duration_ms < 500.0);

    let err_res = trace("rust.err", &mut sink, || {
        ForgeResult::<i32, _>::Err(ForgeError::not_found("Order", "9", "missing"))
    });
    assert!(err_res.is_err());

    assert_eq!(sink.total_count, 3);
    assert_eq!(sink.error_count, 1);
    assert_eq!(sink.events[0].outcome, Outcome::Ok);
    assert_eq!(sink.events[2].outcome, Outcome::Error);
    assert_eq!(sink.events[2].error_code.as_deref(), Some("NOT_FOUND"));
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
enum BusErr {
    Timeout,
    Nack,
    ParityError,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
enum StageErr {
    ExtractFailed,
    LoadFailed,
}

#[test]
fn contextual_error_four_layer_bringup_preserves_cause_and_order_without_double_wrapping() {
    let write_reg = |fail: bool| -> ForgeResult<u32, BusErr> {
        if fail {
            ForgeResult::Err(BusErr::Timeout)
        } else {
            ForgeResult::Ok(0x1234)
        }
    };

    // Bare BusErr lifts into ContextualError<BusErr>; subsequent with_context appends without nesting.
    let res: ForgeResult<u32, ContextualError<BusErr>> = write_reg(true)
        .with_context_meta(
            "init uart0",
            [
                ErrorMetadata::from(("uart", "uart0")),
                ErrorMetadata::from(("reg", "0x4000C004")),
            ],
        )
        .with_context("bringup console")
        .with_context_meta("boot board", [ErrorMetadata::from(("slot", "0"))]);

    let err = res.try_err().expect("expected contextual error");

    // Exhaustive match on strongly-typed cause:
    let action = match err.cause() {
        BusErr::Timeout => "retry",
        BusErr::Nack => "reset-bus",
        BusErr::ParityError => "abort",
    };
    assert_eq!(action, "retry");
    assert!(err.has_context());
    assert_eq!(err.context_depth(), 3);
    assert!(err.has_cause(&BusErr::Timeout));
    assert!(!err.has_cause(&BusErr::Nack));
    assert_eq!(err.try_find_cause::<BusErr>(), Some(&BusErr::Timeout));

    assert_eq!(
        err.format_context_trail(" -> "),
        "boot board [slot=0] -> bringup console -> init uart0 [uart=uart0, reg=0x4000C004]"
    );
    assert_eq!(
        err.format_chain_debug(),
        "boot board [slot=0]: bringup console: init uart0 [uart=uart0, reg=0x4000C004]: Timeout"
    );

    // Lazy context factory is skipped on Ok:
    let mut called = false;
    let ok = write_reg(false).with_context_lazy(|| {
        called = true;
        "never formatted"
    });
    assert_eq!(ok, ForgeResult::Ok(0x1234));
    assert!(!called);
}

#[test]
fn contextual_error_wrap_cause_preserves_heterogeneous_cause_chain_and_integrations() {
    let err_res: ForgeResult<i32, ContextualError<StageErr>> =
        ForgeResult::<i32, BusErr>::Err(BusErr::ParityError)
            .with_context_meta("read partition", [ErrorMetadata::from(("row", "4821"))])
            .wrap_cause_meta(
                StageErr::ExtractFailed,
                "extract batch",
                [ErrorMetadata::from(("batch", "2026-12-11"))],
            )
            .with_context("run nightly etl");

    let err = err_res.try_err().expect("expected wrapped error");
    assert_eq!(err.cause(), &StageErr::ExtractFailed);
    assert!(err.has_cause(&StageErr::ExtractFailed));
    assert!(err.has_cause(&BusErr::ParityError));
    assert!(!err.has_cause(&BusErr::Timeout));
    assert_eq!(
        err.try_find_cause::<StageErr>(),
        Some(&StageErr::ExtractFailed)
    );
    assert_eq!(err.try_find_cause::<BusErr>(), Some(&BusErr::ParityError));
    assert_eq!(
        err.try_find_root_cause::<BusErr>(),
        Some(&BusErr::ParityError)
    );
    assert_eq!(err.context_depth(), 3);
    assert_eq!(
        err.format_chain_debug(),
        "run nightly etl: extract batch [batch=2026-12-11]: read partition [row=4821]: ExtractFailed (caused by: ParityError)"
    );

    // ProblemDetails redacts context by default and exposes it on opt-in:
    let forge_ctx = ContextualError::with_context_meta(
        ForgeError::unavailable("UartBus", "UART timed out"),
        "init uart0",
        [ErrorMetadata::from(("reg", "0x4000C004"))],
    )
    .wrap("boot board");

    let redacted = to_problem_details_contextual(&forge_ctx, false, false);
    assert_eq!(redacted.status, 503);
    assert_eq!(redacted.code, "UNAVAILABLE");
    assert!(!redacted.extensions.contains_key("context"));

    let opted_in = to_problem_details_contextual(&forge_ctx, false, true);
    assert_eq!(
        opted_in.extensions.get("context").map(String::as_str),
        Some("boot board -> init uart0 [reg=0x4000C004]")
    );

    // Telemetry records low-cardinality root ForgeError code:
    let mut sink = InMemoryTelemetry::default();
    let traced = trace("rust.ctx.err", &mut sink, || {
        ForgeResult::<i32, ContextualError<ForgeError>>::Err(forge_ctx.clone())
    });
    assert!(traced.is_err());
    assert_eq!(sink.events[0].error_code.as_deref(), Some("UNAVAILABLE"));
    assert_ne!(StageErr::ExtractFailed, StageErr::LoadFailed);
}
