# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

SherlockHolmes is a WPF (.NET 8.0) file comparison tool designed to detect differences between verified test files and newly generated test output files. The application uses multiple comparison methods (text-based DiffPlex, binary, and length comparison) to identify discrepancies and allows selective file updates with change tracking.

## Build and Development Commands

### Building the Project
```bash
dotnet build SherlockHolmes.sln --configuration Debug --arch x64
dotnet build SherlockHolmes.sln --configuration Release --arch x64
```

### Running the Application
```bash
dotnet run --project SherlockHolmes.csproj
```

The application is configured to run as x64-only (PlatformTarget=x64).

## Configuration

The application requires two paths configured in `App.config`:
- **VerifiedPath**: Location of verified reference files (e.g., `d:\Bridge\Documentation\Examples`)
- **OriginallyGeneratedPath**: Location of generated output directories (e.g., `d:\out\veri`)

The application automatically selects the most recently modified directory from `OriginallyGeneratedPath` for comparison.

## Architecture

### Core Data Flow

1. **PrepareData** (`Sources/PrepareData.cs`): Scans directories to pair files between verified and generated locations
   - Reads `veri-all.inp` from verified path to determine which test directories to process
   - Filters for DCE (Design Code Examples) tagged directories using `info.txt` files
   - Uses parallel processing to scan for `.lst`, `.xml`, `.csv`, `.tcl` files
   - Creates `PairedFileInfo` objects by matching files based on computed comparison paths

2. **PairedFileInfo** (`Sources/PairedFileInfo.cs`): Represents a pair of files (verified vs generated)
   - Lazy-loads comparison results and caches them in `_areDifferent`
   - Implements three comparison modes:
     - Text diff using DiffPlex (always active)
     - Binary byte-by-byte comparison (toggleable via `UseBinaryComparison`)
     - Length comparison (toggleable via `UseLengthComparison`)
   - Generates HTML diff reports using DiffPlex InlineDiffBuilder
   - Handles special file copying logic for `.lst` (copies associated `.html`) and `.tcl` files

3. **MainViewModel** (`Sources/MainViewModel.cs`): WPF MVVM ViewModel
   - Manages filtering by file extension (TCL, XML, LST, CSV) using bit flags
   - Implements "Show Only Different Files" and "Show Full Path" toggles
   - Provides commands:
     - `CompareFilesCommand`: Opens HTML diff in browser
     - `CopyFilesCommand`: Copies selected files from generated to verified locations and updates `info.txt`
   - Invalidates comparison cache when comparison settings change to force re-evaluation

### Key Components

- **VisibilitySettingsByFileExtension** (`Sources/VisibilityByFileExtension.cs`): Flags enum for file type filtering
- **RelayCommand** (`Sources/RelayCommand.cs`): ICommand implementation for WPF commands
- **FilePathConverter** (`Sources/FilePathConverter.cs`): Multi-value converter for display name/full path switching
- **HelperFileOperation** (`Sources/HelperFileOperation.cs`): Parses and modifies structured `info.txt` files with blocks (Info, Description, Tags, History)
- **Helper** (`Sources/Helper.cs`): Maps Windows usernames to short codes for change tracking

### File Pairing Logic

The application compares files by constructing a "comparison path" for each file:
- For verified files: removes `\verified` and the base path, then transforms `.tcl` to `_compare.tcl`
- For generated files: removes the base generated path
- Files with matching comparison paths (case-insensitive) are paired together

Special handling:
- Files containing `_exp-test-dbopened.tcl` are mapped to `_compare.tcl`
- Excludes files in `verified\Reports` directories

### Change Tracking

When files are copied via `CopyFilesCommand`:
1. Selected files are copied from generated to verified locations
2. Associated files are copied (e.g., `.html` for `.lst` files)
3. For `.tcl` files, both `_exp-test-dbopened.tcl` and `_exp-test-dbnew.tcl` variants are synchronized
4. A timestamped entry is added to `info.txt` in each file's directory with format: `[YYYY-MM-DD, Author] Description`

## Important Implementation Details

- **Nullable reference types** are enabled
- **Implicit usings** are disabled - all namespaces must be explicitly declared
- The project uses **net8.0-windows** with WPF enabled
- **LangVersion 12** (C# 12) is configured
- Directory build props/targets are disabled (`ImportDirectoryBuildProps="false"`)

## Dependencies

- **DiffPlex 1.7.2**: Text-based line-by-line diffing and HTML diff generation
- **System.Configuration.ConfigurationManager 8.0.0**: Reading App.config settings
