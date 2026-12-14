# CMakeList.txt : CMake project for $safeprojectname$, include source files and define
# project specific logic here.
#
cmake_minimum_required (VERSION 3.10)

# Enable Hot Reload for MSVC compilers if supported.
if (POLICY CMP0141)
  cmake_policy(SET CMP0141 NEW)
  set(CMAKE_MSVC_DEBUG_INFORMATION_FORMAT "$<IF:$<AND:$<C_COMPILER_ID:MSVC>,$<CXX_COMPILER_ID:MSVC>>,$<$<CONFIG:Debug,RelWithDebInfo>:EditAndContinue>,$<$<CONFIG:Debug,RelWithDebInfo>:ProgramDatabase>>")
endif()

project("$safeprojectname$")

# List files to be included in this program.
add_executable($safeprojectname$ "$safeprojectname$.cpp")

set_property(TARGET $safeprojectname$ PROPERTY CXX_STANDARD 20)
