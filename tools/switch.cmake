# The Switch for CMake, with the devkitA64, libnx and Mesa of NativeAOT_libnx.
# The flags are those of its package.ps1. Pass -DDEVKITPRO=<directory>.
set(CMAKE_SYSTEM_NAME Generic)
set(CMAKE_SYSTEM_PROCESSOR aarch64)
set(NINTENDO_SWITCH TRUE)
list(APPEND CMAKE_TRY_COMPILE_PLATFORM_VARIABLES DEVKITPRO)

set(_gcc "${DEVKITPRO}/devkitA64/bin/aarch64-none-elf-")
set(CMAKE_C_COMPILER "${_gcc}gcc")
set(CMAKE_CXX_COMPILER "${_gcc}g++")
set(CMAKE_ASM_COMPILER "${_gcc}gcc")
set(CMAKE_AR "${_gcc}gcc-ar" CACHE FILEPATH "")
set(CMAKE_RANLIB "${_gcc}gcc-ranlib" CACHE FILEPATH "")

set(_portlibs "${DEVKITPRO}/portlibs/switch")
set(_flags "-march=armv8-a+crc+crypto -mtune=cortex-a57 -mtp=soft -ftls-model=local-exec -fPIE")
string(APPEND _flags " -ffunction-sections -fdata-sections -D__SWITCH__ -DEGL_NO_X11")
string(APPEND _flags " -isystem ${DEVKITPRO}/libnx/include -isystem ${_portlibs}/include")
set(CMAKE_C_FLAGS_INIT "${_flags}")
set(CMAKE_CXX_FLAGS_INIT "${_flags}")
set(CMAKE_EXE_LINKER_FLAGS_INIT "-specs=${DEVKITPRO}/libnx/switch.specs -L${DEVKITPRO}/libnx/lib -L${_portlibs}/lib")
set(CMAKE_C_STANDARD_LIBRARIES "-lnx -lm" CACHE STRING "")

set(CMAKE_FIND_ROOT_PATH "${_portlibs}" "${DEVKITPRO}/libnx")
set(CMAKE_FIND_ROOT_PATH_MODE_PROGRAM NEVER)
set(CMAKE_FIND_ROOT_PATH_MODE_LIBRARY ONLY)
set(CMAKE_FIND_ROOT_PATH_MODE_INCLUDE ONLY)
set(CMAKE_FIND_ROOT_PATH_MODE_PACKAGE ONLY)
set(BUILD_SHARED_LIBS OFF CACHE BOOL "")
