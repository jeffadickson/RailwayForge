#![no_main]

use libfuzzer_sys::fuzz_target;
use railwayforge::{
    ForgeError, ForgeResult, ValidationBag, collect, partition, to_problem_details,
    to_problem_details_list,
};

fuzz_target!(|data: &[u8]| {
    if data.is_empty() {
        return;
    }

    let mut res = if data[0].is_multiple_of(2) {
        ForgeResult::Ok(i32::from(data[0]))
    } else {
        ForgeResult::Err(data[0] & 3)
    };

    let mut bag = ValidationBag::new();
    let mut results = Vec::with_capacity(data.len());
    for &b in data {
        match b % 6 {
            0 => res = res.map(|x| x.wrapping_add(i32::from(b))),
            1 => res = res.map_error(|e| e.wrapping_add(b) & 3),
            2 => {
                res = res.bind(|x| {
                    if b.is_multiple_of(2) {
                        ForgeResult::Ok(x ^ i32::from(b))
                    } else {
                        ForgeResult::Err(b & 3)
                    }
                });
            }
            3 => res = res.ensure(|x| (x & 7) != i32::from(b & 7), |_| b & 3),
            4 => {
                bag.check(b.is_multiple_of(2), b & 3);
            }
            _ => {
                bag.merge_result(res);
            }
        }
        assert_ne!(res.is_ok(), res.is_err());
        results.push(res);
    }

    let part = partition(results.iter().copied());
    assert_eq!(part.values.len() + part.errors.len(), results.len());
    assert_eq!(part.errors.is_empty(), collect(results).is_ok());
    assert_eq!(bag.has_errors(), bag.build(()).is_err());

    let text = String::from_utf8_lossy(data).into_owned();
    let errs = [
        ForgeError::validation(text.clone(), text.clone()),
        ForgeError::unexpected(format!("SECRET_{text}"), Some("Fault".into())),
    ];
    let single_json = to_problem_details(&errs[1], false).to_json();
    assert!(!single_json.contains("SECRET_"));
    if let Ok(multi) = to_problem_details_list(&errs, false) {
        assert!(!multi.to_json().contains("SECRET_"));
    }
});
