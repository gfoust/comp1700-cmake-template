# Comp 1700 CMake Project Template

A Visual Studio project template for single-file C++ console programs built with CMake. It differs
from Visual Studio's built-in "CMake Project" template in three ways:

- **One source file.** Creating a project named `Foo` gives a folder `Foo`, a source file `Foo.cpp`,
  and a CMake target `Foo`. There is no header file.
- **Runs in the solution folder.** The debugger's working directory is the folder VS opens (the
  solution folder, which in the flat layout is also the project folder), so relative file paths
  (e.g. `ifstream("data.txt")`) are resolved from there.
- **Opens ready to edit.** After creating the project, VS opens the folder with the `.cpp` file in
  the editor, and skips the CMake overview page.

The template has two layouts, chosen by the "Place solution and project in the same directory"
checkbox:

- **Flat** (checked): one folder, named after the project, holding `CMakeLists.txt`,
  `CMakePresets.json` and `Foo.cpp`.
- **Nested** (unchecked): VS also asks for a solution name. The solution folder holds a top-level
  `CMakeLists.txt` and `CMakePresets.json`, and the project is a subfolder `Foo` with its own
  `CMakeLists.txt` and `Foo.cpp`. The program still runs in the solution folder, not the project
  subfolder.

The template is distributed as a VSIX extension (`Comp1700CMake.vsix`) that students install by
double-clicking it.

## Folder layout

```
cmake-flat/                Example project in the flat layout, as the template generates it
cmake-nested/              Example project in the nested layout, as the template generates it
vstemplate/
  build.ps1                Builds the VSIX
  Wizard.cs                Template wizard (creates the files and opens the folder)
  extension.vsixmanifest   VSIX metadata: name, version, supported VS versions
  Comp1700Wizard.snk       Strong-name key for the wizard DLL -- keep this file
  template/                The files a new project is made from
    Comp1700CMake.vstemplate
    CMakeLists.txt
    CMakePresets.json
    main.cpp
    launch.vs.json
    CMake Overview         Empty marker file (see "How it works")
    nested/                Files used only by the nested layout
      CMakeLists.txt         Top-level CMakeLists.txt for the solution folder
      ProjectCMakeLists.txt  CMakeLists.txt for the project subfolder
      launch.vs.json
  out/                     Build output (safe to delete)
    Comp1700CMake.vsix     The installer to distribute
```

## Building the installer

Requirements: Visual Studio 18 with the C++ workload. The VS extension development workload is
*not* needed.

1. Open **Developer PowerShell for VS** (Start menu, or **Tools > Command Line** in VS). The script
   needs `csc.exe`, `sn.exe` and the `VSINSTALLDIR` variable that this shell provides.
2. Run:

   ```powershell
   .\vstemplate\build.ps1
   ```

   If PowerShell refuses to run scripts, use
   `powershell -ExecutionPolicy Bypass -File .\vstemplate\build.ps1`.

3. The result is `vstemplate\out\Comp1700CMake.vsix`.

The script compiles `Wizard.cs`, zips `template\` into a project template, and packages both
into the VSIX along with the `manifest.json` and `catalog.json` files the VSIX installer requires.

## Installing and uninstalling

- **Install:** close Visual Studio, then double-click `Comp1700CMake.vsix`. The template appears in
  **Create a new project** as "Comp 1700 CMake Project".
- **Uninstall:** in VS, **Extensions > Manage Extensions > Installed**, select "Comp 1700 CMake
  Project", **Uninstall**, then close VS. Or from a Developer Command Prompt:
  `VSIXInstaller.exe /uninstall:Comp1700.CMakeProjectTemplate`

Projects already created from the template are ordinary folders and are unaffected by uninstalling.

## Making changes

### Changing what new projects contain

Edit the files in `vstemplate/template/`. Wherever the project name should appear, write
`$safeprojectname$`. Visual Studio's other template parameters (`$projectname$`, `$year$`,
`$username$`, etc.) work too.

To add, remove or rename a file, edit the `<WizardData>` section of
`Comp1700CMake.vstemplate`:

```xml
<File Source="main.cpp" Target="$safeprojectname$.cpp" Replace="true" OpenInEditor="true" />
```

- `Source` is the file's name in `template/`.
- `Target` is its path in the new project (may include folders, e.g. `.vs\launch.vs.json`). It
  defaults to `Source`, and template parameters in it are replaced.
- `Replace="true"` replaces template parameters in the file's contents. Leave it off for files
  that don't need it.
- `OpenInEditor="true"` opens the file in the editor after the project is created.
- `Layout="flat"` or `Layout="nested"` limits the file to one layout. Files without it are used in
  both.

The `cmake-flat/` and `cmake-nested/` folders are separate copies for reference and are not used
by the build. If you change the template, update them to match (or regenerate them by creating a
new project from the template in each layout).

### Releasing an update

1. Increase `Version` on the `<Identity>` element in `vstemplate/extension.vsixmanifest`
   (e.g. `1.0.0` to `1.0.1`). Without this, the installer reports that the extension is already
   installed instead of updating it.
2. Rebuild and distribute the new `Comp1700CMake.vsix`. Installing it replaces the old version.

### Supporting other Visual Studio versions

The wizard is compiled against Visual Studio 18's `Microsoft.VisualStudio.Interop.dll`, and
`extension.vsixmanifest` limits installation to version 18. Supporting another version (e.g.
VS 2022, version 17) means building with that version's Developer PowerShell (so the wizard links
against its interop assembly) and adjusting the version ranges in `extension.vsixmanifest` and
`build.ps1`, probably producing a separate VSIX per version.

## How it works

Visual Studio can't create a CMake project from an ordinary template: a template's project file
must be one VS has a project system for (`.vcxproj`, `.csproj`, ...), and CMake projects are just
folders. The built-in CMake template gets around this with a compiled wizard, and so does this one.

The template follows the built-in one's pattern. Its `<Project>` element is
`<Project File="CustomWizard" IgnoreProjectParameter="VCWizard" />`, which tells VS to skip
creating the project when the wizard sets the template parameter `VCWizard` to `True`. When you
click **Create**, VS loads `Comp1700Wizard.dll` and calls:

1. `RunStarted`, which reads the file list from `<WizardData>` and sets `VCWizard` to `True`.
2. `RunFinished`, which copies the files into the new folder (replacing template parameters),
   runs **File > Open > Folder** on it, and then opens the files marked `OpenInEditor`.

`RunStarted` also picks the layout. VS supplies a solution name only when "Place solution and
project in the same directory" is unchecked. Without one, the wizard uses the flat layout and
writes the files to the project directory. With one, it uses the nested layout and writes them to
the solution directory, with the project's files in a subfolder. Either way, the folder VS opens is
the one the files were written to.

The empty `.vs\CMake Overview` file is one VS writes the first time it opens a CMake folder;
creating it in advance stops VS from opening its CMake overview page over the `.cpp` file. This is
undocumented behavior, observed in VS 18.

Because VS's project creation completes normally, the template appears in the new-project
dialog's "Recent project templates" list. (An earlier version cancelled VS's project creation
instead, which kept it out of that list.)

If something goes wrong in `RunFinished`, the wizard shows a message box with the error.

## Things to watch out for

- **Keep `Comp1700Wizard.snk`.** The template refers to the wizard DLL by its strong name, which
  includes a token derived from this key. If the key is lost, `build.ps1` generates a new one and
  the build still works, but treat it as a new release: bump the version and have everyone
  reinstall.
- **"File in use" errors when building** usually mean an Explorer window or the VSIX installer
  has `vstemplate\out` open. Close it and rebuild.
- **If installation fails,** the installer writes a log named `dd_VSIXInstaller_*.log` in
  `%TEMP%`. The installer's "not a valid VSIX package" error is generic; it appeared during
  development both for a malformed zip and for missing `manifest.json`/`catalog.json`.
