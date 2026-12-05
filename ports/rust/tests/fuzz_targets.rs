use railwayforge::{
    ForgeError, ForgeErrorInfo, ForgeResult, InMemoryTelemetry, Outcome, ProblemDetails,
    RailwayExt, ValidationBag, collect, combine4, partition, to_problem_details,
    to_problem_details_list, trace, traverse, traverse_all, zip4,
};

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
enum FuzzErr {
    E0,
    E1,
    E2,
    E3,
}

impl FuzzErr {
    const fn from_byte(b: u8) -> Self {
        match b & 3 {
            0 => Self::E0,
            1 => Self::E1,
            2 => Self::E2,
            _ => Self::E3,
        }
    }
}

impl ForgeErrorInfo for FuzzErr {
    fn code(&self) -> &str {
        match self {
            Self::E0 => "E0",
            Self::E1 => "E1",
            Self::E2 => "E2",
            Self::E3 => "E3",
        }
    }

    fn message(&self) -> &str {
        "fuzz error"
    }
}

struct XorShift64(u64);

impl XorShift64 {
    fn next_u64(&mut self) -> u64 {
        let mut x = self.0;
        x ^= x << 13;
        x ^= x >> 7;
        x ^= x << 17;
        self.0 = x;
        x
    }

    fn next_u8(&mut self) -> u8 {
        (self.next_u64() & 0xFF) as u8
    }

    fn fill_bytes(&mut self, buf: &mut Vec<u8>, len: usize) {
        buf.clear();
        buf.reserve(len);
        for _ in 0..len {
            buf.push(self.next_u8());
        }
    }

    fn next_adversarial_string(&mut self, max_len: usize) -> String {
        let len = (self.next_u64() as usize) % (max_len + 1);
        let mut s = String::with_capacity(len);
        for _ in 0..len {
            let pick = self.next_u8();
            let ch = match pick % 16 {
                0 => '"',
                1 => '\\',
                2 => '\n',
                3 => '\r',
                4 => '\t',
                5 => '\x08',
                6 => '\x0C',
                7 => char::from(self.next_u8() % 0x20),
                8 => '{',
                9 => '}',
                10 => '[',
                11 => ']',
                12 => '🚀',
                13 => 'é',
                _ => char::from(b'a' + (pick % 26)),
            };
            s.push(ch);
        }
        s
    }
}

fn check_no_unescaped_controls(json: &str) {
    assert!(json.starts_with('{') && json.ends_with('}'));
    let mut in_string = false;
    let mut escaped = false;
    for ch in json.chars() {
        if escaped {
            escaped = false;
            continue;
        }
        if in_string {
            match ch {
                '\\' => escaped = true,
                '"' => in_string = false,
                c if (c as u32) < 0x20 => {
                    panic!(
                        "Unescaped control char U+{:04X} inside JSON: {json}",
                        c as u32
                    );
                }
                _ => {}
            }
        } else if ch == '"' {
            in_string = true;
        }
    }
    assert!(!in_string, "Unterminated JSON string: {json}");
}

#[test]
fn fuzz_byte_stream_pipelines_25000_iterations() {
    let mut rng = XorShift64(0xCAFE_BABE_DEAD_BEEF);
    let mut stream = Vec::new();

    for iter in 0..25_000_usize {
        let len = 1 + (rng.next_u64() as usize) % 48;
        rng.fill_bytes(&mut stream, len);

        let mut res = if stream[0].is_multiple_of(2) {
            ForgeResult::Ok(i32::from(stream[0]) - 128)
        } else {
            ForgeResult::Err(FuzzErr::from_byte(stream[0]))
        };

        let mut bag = ValidationBag::new();
        let mut results = Vec::with_capacity(stream.len());

        for &b in &stream {
            let err = FuzzErr::from_byte(b);
            match b % 9 {
                0 => res = res.map(|x| x.wrapping_add(i32::from(b))),
                1 => {
                    res = res.map_error(|e| FuzzErr::from_byte((e as u8).wrapping_add(b)));
                }
                2 => {
                    res = res.bind(|x| {
                        if (x.wrapping_add(i32::from(b))) & 1 == 0 {
                            ForgeResult::Ok(x ^ i32::from(b))
                        } else {
                            ForgeResult::Err(err)
                        }
                    });
                }
                3 => {
                    res = res.ensure(|x| (x & 7) != i32::from(b & 7), |_| err);
                }
                4 => {
                    res = res.or_else_res(|e| {
                        if b.is_multiple_of(2) {
                            ForgeResult::Ok(i32::from(b))
                        } else {
                            ForgeResult::Err(e)
                        }
                    });
                }
                5 => res = res.tap(|_| {}).tap_error(|_| {}),
                6 => {
                    bag.check(b.is_multiple_of(2), err);
                }
                7 => {
                    bag.merge_result(res);
                }
                _ => {
                    let u = res.discard_value();
                    assert_eq!(res.is_ok(), u.is_ok());
                    assert_ne!(u.is_ok(), u.is_err());
                }
            }
            assert_ne!(
                res.is_ok(),
                res.is_err(),
                "disjointness broken at iter {iter}"
            );
            results.push(res);
        }

        let part = partition(results.iter().copied());
        assert_eq!(part.values.len() + part.errors.len(), results.len());
        let col = collect(results.clone());
        assert_eq!(part.errors.is_empty(), col.is_ok());

        if results.len() >= 4 {
            let c4 = combine4(results[0], results[1], results[2], results[3]);
            let z4 = zip4(results[0], results[1], results[2], results[3]);
            assert_eq!(c4.is_ok(), z4.is_ok());
        }

        let fast = traverse(stream.iter().copied(), |x| {
            if x % 5 == 0 {
                ForgeResult::Err(FuzzErr::from_byte(x))
            } else {
                ForgeResult::Ok(i32::from(x))
            }
        });
        let all = traverse_all(stream.iter().copied(), |x| {
            if x % 5 == 0 {
                ForgeResult::Err(FuzzErr::from_byte(x))
            } else {
                ForgeResult::Ok(i32::from(x))
            }
        });
        assert_eq!(fast.is_ok(), all.is_ok());
        let expected_err = bag.has_errors();
        assert_eq!(expected_err, bag.build("ok").is_err());

        let recovered: i32 = res.recover_res(|_| 777);
        if res.is_err() {
            assert_eq!(recovered, 777);
        }
    }
}

#[test]
fn fuzz_problem_details_and_json_escaping_25000_iterations() {
    let mut rng = XorShift64(0x1234_5678_9ABC_DEF0);

    for _ in 0..25_000 {
        let kind = rng.next_u8() % 7;
        let field = rng.next_adversarial_string(16);
        let msg = rng.next_adversarial_string(32);
        let secret = format!("INTERNAL_SECRET_9911_{msg}");

        let err = match kind {
            0 => ForgeError::validation(field.clone(), msg.clone()),
            1 => ForgeError::not_found(field.clone(), "id", msg.clone()),
            2 => ForgeError::conflict(field.clone(), msg.clone()),
            3 => ForgeError::unauthorized(msg.clone()),
            4 => ForgeError::forbidden(field.clone(), msg.clone()),
            5 => ForgeError::unavailable(field.clone(), msg.clone()),
            _ => ForgeError::unexpected(secret.clone(), Some("PanicError".into())),
        };

        let pd_redacted = to_problem_details(&err, false);
        let json_redacted = pd_redacted.to_json();
        check_no_unescaped_controls(&json_redacted);
        if err.is_unexpected() {
            assert!(!json_redacted.contains("INTERNAL_SECRET_9911_"));
            assert!(!pd_redacted.extensions.contains_key("exceptionType"));
        }

        let pd_detailed = to_problem_details(&err, true);
        let json_detailed = pd_detailed.to_json();
        check_no_unescaped_controls(&json_detailed);

        let multi = [
            ForgeError::validation(field, msg),
            ForgeError::unexpected(secret, Some("SqlFault".into())),
        ];
        let multi_pd = to_problem_details_list(&multi, false).expect("non-empty");
        let multi_json = multi_pd.to_json();
        check_no_unescaped_controls(&multi_json);
        assert!(!multi_json.contains("INTERNAL_SECRET_9911_"));
    }

    assert_eq!(
        ProblemDetails::escape_json("\0\x1f\"\\"),
        "\\u0000\\u001F\\\"\\\\"
    );
}

#[test]
fn fuzz_telemetry_trace_5000_iterations() {
    let mut rng = XorShift64(0x0F1E_2D3C_4B5A_6978);
    let mut sink = InMemoryTelemetry::default();

    for i in 0..5_000_u64 {
        let op = rng.next_adversarial_string(24);
        let is_ok = rng.next_u8().is_multiple_of(2);
        let err = FuzzErr::from_byte(rng.next_u8());
        let r = trace(&op, &mut sink, || {
            if is_ok {
                ForgeResult::Ok(i)
            } else {
                ForgeResult::Err(err)
            }
        });
        assert_eq!(r.is_ok(), is_ok);
        let last = sink.events.last().expect("event recorded");
        assert_eq!(
            last.outcome,
            if is_ok { Outcome::Ok } else { Outcome::Error }
        );
    }
    assert_eq!(sink.total_count, 5_000);
}
