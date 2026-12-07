# WpfControlLibrary202506

A personal Revit add-in library of drawing, layout, and modeling tools, with a reusable modeless WPF + MVVM template. One project builds for **Revit 2022, 2024, 2025, 2026, and 2027**.

Bộ add-in Revit cá nhân (công cụ bản vẽ, layout và mô hình) cho Revit 2022–2027, kèm template WPF + MVVM.

The ribbon tab is `qmtran_ARC`.

## Tools

Panels on the ribbon:

- **ARC drawing**
  - **Change Annotation** — change framing tag types to follow the framing family, and mark framing-tag issues with revision clouds.
- **Layout Drawing**
  - **Match Grids** — copy grid display (and optionally level/grid dimensions) from one view to other selected views.
  - **Rename Views** — find/replace text in selected view names, with an optional suffix.
- **Modeling**
  - **Change Top & Bot Walls** — set wall top and bottom constraints and offsets to follow selected floors, with workset and profile options.
  - **Model In-Place Convert To Family** — convert a model in-place element to a Revit family (name, category, and material).
  - **Modify Location Point** — adjust the location point of selected model in-place elements.
  - **Test Codes** — a test command currently used to create 20 mm formwork.

The repository also includes supporting code that is not all shown as its own ribbon button, such as `CopyToFamilyRevit`, `FormworkBuilder`, and `FormworkIdleRunner` (registered at startup).

`QmtranBridge` is a small Revit 2027 application that loads the main add-in after Revit starts, looking for `WpfControlLibrary202506.dll` under the current user's Revit 2027 add-ins folder.

## Requirements

- Autodesk Revit 2022, 2024, 2025, 2026, or 2027 (the script builds only the versions installed in the default Autodesk folder)
- The matching .NET targeting packs: .NET Framework 4.8 (2022/2024), .NET 8 (2025), .NET 10 (2026/2027)
- Windows, x64

The project references `RevitAPI.dll` and `RevitAPIUI.dll` from `C:\Program Files\Autodesk\Revit <version>\` (Copy Local = false).

## Build and install

From the repository root, with Revit closed:

```powershell
.\Build-RevitAddins.ps1
```

That builds every installed supported Revit version and deploys the add-in. Useful options:

```powershell
.\Build-RevitAddins.ps1 -RevitVersion 2027
.\Build-RevitAddins.ps1 -BuildOnly
```

You can also build a single configuration with `dotnet build`:

```powershell
dotnet build .\WpfControlLibrary202506\WpfControlLibrary202506.csproj -c Revit2027
```

| Configuration | Target framework |
|---|---|
| Revit2022, Revit2024 | net48 |
| Revit2025 | net8.0-windows |
| Revit2026, Revit2027 | net10.0-windows |

## WPF + MVVM template

`Templates/ModelessWpfMvvm` is a starting point for a new modeless Revit add-in on Revit 2022–2027. The window does not call the Revit API directly: it queues a `RevitRequest`, raises an `ExternalEvent`, and runs Revit work inside `RevitExternalEventHandler.Execute`. See `Templates/ModelessWpfMvvm/README.md` for the copy-and-rename steps and the per-version build commands.

## License

MIT
