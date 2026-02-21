# WlanInfo

A C# Windows application that displays detailed WiFi connection information. Builds as a single self-contained executable, so it runs on plain Windows without installing .NET.

## Features

- **List of wireless interfaces** — name, description, GUID, physical address (MAC), state.
- **Connection details** (when WiFi is connected):
  - SSID, BSSID, profile
  - Band (2.4 / 5 GHz), channel
  - Network type, radio type (802.11n / 802.11ac, etc.)
  - Authentication and cipher
  - Receive/transmit rate (Mbps)
  - Signal (%) and RSSI
- **Configurable auto-refresh** — refresh interval from 1 to 60 seconds (default 5 seconds).
- **Graphical signal indicator** — color bar (green / orange / red by quality) and segment-style display.
- **BSSID lookup** — names and descriptions from `http://ps.ismarty.pro/wlan/bssid.json` when the current BSSID is in the list.
- **Save to HTML** — export current interface state to an HTML file with the same dark theme.

## Requirements

- Windows (Vista or later) with [Native WLAN API](https://learn.microsoft.com/en-us/windows/win32/nativewifi/about-the-wireless-lan-api) support (typically any PC with WiFi).
- To build: [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

## Building a single exe

From the repository root:

```bash
dotnet publish WlanInfo\WlanInfo.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish\win-x64
```

Output: `publish\win-x64\WlanInfo.exe`. You can copy it to any Windows x64 machine without installing .NET.

For 32-bit Windows:

```bash
dotnet publish WlanInfo\WlanInfo.csproj -c Release -r win-x86 --self-contained true -p:PublishSingleFile=true -o publish\win-x86
```

## Running from source

```bash
dotnet run --project WlanInfo\WlanInfo.csproj
```

Or open `WlanInfo.sln` in Visual Studio and run the project.

## BSSID JSON format

The lookup service expects JSON like:

```json
[
  {
    "bssid": "cc:2d:e0:c2:c3:a9",
    "name": "iSmarty Home",
    "description": "WiFi AP at iSmartyPro Home"
  }
]
```

- **bssid** — AP MAC address (lowercase with colons is fine).
- **name** — short name (shown in the app).
- **description** — optional.

If the current connection’s BSSID is not in the list, only the BSSID is shown (no name/description).

## License

MIT (or specify your own).
