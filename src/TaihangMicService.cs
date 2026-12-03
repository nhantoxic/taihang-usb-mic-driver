using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using System.Threading;

namespace TaihangUsbMic
{
    internal static class NativeUsb
    {
        public const uint GENERIC_WRITE = 0x40000000;
        public const uint GENERIC_READ = 0x80000000;
        public const uint FILE_SHARE_READ = 0x00000001;
        public const uint FILE_SHARE_WRITE = 0x00000002;
        public const uint OPEN_EXISTING = 3;
        public const uint FILE_FLAG_OVERLAPPED = 0x40000000;
        public static readonly IntPtr INVALID_HANDLE_VALUE = new IntPtr(-1);

        public const uint DIGCF_PRESENT = 0x00000002;
        public const uint DIGCF_ALLCLASSES = 0x00000004;
        public const uint DIGCF_DEVICEINTERFACE = 0x00000010;
        public const uint SPDRP_HARDWAREID = 1;
        public const uint DICS_FLAG_GLOBAL = 1;
        public const uint DIREG_DEV = 1;
        public const uint KEY_READ = 0x20019;
        public const uint PIPE_TRANSFER_TIMEOUT = 0x03;

        [StructLayout(LayoutKind.Sequential)]
        public struct SP_DEVINFO_DATA
        {
            public uint cbSize;
            public Guid ClassGuid;
            public uint DevInst;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SP_DEVICE_INTERFACE_DATA
        {
            public uint cbSize;
            public Guid InterfaceClassGuid;
            public uint Flags;
            public IntPtr Reserved;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct WINUSB_SETUP_PACKET
        {
            public byte RequestType;
            public byte Request;
            public ushort Value;
            public ushort Index;
            public ushort Length;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr CreateFileW(
            string lpFileName,
            uint dwDesiredAccess,
            uint dwShareMode,
            IntPtr lpSecurityAttributes,
            uint dwCreationDisposition,
            uint dwFlagsAndAttributes,
            IntPtr hTemplateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("winusb.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinUsb_Initialize(IntPtr DeviceHandle, out IntPtr InterfaceHandle);

        [DllImport("winusb.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinUsb_Free(IntPtr InterfaceHandle);

        [DllImport("winusb.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinUsb_SetPipePolicy(
            IntPtr InterfaceHandle,
            byte PipeID,
            uint PolicyType,
            uint ValueLength,
            ref uint Value);

        [DllImport("winusb.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool WinUsb_ControlTransfer(
            IntPtr InterfaceHandle,
            WINUSB_SETUP_PACKET SetupPacket,
            byte[] Buffer,
            uint BufferLength,
            out uint LengthTransferred,
            IntPtr Overlapped);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr SetupDiGetClassDevsW(
            ref Guid ClassGuid,
            string Enumerator,
            IntPtr hwndParent,
            uint Flags);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr SetupDiGetClassDevsW(
            IntPtr ClassGuid,
            string Enumerator,
            IntPtr hwndParent,
            uint Flags);

        [DllImport("setupapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

        [DllImport("setupapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetupDiEnumDeviceInfo(
            IntPtr DeviceInfoSet,
            uint MemberIndex,
            ref SP_DEVINFO_DATA DeviceInfoData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetupDiGetDeviceRegistryPropertyW(
            IntPtr DeviceInfoSet,
            ref SP_DEVINFO_DATA DeviceInfoData,
            uint Property,
            out uint PropertyRegDataType,
            byte[] PropertyBuffer,
            uint PropertyBufferSize,
            out uint RequiredSize);

        [DllImport("setupapi.dll", SetLastError = true)]
        public static extern IntPtr SetupDiOpenDevRegKey(
            IntPtr DeviceInfoSet,
            ref SP_DEVINFO_DATA DeviceInfoData,
            uint Scope,
            uint HwProfile,
            uint KeyType,
            uint samDesired);

        [DllImport("setupapi.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetupDiEnumDeviceInterfaces(
            IntPtr DeviceInfoSet,
            IntPtr DeviceInfoData,
            ref Guid InterfaceClassGuid,
            uint MemberIndex,
            ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetupDiGetDeviceInterfaceDetailW(
            IntPtr DeviceInfoSet,
            ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData,
            IntPtr DeviceInterfaceDetailData,
            uint DeviceInterfaceDetailDataSize,
            out uint RequiredSize,
            IntPtr DeviceInfoData);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        public static extern int RegQueryValueExW(
            IntPtr hKey,
            string lpValueName,
            IntPtr lpReserved,
            out uint lpType,
            byte[] lpData,
            ref uint lpcbData);

        [DllImport("advapi32.dll")]
        public static extern int RegCloseKey(IntPtr hKey);
    }

    internal static class CoreAudio
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorClass { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IMMDeviceCollection ppDevices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);
            [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice ppDevice);
            [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr pClient);
            [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr pClient);
        }

        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection
        {
            [PreserveSig] int GetCount(out uint pcDevices);
            [PreserveSig] int Item(uint nDevice, out IMMDevice ppDevice);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
            [PreserveSig] int OpenPropertyStore(int stgmAccess, out IPropertyStore ppProperties);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
            [PreserveSig] int GetState(out int pdwState);
        }

        [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyStore
        {
            [PreserveSig] int GetCount(out uint cProps);
            [PreserveSig] int GetAt(uint iProp, out PROPERTYKEY pkey);
            [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
            [PreserveSig] int SetValue(ref PROPERTYKEY key, ref PROPVARIANT propvar);
            [PreserveSig] int Commit();
        }

        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            [PreserveSig] int RegisterControlChangeNotify(IntPtr pNotify);
            [PreserveSig] int UnregisterControlChangeNotify(IntPtr pNotify);
            [PreserveSig] int GetChannelCount(out uint pnChannelCount);
            [PreserveSig] int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
            [PreserveSig] int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
            [PreserveSig] int GetMasterVolumeLevel(out float pfLevelDB);
            [PreserveSig] int GetMasterVolumeLevelScalar(out float pfLevel);
            [PreserveSig] int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);
            [PreserveSig] int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);
            [PreserveSig] int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
            [PreserveSig] int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
            [PreserveSig] int GetVolumeStepInfo(out uint pnStep, out uint pnStepCount);
            [PreserveSig] int VolumeStepUp(ref Guid pguidEventContext);
            [PreserveSig] int VolumeStepDown(ref Guid pguidEventContext);
            [PreserveSig] int QueryHardwareSupport(out uint pdwHardwareSupportMask);
            [PreserveSig] int GetVolumeRange(out float pflVolumeMindB, out float pflVolumeMaxdB, out float pflVolumeIncrementdB);
        }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct PROPERTYKEY
        {
            public Guid fmtid;
            public uint pid;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROPVARIANT
        {
            public ushort vt;
            public ushort wReserved1;
            public ushort wReserved2;
            public ushort wReserved3;
            public IntPtr val1;
            public IntPtr val2;
        }

        [DllImport("ole32.dll")]
        private static extern int PropVariantClear(ref PROPVARIANT pvar);

        [DllImport("ole32.dll")]
        private static extern int CoInitializeEx(IntPtr pvReserved, uint dwCoInit);

        private static readonly Guid PKEY_FriendlyName_FmtId = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0");
        private static readonly Guid IID_IAudioEndpointVolume = new Guid("5CDF2C82-841E-4546-9722-0CF74078229A");

        public struct MicEndpointInfo
        {
            public bool Found;
            public string Id;
            public string FriendlyName;
            public float ScalarPercent;
            public float LevelDb;
            public float MinDb;
            public float MaxDb;
            public bool Muted;
        }

        private static bool FindSmartIcEndpoint(out IMMDevice matchedDev, out string id, out string friendlyName)
        {
            matchedDev = null;
            id = null;
            friendlyName = null;

            CoInitializeEx(IntPtr.Zero, 0);
            var enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorClass());
            IMMDeviceCollection col;
            int hr = enumerator.EnumAudioEndpoints(1, 1, out col);
            if (hr != 0 || col == null) return false;

            uint count;
            if (col.GetCount(out count) != 0) return false;

            PROPERTYKEY key = new PROPERTYKEY { fmtid = PKEY_FriendlyName_FmtId, pid = 14 };
            for (uint i = 0; i < count; i++)
            {
                IMMDevice dev;
                if (col.Item(i, out dev) != 0 || dev == null) continue;

                string devId;
                dev.GetId(out devId);

                string name = "";
                IPropertyStore props;
                if (dev.OpenPropertyStore(0, out props) == 0 && props != null)
                {
                    PROPVARIANT pv;
                    if (props.GetValue(ref key, out pv) == 0)
                    {
                        try
                        {
                            if (pv.vt == 31 && pv.val1 != IntPtr.Zero)
                            {
                                name = Marshal.PtrToStringUni(pv.val1) ?? "";
                            }
                        }
                        finally
                        {
                            PropVariantClear(ref pv);
                        }
                    }
                }

                if (name.IndexOf("SmartIC", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    matchedDev = dev;
                    id = devId;
                    friendlyName = name;
                    return true;
                }
            }
            return false;
        }

        public static MicEndpointInfo GetSmartIcVolume()
        {
            MicEndpointInfo info = new MicEndpointInfo();
            IMMDevice dev;
            string id;
            string name;
            if (!FindSmartIcEndpoint(out dev, out id, out name)) return info;

            Guid iid = IID_IAudioEndpointVolume;
            object objVol;
            int hr = dev.Activate(ref iid, 23, IntPtr.Zero, out objVol);
            if (hr != 0 || objVol == null) return info;

            var vol = (IAudioEndpointVolume)objVol;
            float scalar = 0, db = 0, minDb = 0, maxDb = 0, incDb = 0;
            bool muted = false;
            vol.GetMasterVolumeLevelScalar(out scalar);
            vol.GetMasterVolumeLevel(out db);
            vol.GetVolumeRange(out minDb, out maxDb, out incDb);
            vol.GetMute(out muted);

            info.Found = true;
            info.Id = id;
            info.FriendlyName = name;
            info.ScalarPercent = scalar * 100.0f;
            info.LevelDb = db;
            info.MinDb = minDb;
            info.MaxDb = maxDb;
            info.Muted = muted;
            return info;
        }

        public static MicEndpointInfo SetSmartIcVolumeDb(float targetDb, bool onlyIfBelowDb, float thresholdDb)
        {
            MicEndpointInfo info = new MicEndpointInfo();
            IMMDevice dev;
            string id;
            string name;
            if (!FindSmartIcEndpoint(out dev, out id, out name)) return info;

            Guid iid = IID_IAudioEndpointVolume;
            object objVol;
            int hr = dev.Activate(ref iid, 23, IntPtr.Zero, out objVol);
            if (hr != 0 || objVol == null) return info;

            var vol = (IAudioEndpointVolume)objVol;
            float curDb = 0, minDb = -96.0f, maxDb = 30.0f, incDb = 0;
            vol.GetMasterVolumeLevel(out curDb);
            vol.GetVolumeRange(out minDb, out maxDb, out incDb);

            float clamped = targetDb;
            if (clamped < minDb) clamped = minDb;
            if (clamped > maxDb) clamped = maxDb;

            if (!onlyIfBelowDb || curDb < thresholdDb)
            {
                Guid ctx = Guid.Empty;
                vol.SetMasterVolumeLevel(clamped, ref ctx);
                vol.SetMute(false, ref ctx);
            }

            return GetSmartIcVolume();
        }
    }

    internal sealed class WinUsbSession : IDisposable
    {
        private IntPtr _fileHandle = NativeUsb.INVALID_HANDLE_VALUE;
        private IntPtr _winUsbHandle = IntPtr.Zero;

        public WinUsbSession(string devicePath)
        {
            _fileHandle = NativeUsb.CreateFileW(
                devicePath,
                NativeUsb.GENERIC_READ | NativeUsb.GENERIC_WRITE,
                NativeUsb.FILE_SHARE_READ | NativeUsb.FILE_SHARE_WRITE,
                IntPtr.Zero,
                NativeUsb.OPEN_EXISTING,
                NativeUsb.FILE_FLAG_OVERLAPPED,
                IntPtr.Zero);

            if (_fileHandle == NativeUsb.INVALID_HANDLE_VALUE || _fileHandle == IntPtr.Zero)
            {
                int err = Marshal.GetLastWin32Error();
                throw new IOException(string.Format("CreateFileW failed (Win32={0}) on {1}", err, devicePath));
            }

            if (!NativeUsb.WinUsb_Initialize(_fileHandle, out _winUsbHandle))
            {
                int err = Marshal.GetLastWin32Error();
                NativeUsb.CloseHandle(_fileHandle);
                _fileHandle = NativeUsb.INVALID_HANDLE_VALUE;
                throw new IOException(string.Format("WinUsb_Initialize failed (Win32={0}) on {1}", err, devicePath));
            }

            uint timeoutMs = 5000;
            NativeUsb.WinUsb_SetPipePolicy(_winUsbHandle, 0, NativeUsb.PIPE_TRANSFER_TIMEOUT, 4, ref timeoutMs);
        }

        public int ControlTransfer(byte requestType, byte request, ushort value, ushort index, byte[] buffer, int length)
        {
            NativeUsb.WINUSB_SETUP_PACKET pkt = new NativeUsb.WINUSB_SETUP_PACKET
            {
                RequestType = requestType,
                Request = request,
                Value = value,
                Index = index,
                Length = (ushort)length
            };
            uint transferred = 0;
            byte[] buf = buffer ?? new byte[0];
            if (!NativeUsb.WinUsb_ControlTransfer(_winUsbHandle, pkt, buf, (uint)length, out transferred, IntPtr.Zero))
            {
                int err = Marshal.GetLastWin32Error();
                throw new IOException(string.Format("WinUsb_ControlTransfer(0x{0:X2}, 0x{1:X2}) failed (Win32={2})", requestType, request, err));
            }
            return (int)transferred;
        }

        public void Dispose()
        {
            if (_winUsbHandle != IntPtr.Zero)
            {
                NativeUsb.WinUsb_Free(_winUsbHandle);
                _winUsbHandle = IntPtr.Zero;
            }
            if (_fileHandle != NativeUsb.INVALID_HANDLE_VALUE && _fileHandle != IntPtr.Zero)
            {
                NativeUsb.CloseHandle(_fileHandle);
                _fileHandle = NativeUsb.INVALID_HANDLE_VALUE;
            }
        }
    }

    internal static class TaihangCore
    {
        public const string HWID_DFU = "VID_03FE&PID_0301";
        public const string HWID_CTRL = "VID_5448&PID_1528&MI_02";
        private static readonly Guid FALLBACK_GUID_DFU = new Guid("2936301A-3B8C-405A-B641-2BDAB13983EF");
        private static readonly Guid FALLBACK_GUID_CTRL = new Guid("0624FD4D-13CF-43E6-B097-677337C42896");

        private static readonly ushort[] Crc16Table = BuildCrc16Table();

        private static ushort[] BuildCrc16Table()
        {
            ushort[] table = new ushort[256];
            for (int i = 0; i < 256; i++)
            {
                ushort c = (ushort)i;
                for (int j = 0; j < 8; j++)
                {
                    if ((c & 1) != 0) c = (ushort)((c >> 1) ^ 0x8408);
                    else c = (ushort)(c >> 1);
                }
                table[i] = c;
            }
            return table;
        }

        public static ushort Crc16(byte[] buf, int offset, int len)
        {
            ushort crc = 0;
            for (int i = 0; i < len; i++)
            {
                byte b = buf[offset + i];
                crc = (ushort)((crc >> 8) ^ Crc16Table[(crc ^ b) & 0xFF]);
            }
            return crc;
        }

        private static string[] ParseMultiSz(byte[] raw, uint byteCount)
        {
            if (raw == null || byteCount < 2) return new string[0];
            int charLen = (int)(byteCount / 2);
            string s = Encoding.Unicode.GetString(raw, 0, charLen * 2);
            string[] parts = s.Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries);
            return parts;
        }

        public static bool IsUsbDevicePresent(string hwIdSubstr)
        {
            IntPtr hSet = NativeUsb.SetupDiGetClassDevsW(
                IntPtr.Zero,
                "USB",
                IntPtr.Zero,
                NativeUsb.DIGCF_PRESENT | NativeUsb.DIGCF_ALLCLASSES);
            if (hSet == NativeUsb.INVALID_HANDLE_VALUE) return false;

            try
            {
                NativeUsb.SP_DEVINFO_DATA devData = new NativeUsb.SP_DEVINFO_DATA();
                devData.cbSize = (uint)Marshal.SizeOf(typeof(NativeUsb.SP_DEVINFO_DATA));
                byte[] buf = new byte[2048];
                for (uint idx = 0; NativeUsb.SetupDiEnumDeviceInfo(hSet, idx, ref devData); idx++)
                {
                    uint regType, reqSize;
                    if (!NativeUsb.SetupDiGetDeviceRegistryPropertyW(
                        hSet, ref devData, NativeUsb.SPDRP_HARDWAREID,
                        out regType, buf, (uint)buf.Length, out reqSize))
                    {
                        continue;
                    }
                    string[] hwIds = ParseMultiSz(buf, Math.Min(reqSize, (uint)buf.Length));
                    foreach (string h in hwIds)
                    {
                        if (h.IndexOf(hwIdSubstr, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return true;
                        }
                    }
                }
            }
            finally
            {
                NativeUsb.SetupDiDestroyDeviceInfoList(hSet);
            }
            return false;
        }

        private static List<Guid> GetCandidateGuids(string hwIdSubstr, Guid fallbackGuid)
        {
            List<Guid> guids = new List<Guid>();
            IntPtr hSet = NativeUsb.SetupDiGetClassDevsW(
                IntPtr.Zero,
                "USB",
                IntPtr.Zero,
                NativeUsb.DIGCF_PRESENT | NativeUsb.DIGCF_ALLCLASSES);

            if (hSet != NativeUsb.INVALID_HANDLE_VALUE)
            {
                try
                {
                    NativeUsb.SP_DEVINFO_DATA devData = new NativeUsb.SP_DEVINFO_DATA();
                    devData.cbSize = (uint)Marshal.SizeOf(typeof(NativeUsb.SP_DEVINFO_DATA));
                    byte[] buf = new byte[2048];
                    for (uint idx = 0; NativeUsb.SetupDiEnumDeviceInfo(hSet, idx, ref devData); idx++)
                    {
                        uint regType, reqSize;
                        if (!NativeUsb.SetupDiGetDeviceRegistryPropertyW(
                            hSet, ref devData, NativeUsb.SPDRP_HARDWAREID,
                            out regType, buf, (uint)buf.Length, out reqSize))
                        {
                            continue;
                        }
                        bool match = false;
                        foreach (string h in ParseMultiSz(buf, Math.Min(reqSize, (uint)buf.Length)))
                        {
                            if (h.IndexOf(hwIdSubstr, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                match = true;
                                break;
                            }
                        }
                        if (!match) continue;

                        IntPtr hKey = NativeUsb.SetupDiOpenDevRegKey(
                            hSet, ref devData, NativeUsb.DICS_FLAG_GLOBAL, 0, NativeUsb.DIREG_DEV, NativeUsb.KEY_READ);
                        if (hKey != NativeUsb.INVALID_HANDLE_VALUE && hKey != IntPtr.Zero)
                        {
                            try
                            {
                                byte[] gBuf = new byte[1024];
                                uint gSize = (uint)gBuf.Length;
                                uint valType;
                                if (NativeUsb.RegQueryValueExW(hKey, "DeviceInterfaceGUIDs", IntPtr.Zero, out valType, gBuf, ref gSize) == 0)
                                {
                                    foreach (string gs in ParseMultiSz(gBuf, gSize))
                                    {
                                        Guid g;
                                        if (Guid.TryParse(gs.Trim(), out g) && !guids.Contains(g))
                                        {
                                            guids.Add(g);
                                        }
                                    }
                                }
                            }
                            finally
                            {
                                NativeUsb.RegCloseKey(hKey);
                            }
                        }
                    }
                }
                finally
                {
                    NativeUsb.SetupDiDestroyDeviceInfoList(hSet);
                }
            }

            if (!guids.Contains(fallbackGuid)) guids.Add(fallbackGuid);
            return guids;
        }

        public static string FindWinUsbDevicePath(string hwIdSubstr, Guid fallbackGuid)
        {
            string matchLower = hwIdSubstr.ToLowerInvariant();
            List<Guid> guids = GetCandidateGuids(hwIdSubstr, fallbackGuid);

            foreach (Guid g in guids)
            {
                Guid guidCopy = g;
                IntPtr hSet = NativeUsb.SetupDiGetClassDevsW(
                    ref guidCopy,
                    null,
                    IntPtr.Zero,
                    NativeUsb.DIGCF_PRESENT | NativeUsb.DIGCF_DEVICEINTERFACE);

                if (hSet == NativeUsb.INVALID_HANDLE_VALUE) continue;

                try
                {
                    NativeUsb.SP_DEVICE_INTERFACE_DATA ifData = new NativeUsb.SP_DEVICE_INTERFACE_DATA();
                    ifData.cbSize = (uint)Marshal.SizeOf(typeof(NativeUsb.SP_DEVICE_INTERFACE_DATA));
                    for (uint idx = 0; NativeUsb.SetupDiEnumDeviceInterfaces(hSet, IntPtr.Zero, ref guidCopy, idx, ref ifData); idx++)
                    {
                        uint reqSize = 0;
                        NativeUsb.SetupDiGetDeviceInterfaceDetailW(hSet, ref ifData, IntPtr.Zero, 0, out reqSize, IntPtr.Zero);
                        if (reqSize < 6) continue;

                        IntPtr detailBuf = Marshal.AllocHGlobal((int)reqSize);
                        try
                        {
                            Marshal.WriteInt32(detailBuf, 0, IntPtr.Size == 8 ? 8 : 6);
                            uint unused;
                            if (NativeUsb.SetupDiGetDeviceInterfaceDetailW(hSet, ref ifData, detailBuf, reqSize, out unused, IntPtr.Zero))
                            {
                                string devPath = Marshal.PtrToStringUni(new IntPtr(detailBuf.ToInt64() + 4));
                                if (!string.IsNullOrEmpty(devPath) && devPath.ToLowerInvariant().Contains(matchLower))
                                {
                                    return devPath;
                                }
                            }
                        }
                        finally
                        {
                            Marshal.FreeHGlobal(detailBuf);
                        }
                    }
                }
                finally
                {
                    NativeUsb.SetupDiDestroyDeviceInfoList(hSet);
                }
            }
            return null;
        }

        public static byte[] LoadFirmware(string customFwPath)
        {
            if (!string.IsNullOrEmpty(customFwPath))
            {
                return File.ReadAllBytes(customFwPath);
            }
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream("firmware.fw"))
            {
                if (s == null) throw new InvalidOperationException("Embedded resource 'firmware.fw' not found.");
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }

        private static void DfuGetStatus(WinUsbSession usb, out byte bStatus, out int pollMs, out byte bState)
        {
            byte[] data = new byte[6];
            int n = usb.ControlTransfer(0xA1, 3, 0, 0, data, 6);
            if (n < 6) throw new IOException("DFU_GETSTATUS returned " + n + " bytes.");
            bStatus = data[0];
            pollMs = data[1] | (data[2] << 8) | (data[3] << 16);
            bState = data[4];
        }

        private static void DfuClearStatus(WinUsbSession usb)
        {
            usb.ControlTransfer(0x21, 4, 0, 0, new byte[0], 0);
        }

        private static void WaitDfuState(WinUsbSession usb, byte targetState1, byte targetState2)
        {
            for (int i = 0; i < 200; i++)
            {
                byte st, state;
                int pollMs;
                DfuGetStatus(usb, out st, out pollMs, out state);
                if (st != 0) throw new IOException(string.Format("DFU error status bStatus={0}, bState={1}", st, state));
                if (state == targetState1 || state == targetState2) return;
                Thread.Sleep(pollMs > 0 ? pollMs : 1);
            }
            throw new System.TimeoutException("Timeout waiting for DFU state.");
        }

        private static ushort SendFirmwareBlocks(WinUsbSession usb, byte[] fwData, int xferSize, Action<string> log)
        {
            int total = fwData.Length;
            ushort blockNum = 0;
            int offset = 0;
            int nextPct = 25;

            while (offset < total)
            {
                int len = Math.Min(xferSize, total - offset);
                byte[] chunk = new byte[len];
                Buffer.BlockCopy(fwData, offset, chunk, 0, len);
                int sent = usb.ControlTransfer(0x21, 1, blockNum, 0, chunk, len);
                if (sent != len) throw new IOException(string.Format("Block {0}: sent {1}/{2}", blockNum, sent, len));
                WaitDfuState(usb, 5, 5);
                offset += len;
                blockNum++;

                double pct = offset * 100.0 / total;
                if (pct >= nextPct || offset == total)
                {
                    if (log != null) log(string.Format("DFU upload: {0}/{1} bytes ({2:F1}%)", offset, total, pct));
                    while (nextPct <= pct) nextPct += 25;
                }
            }
            return blockNum;
        }

        public static void BootDfu(byte[] fwData, Action<string> log)
        {
            string devPath = FindWinUsbDevicePath(HWID_DFU, FALLBACK_GUID_DFU);
            if (string.IsNullOrEmpty(devPath))
            {
                throw new InvalidOperationException("Khong tim thay WinUSB path cho VID_03FE&PID_0301.");
            }

            using (WinUsbSession usb = new WinUsbSession(devPath))
            {
                byte st, state;
                int pollMs;
                DfuGetStatus(usb, out st, out pollMs, out state);
                if (log != null) log(string.Format("DFU initial state: bStatus={0}, bState={1}", st, state));
                if (state == 10)
                {
                    DfuClearStatus(usb);
                    DfuGetStatus(usb, out st, out pollMs, out state);
                }

                int usedXfer = 4096;
                DateTime t0 = DateTime.UtcNow;
                ushort lastBlock;
                try
                {
                    lastBlock = SendFirmwareBlocks(usb, fwData, usedXfer, log);
                }
                catch (Exception ex)
                {
                    if (log != null) log("xfer=4096 failed (" + ex.Message + "), fallback xfer=1024...");
                    try
                    {
                        DfuGetStatus(usb, out st, out pollMs, out state);
                        if (state == 10) DfuClearStatus(usb);
                    }
                    catch { }
                    usedXfer = 1024;
                    t0 = DateTime.UtcNow;
                    lastBlock = SendFirmwareBlocks(usb, fwData, usedXfer, log);
                }

                double sec = (DateTime.UtcNow - t0).TotalSeconds;
                if (log != null) log(string.Format("Firmware transferred ({0}B, xfer={1}) in {2:F2}s. Manifest...", fwData.Length, usedXfer, sec));

                bool disconnected = false;
                try
                {
                    usb.ControlTransfer(0x21, 1, lastBlock, 0, new byte[0], 0);
                    WaitDfuState(usb, 2, 8);
                }
                catch
                {
                    disconnected = true;
                }

                if (!disconnected)
                {
                    try { usb.ControlTransfer(0x21, 0, 1000, 0, new byte[0], 0); }
                    catch { }
                }
                if (log != null) log("DFU boot complete.");
            }
        }

        private static byte[] BuildVdcmdHeader(byte cmdType, byte cmdId, uint addr, ushort length)
        {
            return new byte[]
            {
                0x96, 0xB4, 0x5A, 0x78,
                cmdType,
                cmdId,
                (byte)((addr >> 24) & 0xFF),
                (byte)(addr & 0xFF),
                (byte)((addr >> 8) & 0xFF),
                (byte)((addr >> 16) & 0xFF),
                (byte)(length & 0xFF),
                (byte)((length >> 8) & 0xFF)
            };
        }

        public static void VdcmdWrite(WinUsbSession usb, byte cmdType, byte cmdId, uint addr, byte[] payload)
        {
            byte[] p = payload ?? new byte[0];
            byte[] hdr = BuildVdcmdHeader(cmdType, cmdId, addr, (ushort)p.Length);
            byte[] pkt = new byte[hdr.Length + p.Length + 2];
            Buffer.BlockCopy(hdr, 0, pkt, 0, hdr.Length);
            if (p.Length > 0) Buffer.BlockCopy(p, 0, pkt, hdr.Length, p.Length);
            ushort crc = Crc16(pkt, 0, hdr.Length + p.Length);
            pkt[pkt.Length - 2] = (byte)(crc & 0xFF);
            pkt[pkt.Length - 1] = (byte)((crc >> 8) & 0xFF);

            int sent = usb.ControlTransfer(0x41, 0x45, 0, 2, pkt, pkt.Length);
            if (sent != pkt.Length) throw new IOException(string.Format("vdcmd_write sent {0}/{1}", sent, pkt.Length));
        }

        public static bool VdcmdRead(WinUsbSession usb, byte cmdType, byte cmdId, uint addr, ushort length, out byte[] payload)
        {
            payload = new byte[0];
            byte[] hdr = BuildVdcmdHeader(cmdType, cmdId, addr, length);
            byte[] reqPkt = new byte[hdr.Length + 2];
            Buffer.BlockCopy(hdr, 0, reqPkt, 0, hdr.Length);
            ushort crcOut = Crc16(hdr, 0, hdr.Length);
            reqPkt[hdr.Length] = (byte)(crcOut & 0xFF);
            reqPkt[hdr.Length + 1] = (byte)((crcOut >> 8) & 0xFF);

            usb.ControlTransfer(0x41, 0x45, 0, 2, reqPkt, reqPkt.Length);

            int expect = length + 14;
            byte[] resp = new byte[expect];
            int got = usb.ControlTransfer(0xC1, 0x44, 0, 2, resp, expect);
            if (got < 14) return false;

            ushort gotCrc = (ushort)(resp[got - 2] | (resp[got - 1] << 8));
            ushort expCrc = Crc16(resp, 0, got - 2);
            if (got > 14)
            {
                payload = new byte[got - 14];
                Buffer.BlockCopy(resp, 12, payload, 0, payload.Length);
            }
            return gotCrc == expCrc;
        }

        public static string GetWorkMode(WinUsbSession usb, out bool crcOk)
        {
            byte[] payload;
            crcOk = VdcmdRead(usb, 0x02, 0x93, 0, 32, out payload);
            int zero = Array.IndexOf(payload, (byte)0);
            int len = zero >= 0 ? zero : payload.Length;
            return Encoding.ASCII.GetString(payload, 0, len);
        }

        public static int? GetMicMode(WinUsbSession usb, out bool crcOk)
        {
            byte[] payload;
            crcOk = VdcmdRead(usb, 0x02, 0x98, 0, 1, out payload);
            if (payload.Length == 0) return null;
            return payload[0];
        }

        public static void SetWorkMode(WinUsbSession usb, int mode)
        {
            string json = "{\"mode\":" + mode + "}";
            byte[] ascii = Encoding.ASCII.GetBytes(json);
            int sum = 0;
            foreach (byte b in ascii) sum += b;
            byte[] payload = new byte[ascii.Length + 2];
            Buffer.BlockCopy(ascii, 0, payload, 0, ascii.Length);
            payload[ascii.Length] = 0x00;
            payload[ascii.Length + 1] = (byte)(sum & 0xFF);
            VdcmdWrite(usb, 0x02, 0xD3, 0, payload);
        }

        public static bool ApplyRuntimeConfig(int workMode, float autoVolDb, float volThresholdDb, int waitSec, Action<string> log)
        {
            DateTime deadline = DateTime.UtcNow.AddSeconds(waitSec);
            string ctrlPath = null;
            while (DateTime.UtcNow < deadline)
            {
                ctrlPath = FindWinUsbDevicePath(HWID_CTRL, FALLBACK_GUID_CTRL);
                if (!string.IsNullOrEmpty(ctrlPath)) break;
                Thread.Sleep(500);
            }
            if (string.IsNullOrEmpty(ctrlPath))
            {
                if (log != null) log("Timeout waiting for VID_5448&PID_1528&MI_02 WinUSB interface.");
                return false;
            }

            Thread.Sleep(1000);
            using (WinUsbSession usb = new WinUsbSession(ctrlPath))
            {
                SetWorkMode(usb, workMode);
                Thread.Sleep(250);
                bool wmOk, mmOk;
                string wm = GetWorkMode(usb, out wmOk);
                int? mm = GetMicMode(usb, out mmOk);
                if (log != null) log(string.Format("Applied workMode={0} -> readback='{1}' (crc_ok={2}), mic_mode={3} (crc_ok={4})", workMode, wm, wmOk, mm, mmOk));
            }

            if (autoVolDb >= -96.0f)
            {
                Thread.Sleep(600);
                CoreAudio.MicEndpointInfo v = CoreAudio.SetSmartIcVolumeDb(autoVolDb, true, volThresholdDb);
                if (v.Found && log != null)
                {
                    log(string.Format("CoreAudio '{0}': vol={1:F1}% ({2:F2} dB), mute={3}", v.FriendlyName, v.ScalarPercent, v.LevelDb, v.Muted));
                }
            }
            return true;
        }
    }

    internal sealed class TaihangService : ServiceBase
    {
        public const string SERVICE_NAME = "TaihangUsbMicService";
        private static readonly string LogDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "TaihangUsbMic");
        private static readonly string LogPath = Path.Combine(LogDir, "service.log");

        private Thread _worker;
        private volatile bool _stopping;

        public TaihangService()
        {
            ServiceName = SERVICE_NAME;
            CanStop = true;
            CanPauseAndContinue = false;
            AutoLog = true;
        }

        private static void WriteLog(string msg)
        {
            try
            {
                Directory.CreateDirectory(LogDir);
                FileInfo fi = new FileInfo(LogPath);
                if (fi.Exists && fi.Length > 262144)
                {
                    string bak = LogPath + ".bak";
                    if (File.Exists(bak)) File.Delete(bak);
                    File.Move(LogPath, bak);
                }
                string line = string.Format("[{0:yyyy-MM-dd HH:mm:ss}] {1}{2}", DateTime.Now, msg, Environment.NewLine);
                File.AppendAllText(LogPath, line, Encoding.UTF8);
            }
            catch { }
        }

        protected override void OnStart(string[] args)
        {
            _stopping = false;
            _worker = new Thread(RunLoop) { IsBackground = true };
            _worker.SetApartmentState(ApartmentState.MTA);
            _worker.Start();
        }

        protected override void OnStop()
        {
            _stopping = true;
            if (_worker != null && _worker.IsAlive)
            {
                _worker.Join(3000);
            }
            WriteLog("Service stopped.");
        }

        private void EnsureRuntimeDefaultOnStartup(Action<string> log)
        {
            try
            {
                if (TaihangCore.IsUsbDevicePresent(TaihangCore.HWID_DFU)) return;
                string ctrlPath = TaihangCore.FindWinUsbDevicePath(TaihangCore.HWID_CTRL, new Guid("0624FD4D-13CF-43E6-B097-677337C42896"));
                if (string.IsNullOrEmpty(ctrlPath)) return;

                using (WinUsbSession usb = new WinUsbSession(ctrlPath))
                {
                    bool ok;
                    string wm = TaihangCore.GetWorkMode(usb, out ok);
                    if (ok && wm.Contains("\"mode\":0"))
                    {
                        TaihangCore.SetWorkMode(usb, 1);
                        Thread.Sleep(200);
                        string wmAfter = TaihangCore.GetWorkMode(usb, out ok);
                        log("Startup detected runtime at mode 0 -> switched to " + wmAfter);
                    }
                }
                CoreAudio.MicEndpointInfo v = CoreAudio.SetSmartIcVolumeDb(20.0f, true, 10.0f);
                if (v.Found)
                {
                    log(string.Format("Startup CoreAudio check '{0}': {1:F1}% ({2:F2} dB), mute={3}", v.FriendlyName, v.ScalarPercent, v.LevelDb, v.Muted));
                }
            }
            catch (Exception ex)
            {
                log("Startup check note: " + ex.Message);
            }
        }

        public void RunLoop()
        {
            byte[] fwData;
            try
            {
                fwData = TaihangCore.LoadFirmware(null);
            }
            catch (Exception ex)
            {
                WriteLog("FATAL: cannot load embedded firmware: " + ex.Message);
                return;
            }

            WriteLog(string.Format("Service started (embedded firmware={0} bytes).", fwData.Length));
            EnsureRuntimeDefaultOnStartup(WriteLog);

            while (!_stopping)
            {
                try
                {
                    if (TaihangCore.IsUsbDevicePresent(TaihangCore.HWID_DFU))
                    {
                        WriteLog("Detected VID_03FE&PID_0301 (DFU mode) -> booting firmware...");
                        TaihangCore.BootDfu(fwData, WriteLog);
                        TaihangCore.ApplyRuntimeConfig(1, 20.0f, 10.0f, 12, WriteLog);
                        for (int i = 0; i < 6 && !_stopping; i++) Thread.Sleep(500);
                    }
                }
                catch (Exception ex)
                {
                    WriteLog("Error in boot cycle: " + ex.Message);
                    for (int i = 0; i < 4 && !_stopping; i++) Thread.Sleep(500);
                }

                for (int i = 0; i < 3 && !_stopping; i++) Thread.Sleep(500);
            }
        }
    }

    internal static class Program
    {
        private static void PrintHelp()
        {
            Console.WriteLine("TaihangMicService.exe - Driver Service & CLI cho Taihang USB Mic (03FE:0301 -> 5448:1528)");
            Console.WriteLine();
            Console.WriteLine("Tuy chon:");
            Console.WriteLine("  --status           Kiem tra thiet bi USB, WinUSB, workMode, mic_mode va CoreAudio");
            Console.WriteLine("  --boot [--fw PATH] Nap firmware DFU va tu dat workMode=1 + nang vol (+20dB neu <10dB)");
            Console.WriteLine("  --set-mode N       Dat workMode (0, 1, 2...) cho 5448:1528&MI_02");
            Console.WriteLine("  --set-vol DB       Dat am luong CoreAudio SmartIC theo dB (vd: 20.0) va bo mute");
            Console.WriteLine("  --watch            Chay theo doi truc tiep trong cua so console (Ctrl+C de dung)");
            Console.WriteLine("  --service          Chay o che do Windows Service");
            Console.WriteLine("  --help             Hien thi huong dan nay");
        }

        private static int RunStatus()
        {
            bool dfuPresent = TaihangCore.IsUsbDevicePresent(TaihangCore.HWID_DFU);
            bool ctrlPresent = TaihangCore.IsUsbDevicePresent(TaihangCore.HWID_CTRL);
            string dfuPath = TaihangCore.FindWinUsbDevicePath(TaihangCore.HWID_DFU, new Guid("2936301A-3B8C-405A-B641-2BDAB13983EF"));
            string ctrlPath = TaihangCore.FindWinUsbDevicePath(TaihangCore.HWID_CTRL, new Guid("0624FD4D-13CF-43E6-B097-677337C42896"));

            Console.WriteLine("=== TAIHANG USB MIC STATUS ===");
            Console.WriteLine(string.Format("  DFU  (03FE:0301)     : present={0}, winusb_path={1}", dfuPresent, dfuPath ?? "<none>"));
            Console.WriteLine(string.Format("  CTRL (5448:1528 MI02): present={0}, winusb_path={1}", ctrlPresent, ctrlPath ?? "<none>"));

            if (!string.IsNullOrEmpty(ctrlPath))
            {
                using (WinUsbSession usb = new WinUsbSession(ctrlPath))
                {
                    bool wmOk, mmOk;
                    string wm = TaihangCore.GetWorkMode(usb, out wmOk);
                    int? mm = TaihangCore.GetMicMode(usb, out mmOk);
                    Console.WriteLine(string.Format("  workMode (02 93)     : crc_ok={0}, val='{1}'", wmOk, wm));
                    Console.WriteLine(string.Format("  mic_mode (02 98)     : crc_ok={0}, val={1}", mmOk, mm.HasValue ? mm.Value.ToString() : "<none>"));
                }
            }

            CoreAudio.MicEndpointInfo ca = CoreAudio.GetSmartIcVolume();
            if (ca.Found)
            {
                Console.WriteLine(string.Format(
                    "  CoreAudio            : '{0}' | vol={1:F1}% ({2:F2} dB, range {3:F1}..{4:F1} dB), mute={5}",
                    ca.FriendlyName, ca.ScalarPercent, ca.LevelDb, ca.MinDb, ca.MaxDb, ca.Muted));
                Console.WriteLine(string.Format("  Endpoint ID          : {0}", ca.Id));
            }
            else
            {
                Console.WriteLine("  CoreAudio            : <khong tim thay endpoint 'SmartIC' dang active>");
            }
            return 0;
        }

        [STAThread]
        private static int Main(string[] args)
        {
            bool forceService = false;
            string cmd = null;
            string argVal = null;
            string fwPath = null;

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (a == "--service") forceService = true;
                else if (a == "--help" || a == "-h" || a == "/?") cmd = "help";
                else if (a == "--status") cmd = "status";
                else if (a == "--boot") cmd = "boot";
                else if (a == "--watch") cmd = "watch";
                else if (a == "--set-mode" && i + 1 < args.Length) { cmd = "set-mode"; argVal = args[++i]; }
                else if (a == "--set-vol" && i + 1 < args.Length) { cmd = "set-vol"; argVal = args[++i]; }
                else if (a == "--fw" && i + 1 < args.Length) { fwPath = args[++i]; }
                else
                {
                    Console.Error.WriteLine("Tham so khong hop le: " + a);
                    PrintHelp();
                    return 2;
                }
            }

            if (forceService || (!Environment.UserInteractive && cmd == null))
            {
                ServiceBase.Run(new TaihangService());
                return 0;
            }

            if (cmd == null || cmd == "help")
            {
                PrintHelp();
                return 0;
            }

            try
            {
                if (cmd == "status") return RunStatus();

                if (cmd == "boot")
                {
                    byte[] fw = TaihangCore.LoadFirmware(fwPath);
                    TaihangCore.BootDfu(fw, Console.WriteLine);
                    TaihangCore.ApplyRuntimeConfig(1, 20.0f, 10.0f, 12, Console.WriteLine);
                    return 0;
                }

                if (cmd == "set-mode")
                {
                    int mode = int.Parse(argVal, CultureInfo.InvariantCulture);
                    string ctrlPath = TaihangCore.FindWinUsbDevicePath(TaihangCore.HWID_CTRL, new Guid("0624FD4D-13CF-43E6-B097-677337C42896"));
                    if (string.IsNullOrEmpty(ctrlPath))
                    {
                        Console.Error.WriteLine("Khong tim thay 5448:1528&MI_02 WinUSB.");
                        return 1;
                    }
                    using (WinUsbSession usb = new WinUsbSession(ctrlPath))
                    {
                        TaihangCore.SetWorkMode(usb, mode);
                        Thread.Sleep(250);
                        bool ok;
                        string wm = TaihangCore.GetWorkMode(usb, out ok);
                        Console.WriteLine(string.Format("workMode (02 93): crc_ok={0}, val='{1}'", ok, wm));
                    }
                    return 0;
                }

                if (cmd == "set-vol")
                {
                    float db = float.Parse(argVal, CultureInfo.InvariantCulture);
                    CoreAudio.MicEndpointInfo v = CoreAudio.SetSmartIcVolumeDb(db, false, 0.0f);
                    if (!v.Found)
                    {
                        Console.Error.WriteLine("Khong tim thay CoreAudio endpoint 'SmartIC'.");
                        return 1;
                    }
                    Console.WriteLine(string.Format("CoreAudio '{0}': vol={1:F1}% ({2:F2} dB), mute={3}", v.FriendlyName, v.ScalarPercent, v.LevelDb, v.Muted));
                    return 0;
                }

                if (cmd == "watch")
                {
                    byte[] fw = TaihangCore.LoadFirmware(fwPath);
                    Console.WriteLine("Dang theo doi 03FE:0301 (Ctrl+C de dung)...");
                    while (true)
                    {
                        try
                        {
                            if (TaihangCore.IsUsbDevicePresent(TaihangCore.HWID_DFU))
                            {
                                Console.WriteLine("\n[PHAT HIEN] Thay 03FE:0301 -> dang nap DFU...");
                                TaihangCore.BootDfu(fw, Console.WriteLine);
                                TaihangCore.ApplyRuntimeConfig(1, 20.0f, 10.0f, 12, Console.WriteLine);
                                Thread.Sleep(3000);
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.Error.WriteLine("[WATCH ERROR] " + ex.Message);
                            Thread.Sleep(2000);
                        }
                        Thread.Sleep(1500);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[ERROR] " + ex.Message);
                return 1;
            }
            return 0;
        }
    }
}
