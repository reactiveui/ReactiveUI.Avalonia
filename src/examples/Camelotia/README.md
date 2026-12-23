# Camelotia

Camelotia is a file manager for cloud storage, built with ReactiveUI.Avalonia. It browses, uploads, downloads, renames and deletes files in Yandex Disk, Google Drive, VK Documents, GitHub, FTP, SFTP and the local file system.

It is a larger example than the [showcase](../ReactiveUI.Avalonia.Example/README.md): view models with validation, reactive collections, saved app state and real network clients. It targets .NET 10 and .NET 11 and runs untrimmed. It does not claim trim or Native AOT compatibility.

<img src="images/UiAvalonia.png" width="640" alt="The Camelotia main window">

## Projects

| Project | Target | Role |
| --- | --- | --- |
| `Camelotia.Services` | `net10.0;net11.0` | One `ICloud` provider for each storage service. |
| `Camelotia.Presentation` | `net10.0;net11.0` | View models, saved app state and configuration. |
| `Camelotia.Presentation.Avalonia` | `net10.0;net11.0` | Windows, macOS and Linux head: the app, its views and the file pickers. It references `ReactiveUI.Avalonia` as a project. |
| `Camelotia.Tests` | `net10.0;net11.0` | TUnit tests for the providers and the view models. |

## Run it

Run every command from the `src` folder.

```powershell
# Run the app
dotnet run --project examples/Camelotia/Camelotia.Presentation.Avalonia/Camelotia.Presentation.Avalonia.csproj -f net11.0 -c Release

# Run the tests
dotnet test --project examples/Camelotia/Camelotia.Tests/Camelotia.Tests.csproj -c Release
```

## Signing in to each provider

| Provider | How you sign in | What to set up |
| --- | --- | --- |
| Local | No sign-in. | Nothing. |
| FTP and SFTP | Address, port, user name and password. | Nothing. The SFTP client accepts any host key. |
| GitHub | Your user name, with a [personal access token](https://github.com/settings/tokens) as the password. | Give the token read and write access to the repositories you want to browse. |
| Google Drive | In the browser. | Set `Cloud:GoogleDrive:GoogleDriveClientSecret` (and `GoogleDriveClientId` for your own app) in configuration. |
| Yandex Disk | In the browser, with PKCE. | Register `http://127.0.0.1:3000/` as the redirect URI of your Yandex OAuth app, then set `Cloud:YandexDisk:CodeAuthClientId` and `Cloud:YandexDisk:CodeAuthClientSecret` in configuration. |
| VK Documents | In the browser, through VK ID with PKCE. | Register `http://127.0.0.1:3001/` as a trusted redirect URL of the VK ID app in `VkDocsCloudOptions`. VK must also give that app access to the documents API. |

The browser providers open your default browser, then wait on the loopback address for the redirect. The app's settings live in `CloudConfiguration`, which the app saves with the rest of its state.

### Configuration

The repository holds no client secrets. At start-up the app binds the `Cloud` section of [.NET configuration](https://learn.microsoft.com/dotnet/core/extensions/configuration) over `CloudConfiguration`, so you can set any provider option. It reads these sources, and later ones override earlier ones:

1. `appsettings.json` beside the app.
2. User secrets, in the store of `Camelotia.Presentation`:

   ```powershell
   dotnet user-secrets set "Cloud:GoogleDrive:GoogleDriveClientSecret" "<secret>" --project examples/Camelotia/Camelotia.Presentation
   ```

3. Environment variables that start with `CAMELOTIA_`, with `__` between sections, for example `CAMELOTIA_Cloud__YandexDisk__CodeAuthClientSecret`.
4. Command-line arguments, for example `--Cloud:VkDocs:ApplicationId=5560698`.

A value you don't set keeps the saved or default value.

## How it is built

- `Camelotia.Services` holds one `ICloud` provider for each service. The Yandex Disk and VK clients are [Refit](https://github.com/reactiveui/refit) interfaces with source-generated code and source-generated JSON, registered through `AddCloudServices()`.
- `Camelotia.Presentation` holds the view models. They are written with [ReactiveUI.SourceGenerators](https://github.com/reactiveui/ReactiveUI.SourceGenerators), [ReactiveUI.Validation](https://github.com/reactiveui/ReactiveUI.Validation) and [DynamicData](https://github.com/reactivemarbles/DynamicData).
- ReactiveUI's typed suspension saves the app state to [Akavache](https://github.com/reactiveui/Akavache) with System.Text.Json.
- The tests run the real Refit, Octokit and Google clients against stubbed HTTP handlers, so no test talks to a real service.
- The example's package versions live in `Directory.Packages.props` in this folder, so they do not change what the shipped libraries depend on.

## History

Camelotia was developed in [reactiveui/Camelotia](https://github.com/reactiveui/Camelotia), which is now archived and holds the earlier history. That repository also had a WPF app, which was not moved here.
