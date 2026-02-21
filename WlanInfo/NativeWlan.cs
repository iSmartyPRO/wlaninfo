using System.Runtime.InteropServices;

namespace WlanInfo;

internal static partial class NativeWlan
{
    private const string WlanApi = "wlanapi.dll";

    [LibraryImport(WlanApi, SetLastError = true)]
    public static partial uint WlanOpenHandle(uint dwClientVersion, IntPtr pReserved, out uint pdwNegotiatedVersion, out IntPtr phClientHandle);

    [LibraryImport(WlanApi, SetLastError = true)]
    public static partial uint WlanCloseHandle(IntPtr hClientHandle, IntPtr pReserved);

    [LibraryImport(WlanApi, SetLastError = true)]
    public static partial uint WlanEnumInterfaces(IntPtr hClientHandle, IntPtr pReserved, out IntPtr ppInterfaceList);

    [LibraryImport(WlanApi, SetLastError = true)]
    public static partial void WlanFreeMemory(IntPtr pMemory);

    [LibraryImport(WlanApi, SetLastError = true)]
    public static partial uint WlanQueryInterface(IntPtr hClientHandle, in Guid pInterfaceGuid, WLAN_INTF_OPCODE OpCode,
        IntPtr pReserved, out uint pdwDataSize, out IntPtr ppData, IntPtr pWlanOpcodeValueType);

    public const uint ERROR_SUCCESS = 0;
    public const uint WLAN_MAX_NAME_LENGTH = 256;
}

internal enum WLAN_INTF_OPCODE
{
    wlan_intf_opcode_autoconf_enabled = 1,
    wlan_intf_opcode_background_scan_enabled = 2,
    wlan_intf_opcode_media_streaming_mode = 3,
    wlan_intf_opcode_radio_state = 4,
    wlan_intf_opcode_bss_type = 5,
    wlan_intf_opcode_interface_state = 6,
    wlan_intf_opcode_current_connection = 7,
    wlan_intf_opcode_channel_number = 8,
    wlan_intf_opcode_supported_infrastructure_auth_cipher_pairs = 9,
    wlan_intf_opcode_supported_adhoc_auth_cipher_pairs = 10,
    wlan_intf_opcode_supported_country_or_region_string_list = 11,
    wlan_intf_opcode_current_operation_mode = 12,
    wlan_intf_opcode_statistics = 13,
    wlan_intf_opcode_rssi = 14,
    wlan_intf_opcode_realtime_connection_quality = 15,
}

internal enum WLAN_INTERFACE_STATE
{
    wlan_interface_state_not_ready = 0,
    wlan_interface_state_connected = 1,
    wlan_interface_state_ad_hoc_network_formed = 2,
    wlan_interface_state_disconnecting = 3,
    wlan_interface_state_disconnected = 4,
    wlan_interface_state_associating = 5,
    wlan_interface_state_discovering = 6,
    wlan_interface_state_authenticating = 7,
}

internal enum WLAN_CONNECTION_MODE
{
    wlan_connection_mode_profile = 0,
    wlan_connection_mode_temporary_profile = 1,
    wlan_connection_mode_discovery_secure = 2,
    wlan_connection_mode_discovery_unsecure = 3,
    wlan_connection_mode_auto = 4,
    wlan_connection_mode_invalid = 5,
}

internal enum DOT11_BSS_TYPE
{
    dot11_BSS_type_infrastructure = 1,
    dot11_BSS_type_independent = 2,
}

internal enum DOT11_PHY_TYPE
{
    dot11_phy_type_unknown = 0,
    dot11_phy_type_any = 0,
    dot11_phy_type_fhss = 1,
    dot11_phy_type_dsss = 2,
    dot11_phy_type_irbaseband = 3,
    dot11_phy_type_ofdm = 4,
    dot11_phy_type_hrdsss = 5,
    dot11_phy_type_erp = 6,
    dot11_phy_type_ht = 7,
    dot11_phy_type_vht = 8,
    dot11_phy_type_dmg = 9,
    dot11_phy_type_he = 10,
    dot11_phy_type_eht = 11,
}

internal enum DOT11_AUTH_ALGORITHM
{
    DOT11_AUTH_ALGO_80211_OPEN = 1,
    DOT11_AUTH_ALGO_80211_SHARED_KEY = 2,
    DOT11_AUTH_ALGO_WPA = 3,
    DOT11_AUTH_ALGO_WPA_PSK = 4,
    DOT11_AUTH_ALGO_WPA_NONE = 5,
    DOT11_AUTH_ALGO_RSNA = 6,
    DOT11_AUTH_ALGO_RSNA_PSK = 7,
}

internal enum DOT11_CIPHER_ALGORITHM
{
    DOT11_CIPHER_ALGO_NONE = 0,
    DOT11_CIPHER_ALGO_WEP40 = 1,
    DOT11_CIPHER_ALGO_TKIP = 2,
    DOT11_CIPHER_ALGO_CCMP = 4,
    DOT11_CIPHER_ALGO_WEP104 = 5,
    DOT11_CIPHER_ALGO_BIP = 6,
    DOT11_CIPHER_ALGO_GCMP = 8,
}

[StructLayout(LayoutKind.Sequential)]
internal struct DOT11_SSID
{
    public uint uSSIDLength;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
    public byte[] ucSSID;
}

[StructLayout(LayoutKind.Sequential)]
internal struct WLAN_ASSOCIATION_ATTRIBUTES
{
    public DOT11_SSID dot11Ssid;
    public DOT11_BSS_TYPE dot11BssType;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
    public byte[] dot11Bssid;
    public DOT11_PHY_TYPE dot11PhyType;
    public uint uDot11PhyIndex;
    public uint wlanSignalQuality;
    public uint ulRxRate;
    public uint ulTxRate;
}

[StructLayout(LayoutKind.Sequential)]
internal struct WLAN_SECURITY_ATTRIBUTES
{
    [MarshalAs(UnmanagedType.Bool)]
    public bool bSecurityEnabled;
    [MarshalAs(UnmanagedType.Bool)]
    public bool bOneXEnabled;
    public DOT11_AUTH_ALGORITHM dot11AuthAlgorithm;
    public DOT11_CIPHER_ALGORITHM dot11CipherAlgorithm;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct WLAN_CONNECTION_ATTRIBUTES
{
    public WLAN_INTERFACE_STATE isState;
    public WLAN_CONNECTION_MODE wlanConnectionMode;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
    public string strProfileName;
    public WLAN_ASSOCIATION_ATTRIBUTES wlanAssociationAttributes;
    public WLAN_SECURITY_ATTRIBUTES wlanSecurityAttributes;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct WLAN_INTERFACE_INFO
{
    public Guid InterfaceGuid;
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
    public string strInterfaceDescription;
    public WLAN_INTERFACE_STATE isState;
}

internal static class WlanHelpers
{
    public static string GetStateString(WLAN_INTERFACE_STATE s)
    {
        return s switch
        {
            WLAN_INTERFACE_STATE.wlan_interface_state_not_ready => "Not ready",
            WLAN_INTERFACE_STATE.wlan_interface_state_connected => "Connected",
            WLAN_INTERFACE_STATE.wlan_interface_state_ad_hoc_network_formed => "Ad hoc network",
            WLAN_INTERFACE_STATE.wlan_interface_state_disconnecting => "Disconnecting",
            WLAN_INTERFACE_STATE.wlan_interface_state_disconnected => "Disconnected",
            WLAN_INTERFACE_STATE.wlan_interface_state_associating => "Associating",
            WLAN_INTERFACE_STATE.wlan_interface_state_discovering => "Discovering",
            WLAN_INTERFACE_STATE.wlan_interface_state_authenticating => "Authenticating",
            _ => "Unknown"
        };
    }

    public static string GetConnectionModeString(WLAN_CONNECTION_MODE m)
    {
        return m switch
        {
            WLAN_CONNECTION_MODE.wlan_connection_mode_profile => "Profile",
            WLAN_CONNECTION_MODE.wlan_connection_mode_temporary_profile => "Temporary profile",
            WLAN_CONNECTION_MODE.wlan_connection_mode_discovery_secure => "Secure discovery",
            WLAN_CONNECTION_MODE.wlan_connection_mode_discovery_unsecure => "Unsecure discovery",
            WLAN_CONNECTION_MODE.wlan_connection_mode_auto => "Auto connect",
            _ => "—"
        };
    }

    public static string GetBssTypeString(DOT11_BSS_TYPE t)
    {
        return t == DOT11_BSS_TYPE.dot11_BSS_type_infrastructure ? "Infrastructure" : "Ad hoc";
    }

    public static string GetPhyTypeString(DOT11_PHY_TYPE t)
    {
        return t switch
        {
            DOT11_PHY_TYPE.dot11_phy_type_fhss => "FHSS",
            DOT11_PHY_TYPE.dot11_phy_type_dsss => "DSSS",
            DOT11_PHY_TYPE.dot11_phy_type_ofdm => "802.11a",
            DOT11_PHY_TYPE.dot11_phy_type_hrdsss => "802.11b",
            DOT11_PHY_TYPE.dot11_phy_type_erp => "802.11g",
            DOT11_PHY_TYPE.dot11_phy_type_ht => "802.11n",
            DOT11_PHY_TYPE.dot11_phy_type_vht => "802.11ac",
            DOT11_PHY_TYPE.dot11_phy_type_he => "802.11ax (Wi‑Fi 6)",
            DOT11_PHY_TYPE.dot11_phy_type_eht => "802.11be (Wi‑Fi 7)",
            _ => "802.11"
        };
    }

    public static string GetAuthString(DOT11_AUTH_ALGORITHM a)
    {
        return a switch
        {
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_80211_OPEN => "Open",
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_80211_SHARED_KEY => "Shared Key",
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_WPA => "WPA-Enterprise",
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_WPA_PSK => "WPA-Personal",
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_RSNA => "WPA2-Enterprise",
            DOT11_AUTH_ALGORITHM.DOT11_AUTH_ALGO_RSNA_PSK => "WPA2-Personal",
            _ => a.ToString()
        };
    }

    public static string GetCipherString(DOT11_CIPHER_ALGORITHM c)
    {
        return c switch
        {
            DOT11_CIPHER_ALGORITHM.DOT11_CIPHER_ALGO_NONE => "None",
            DOT11_CIPHER_ALGORITHM.DOT11_CIPHER_ALGO_WEP40 => "WEP-40",
            DOT11_CIPHER_ALGORITHM.DOT11_CIPHER_ALGO_TKIP => "TKIP",
            DOT11_CIPHER_ALGORITHM.DOT11_CIPHER_ALGO_CCMP => "CCMP",
            DOT11_CIPHER_ALGORITHM.DOT11_CIPHER_ALGO_WEP104 => "WEP-104",
            DOT11_CIPHER_ALGORITHM.DOT11_CIPHER_ALGO_GCMP => "GCMP",
            _ => c.ToString()
        };
    }

    public static string SsidToString(DOT11_SSID ssid)
    {
        if (ssid.uSSIDLength == 0 || ssid.ucSSID == null) return "";
        try
        {
            return System.Text.Encoding.UTF8.GetString(ssid.ucSSID, 0, (int)Math.Min(ssid.uSSIDLength, 32));
        }
        catch { return ""; }
    }

    public static string BssidToString(byte[] bssid)
    {
        if (bssid == null || bssid.Length < 6) return "";
        return $"{bssid[0]:x2}:{bssid[1]:x2}:{bssid[2]:x2}:{bssid[3]:x2}:{bssid[4]:x2}:{bssid[5]:x2}";
    }

    /// <summary>RSSI from signal quality 0..100 (approx: quality 100 = -50 dBm, 0 = -100 dBm).</summary>
    public static int SignalQualityToRssi(uint quality)
    {
        if (quality >= 100) return -50;
        if (quality == 0) return -100;
        return (int)(-100 + (quality * 50 / 100));
    }
}
