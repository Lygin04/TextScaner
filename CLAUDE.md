# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

**TextScaner** — a C# console application targeting .NET 10.0. The project is in its initial state; `Program.cs` currently contains only the default "Hello, World!" placeholder.

## Commands

```powershell
# Build
dotnet build

# Run
dotnet run

# Build release
dotnet build -c Release

# Run tests (if a test project is added)
dotnet test
```

## Tech stack

- **Language**: C# with nullable reference types enabled and implicit usings
- **Runtime**: .NET 10.0
- **IDE**: JetBrains Rider (`.idea/` config present)
- **Output type**: Console executable (`Exe`)