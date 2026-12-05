use railwayforge::{
    ForgeError, ForgeResult, ValidationBag, collect, combine3, partition, traverse, traverse_all,
    zip3_with,
};

#[derive(Debug)]
struct Signup<'a> {
    email: &'a str,
    age: u8,
}

fn main() {
    println!("=== Rust ValidationBag & Batch Aggregation Example ===");

    let mut bag = ValidationBag::new();
    let email = "invalid-email";
    let age = 15_u8;
    let terms: ForgeResult<(), ForgeError> =
        ForgeResult::Err(ForgeError::conflict("tos", "Must accept current Terms."));

    bag.check(
        email.contains('@'),
        ForgeError::validation("email", "Valid email is required."),
    )
    .check(
        age >= 18,
        ForgeError::validation("age", "Must be 18 or older."),
    )
    .merge_result(terms);

    let built = bag.build_with(|| Signup { email, age });
    match built {
        ForgeResult::Ok(user) => println!("  Accepted user {} ({})", user.email, user.age),
        ForgeResult::Err(errors) => {
            println!("  Rejected with {} errors:", errors.len());
            for err in &errors {
                println!("    - [{}] {}", err.code(), err.message());
            }
        }
    }

    let combined = combine3(
        ForgeResult::<i32, _>::Ok(1),
        ForgeResult::<i32, _>::Err(ForgeError::not_found("Sku", "RF-9", "Missing SKU")),
        ForgeResult::<i32, _>::Err(ForgeError::unavailable("Redis", "Cache unreachable")),
    );
    println!(
        "  combine3 error count: {}",
        combined.try_err().map_or(0, Vec::len)
    );

    let zipped = zip3_with(
        ForgeResult::<_, ForgeError>::Ok(10),
        ForgeResult::Ok(20),
        ForgeResult::Ok(30),
        |a, b, c| a + b + c,
    );
    println!("  zip3_with sum: {:?}", zipped.try_ok());

    let inputs = [10, -2, 30, -5];
    let fast = traverse(inputs, |n| {
        if n > 0 {
            ForgeResult::Ok(n * 2)
        } else {
            ForgeResult::Err(ForgeError::validation("n", format!("Bad value {n}")))
        }
    });
    let all = traverse_all(inputs, |n| {
        if n > 0 {
            ForgeResult::Ok(n * 2)
        } else {
            ForgeResult::Err(ForgeError::validation("n", format!("Bad value {n}")))
        }
    });
    println!(
        "  traverse failed fast with '{}', traverse_all accumulated {} errors",
        fast.try_err().expect("err").code(),
        all.try_err().expect("errs").len()
    );

    let batch = [
        ForgeResult::Ok(1),
        ForgeResult::Err(ForgeError::unauthorized("Missing bearer token")),
        ForgeResult::Ok(2),
    ];
    let part = partition(batch.iter().cloned());
    let collected = collect(batch);
    println!(
        "  partition -> values={}, errors={}, collect is_err={}",
        part.values.len(),
        part.errors.len(),
        collected.is_err()
    );
}
