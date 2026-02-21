# Release guide (GitHub Releases)

## 1. Build artifacts

From the repository root run:

```powershell
# x64 (recommended)
dotnet publish WlanInfo\WlanInfo.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish\win-x64

# x86 (optional)
dotnet publish WlanInfo\WlanInfo.csproj -c Release -r win-x86 --self-contained true -p:PublishSingleFile=true -o publish\win-x86
```

You will get a single `WlanInfo.exe` in `publish\win-x64` and/or `publish\win-x86`.

## 2. Create a GitHub release

1. Open the repo on GitHub → **Releases** → **Draft a new release**.
2. **Tag**: create a tag, e.g. `v1.0.0`.
3. **Release title**: e.g. `v1.0.0`.
4. In the description paste content from `README.md` or a short changelog.
5. Under **Attach binaries** upload:
   - `publish\win-x64\WlanInfo.exe` (you may rename to `WlanInfo-win-x64.exe`);
   - optionally `publish\win-x86\WlanInfo.exe` → `WlanInfo-win-x86.exe`.
6. Click **Publish release**.

## 3. Optional

You can use the `publish.ps1` script in the repo root to run the build commands from step 1 and optionally create zip archives for the release.
