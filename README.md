# WDBX Editor

[Latest Download](https://github.com/rektbyfaith/WDBX-Editor--WoW-Modding/releases/download/Release/WDBXEditor.zip) · [My Discord](https://discord.gg/EzKJjtv)

WDBX Editor is a definition-driven editor for World of Warcraft data files with full read/write support across releases for DBC, DB2, WDB, ADB, and DBCache. Definitions describe column layouts to ensure reliable parsing across game versions.

## Features
- Full support for release versions of DBC, DB2, WDB, ADB, and DBCache
- Open multiple files simultaneously; set as default file association
- Open from MPQ archives and CASC directories
- Save single file or all to folder
- CRUD operations, go-to, copy/paste row, undo/redo
- Hide/show/sort columns; hide empty columns
- Powerful column filters (boolean-style)
- Hex editing for numeric columns
- Export: SQL (DB/table or file), CSV, JSON, MPQ; Import: SQL, CSV
- Excel-style Find & Replace
- Tools: Definition Editor, WotLK Item Import, Legion Parser
- Quality-of-life: recent files, single-instance with handoff, drag-and-drop

## Requirements
- Microsoft .NET Framework 4.6.1

## Quick Start
1. Download the latest build and extract.
2. Launch `WDBXEditor.exe`.
3. Load a definition set when prompted (definitions are in `WDBXEditor/Definitions`).
4. Open a file directly, or from MPQ/CASC, edit, then save/export.

## Build
- Open `WDBXEditor.sln` in Visual Studio (or `msbuild`)
- Restore packages (NuGet)
- Build `Release` configuration

## Run on Linux (Wine)
See `Run on Linux.md` for step-by-step instructions (Wine + winetricks `dotnet461`).

## Help & Docs
- In-app help: `Help/Help.chm` and HTML pages in `Help/`
- Command line usage: `Help/CommandLine.htm`

## Changes
See `CHANGES.md` for a detailed changelog (e.g., WDC1/WDC2 support, definition updates, performance and saving fixes).

## Community & Credits
- Discussion: WoWDev Discord
- Thanks to Ladislav Zezula for StormLib and contributors to the WoWDev wiki.
