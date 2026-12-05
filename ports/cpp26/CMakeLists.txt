cmake_minimum_required(VERSION 3.25)
project(railwayforge_cpp26 VERSION 1.1.0 LANGUAGES CXX)

add_library(railwayforge INTERFACE)
add_library(railwayforge::railwayforge ALIAS railwayforge)

target_include_directories(railwayforge INTERFACE
    $<BUILD_INTERFACE:${CMAKE_CURRENT_SOURCE_DIR}/include>
    $<INSTALL_INTERFACE:include>
)
target_compile_features(railwayforge INTERFACE cxx_std_26)

function(railwayforge_configure_target target_name)
    target_link_libraries(${target_name} PRIVATE railwayforge::railwayforge)
    if(MSVC AND NOT CMAKE_CXX_COMPILER_ID MATCHES "Clang")
        target_compile_options(${target_name} PRIVATE /std:c++latest /W4 /WX /permissive-)
    else()
        target_compile_options(${target_name} PRIVATE -std=c++26 -Wall -Wextra -Wpedantic -Werror)
    endif()
endfunction()

option(RAILWAYFORGE_BUILD_TESTS "Build the C++26 test suite" ON)
option(RAILWAYFORGE_BUILD_EXAMPLES "Build the C++26 examples" ON)

if(RAILWAYFORGE_BUILD_TESTS)
    enable_testing()
    add_executable(railwayforge_cpp26_tests tests/railwayforge_tests.cpp)
    railwayforge_configure_target(railwayforge_cpp26_tests)
    add_test(NAME railwayforge_cpp26_suite COMMAND railwayforge_cpp26_tests)
endif()

if(RAILWAYFORGE_BUILD_EXAMPLES)
    foreach(example_name IN ITEMS order_pipeline validation_and_batch problem_details_and_telemetry)
        set(target_name "railwayforge_example_${example_name}")
        add_executable(${target_name} "examples/${example_name}.cpp")
        railwayforge_configure_target(${target_name})
        if(RAILWAYFORGE_BUILD_TESTS)
            add_test(NAME ${target_name} COMMAND ${target_name})
        endif()
    endforeach()
endif()
