using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace WlanInfo;

public sealed class WlanService : IDisposable
{
    private IntPtr _handle;
    private bool _disposed;

    public WlanService()
    {
        uint negotiated;
        uint err = NativeWlan.WlanOpenHandle(2, IntPtr.Zero, out negotiated, out _handle);
        if (err != NativeWlan.ERROR_SUCCESS)
            throw new InvalidOperationException($"WlanOpenHandle failed: 0x{err:X}");
    }

    public IReadOnlyList<WlanInterfaceInfo> GetInterfaces()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(WlanService));
        uint err = NativeWlan.WlanEnumInterfaces(_handle, IntPtr.Zero, out IntPtr pList);
        if (err != NativeWlan.ERROR_SUCCESS)
            return Array.Empty<WlanInterfaceInfo>();

        try
        {
            uint count = (uint)Marshal.ReadInt32(pList);
            if (count == 0) return Array.Empty<WlanInterfaceInfo>();

            var list = new List<WlanInterfaceInfo>();
            int sizeOfInfo = Marshal.SizeOf<WLAN_INTERFACE_INFO>();
            int offset = 8; // dwNumberOfItems + dwIndex

            for (int i = 0; i < count; i++)
            {
                IntPtr pInfo = IntPtr.Add(pList, offset + i * sizeOfInfo);
                var info = Marshal.PtrToStructure<WLAN_INTERFACE_INFO>(pInfo);
                var guid = info.InterfaceGuid;
                string name = info.strInterfaceDescription ?? "";
                string state = WlanHelpers.GetStateString(info.isState);
                string physicalAddress = GetPhysicalAddressForDescription(name);

                uint channel = 0;
                int rssi = 0;
                WlanConnectionDetail? connection = null;

                if (info.isState == WLAN_INTERFACE_STATE.wlan_interface_state_connected)
                {
                    connection = GetConnectionAttributes(guid);
                    if (connection != null)
                    {
                        channel = GetChannelNumber(guid);
                        rssi = GetRssi(guid);
                        if (rssi == 0 && connection.SignalQuality <= 100)
                            rssi = WlanHelpers.SignalQualityToRssi(connection.SignalQuality);
                    }
                }

                string band = channel switch
                {
                    >= 1 and <= 14 => "2.4 GHz",
                    >= 36 => "5 GHz",
                    _ => "—"
                };

                list.Add(new WlanInterfaceInfo
                {
                    Guid = guid,
                    Name = name,
                    Description = name,
                    PhysicalAddress = physicalAddress,
                    State = state,
                    Channel = channel,
                    Band = band,
                    Rssi = rssi,
                    Connection = connection
                });
            }

            return list;
        }
        finally
        {
            NativeWlan.WlanFreeMemory(pList);
        }
    }

    private WlanConnectionDetail? GetConnectionAttributes(Guid interfaceGuid)
    {
        IntPtr pData = IntPtr.Zero;
        try
        {
            uint err = NativeWlan.WlanQueryInterface(_handle, interfaceGuid,
                WLAN_INTF_OPCODE.wlan_intf_opcode_current_connection,
                IntPtr.Zero, out uint dataSize, out pData, IntPtr.Zero);
            if (err != NativeWlan.ERROR_SUCCESS || pData == IntPtr.Zero)
                return null;

            var att = Marshal.PtrToStructure<WLAN_CONNECTION_ATTRIBUTES>(pData);
            string ssid = WlanHelpers.SsidToString(att.wlanAssociationAttributes.dot11Ssid);
            string bssid = WlanHelpers.BssidToString(att.wlanAssociationAttributes.dot11Bssid);
            string profile = (att.strProfileName ?? "").TrimEnd('\0');
            if (string.IsNullOrEmpty(profile)) profile = ssid;

            return new WlanConnectionDetail
            {
                Ssid = ssid,
                Bssid = bssid,
                Profile = profile,
                SignalQuality = att.wlanAssociationAttributes.wlanSignalQuality,
                RxRateMbps = att.wlanAssociationAttributes.ulRxRate / 1000u,
                TxRateMbps = att.wlanAssociationAttributes.ulTxRate / 1000u,
                BssType = WlanHelpers.GetBssTypeString(att.wlanAssociationAttributes.dot11BssType),
                PhyType = WlanHelpers.GetPhyTypeString(att.wlanAssociationAttributes.dot11PhyType),
                Auth = WlanHelpers.GetAuthString(att.wlanSecurityAttributes.dot11AuthAlgorithm),
                Cipher = WlanHelpers.GetCipherString(att.wlanSecurityAttributes.dot11CipherAlgorithm),
                ConnectionMode = WlanHelpers.GetConnectionModeString(att.wlanConnectionMode),
            };
        }
        finally
        {
            if (pData != IntPtr.Zero)
                NativeWlan.WlanFreeMemory(pData);
        }
    }

    private uint GetChannelNumber(Guid interfaceGuid)
    {
        IntPtr pData = IntPtr.Zero;
        try
        {
            uint err = NativeWlan.WlanQueryInterface(_handle, interfaceGuid,
                WLAN_INTF_OPCODE.wlan_intf_opcode_channel_number,
                IntPtr.Zero, out uint dataSize, out pData, IntPtr.Zero);
            if (err != NativeWlan.ERROR_SUCCESS || pData == IntPtr.Zero)
                return 0;
            return (uint)Marshal.ReadInt32(pData);
        }
        finally
        {
            if (pData != IntPtr.Zero)
                NativeWlan.WlanFreeMemory(pData);
        }
    }

    private static string GetPhysicalAddressForDescription(string description)
    {
        if (string.IsNullOrWhiteSpace(description)) return "—";
        try
        {
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.NetworkInterfaceType != NetworkInterfaceType.Wireless80211) continue;
                if (string.Equals(ni.Description?.Trim(), description.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    var mac = ni.GetPhysicalAddress();
                    if (mac != null && mac.GetAddressBytes().Length >= 6)
                    {
                        var b = mac.GetAddressBytes();
                        return $"{b[0]:x2}:{b[1]:x2}:{b[2]:x2}:{b[3]:x2}:{b[4]:x2}:{b[5]:x2}";
                    }
                }
            }
        }
        catch { /* ignore */ }
        return "—";
    }

    private int GetRssi(Guid interfaceGuid)
    {
        IntPtr pData = IntPtr.Zero;
        try
        {
            uint err = NativeWlan.WlanQueryInterface(_handle, interfaceGuid,
                WLAN_INTF_OPCODE.wlan_intf_opcode_rssi,
                IntPtr.Zero, out uint dataSize, out pData, IntPtr.Zero);
            if (err != NativeWlan.ERROR_SUCCESS || pData == IntPtr.Zero)
                return 0;
            return Marshal.ReadInt32(pData);
        }
        finally
        {
            if (pData != IntPtr.Zero)
                NativeWlan.WlanFreeMemory(pData);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        if (_handle != IntPtr.Zero)
        {
            NativeWlan.WlanCloseHandle(_handle, IntPtr.Zero);
            _handle = IntPtr.Zero;
        }
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}

public record WlanInterfaceInfo
{
    public Guid Guid { get; init; }
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string PhysicalAddress { get; init; } = "";
    public string State { get; init; } = "";
    public uint Channel { get; init; }
    public string Band { get; init; } = "";
    public int Rssi { get; init; }
    public WlanConnectionDetail? Connection { get; init; }
}

public record WlanConnectionDetail
{
    public string Ssid { get; init; } = "";
    public string Bssid { get; init; } = "";
    public string Profile { get; init; } = "";
    public uint SignalQuality { get; init; }
    public uint RxRateMbps { get; init; }
    public uint TxRateMbps { get; init; }
    public string BssType { get; init; } = "";
    public string PhyType { get; init; } = "";
    public string Auth { get; init; } = "";
    public string Cipher { get; init; } = "";
    public string ConnectionMode { get; init; } = "";
}
