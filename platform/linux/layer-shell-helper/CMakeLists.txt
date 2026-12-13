cmake_minimum_required(VERSION 3.16)
project(hitokoto-layer-helper C)

set(CMAKE_C_STANDARD 11)
set(CMAKE_C_STANDARD_REQUIRED ON)

find_package(PkgConfig REQUIRED)
pkg_check_modules(WAYLAND REQUIRED IMPORTED_TARGET wayland-client)
pkg_check_modules(CAIRO REQUIRED IMPORTED_TARGET cairo)
pkg_check_modules(PANGO REQUIRED IMPORTED_TARGET pangocairo)
find_program(WAYLAND_SCANNER NAMES wayland-scanner REQUIRED)

set(PROTOCOL_XML "${CMAKE_CURRENT_SOURCE_DIR}/wlr-layer-shell-unstable-v1.xml")
set(PROTOCOL_C "${CMAKE_CURRENT_BINARY_DIR}/wlr-layer-shell-unstable-v1-protocol.c")
set(PROTOCOL_H "${CMAKE_CURRENT_BINARY_DIR}/wlr-layer-shell-unstable-v1-client-protocol.h")

add_custom_command(
    OUTPUT "${PROTOCOL_C}"
    COMMAND "${WAYLAND_SCANNER}" private-code "${PROTOCOL_XML}" "${PROTOCOL_C}"
    DEPENDS "${PROTOCOL_XML}"
    COMMENT "Generating wlr-layer-shell protocol code")

add_custom_command(
    OUTPUT "${PROTOCOL_H}"
    COMMAND "${WAYLAND_SCANNER}" client-header "${PROTOCOL_XML}" "${PROTOCOL_H}"
    DEPENDS "${PROTOCOL_XML}"
    COMMENT "Generating wlr-layer-shell client header")

add_executable(hitokoto-layer-helper main.c "${PROTOCOL_C}" "${PROTOCOL_H}")
target_include_directories(hitokoto-layer-helper PRIVATE "${CMAKE_CURRENT_BINARY_DIR}")
target_link_libraries(hitokoto-layer-helper PRIVATE
    PkgConfig::WAYLAND
    PkgConfig::CAIRO
    PkgConfig::PANGO)
target_compile_options(hitokoto-layer-helper PRIVATE -Wall -Wextra)

install(TARGETS hitokoto-layer-helper RUNTIME DESTINATION bin)
