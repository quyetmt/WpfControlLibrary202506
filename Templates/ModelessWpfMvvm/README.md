# Revit modeless WPF + MVVM template

This folder is a reusable starting point for Revit 2022, 2024, 2025, 2026 and 2027. It is included in the solution as solution items, so the main solution still contains only one build project.

## Fixed infrastructure

- `App.cs`
- `WindowManager.cs`
- `ShowWindowCommand.cs`
- `RevitEventService.cs`
- `RevitExternalEventHandler.cs`
- `RevitRequest.cs`
- `ViewModelBase.cs`
- `RelayCommand.cs`
- `MainViewModel.cs`
- `MainWindow.xaml`
- `MainWindow.xaml.cs`

The modeless window never calls the Revit API directly. It queues a `RevitRequest`, raises an `ExternalEvent`, and runs Revit work inside `RevitExternalEventHandler.Execute`.

## Create a new add-in

1. Copy this folder and rename the namespace `RevitModelessWpfMvvmTemplate`.
2. Search for `TODO:` and replace the add-in name, ribbon name, request types, Revit business logic, view-model properties and XAML bindings.
3. Generate a unique GUID and replace the sample `AddInId` in `RevitModelessWpfMvvm.addin.template`.
4. Update the manifest assembly path and copy the manifest plus built DLLs into the matching Revit add-in folder.
5. Keep every Revit model change inside the external-event handler and an `Autodesk.Revit.DB.Transaction`.

## Build matrix

```powershell
dotnet build .\RevitModelessWpfMvvm.Template.csproj -c Revit2022
dotnet build .\RevitModelessWpfMvvm.Template.csproj -c Revit2024
dotnet build .\RevitModelessWpfMvvm.Template.csproj -c Revit2025
dotnet build .\RevitModelessWpfMvvm.Template.csproj -c Revit2026
dotnet build .\RevitModelessWpfMvvm.Template.csproj -c Revit2027
```

The template deliberately avoids records, `init`, ranges, default interface methods and other language/runtime features unavailable to the Revit 2022/2024 `net48` targets.
