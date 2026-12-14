# CMakeList.txt : CMake project for project, include source files and define
# project specific logic here.
#

# List files to be included in this program.
add_executable(project "project.cpp")

set_property(TARGET project PROPERTY CXX_STANDARD 20)
