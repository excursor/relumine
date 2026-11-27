using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Relumine
{
    /// <summary>
    /// Path 1: the ASUS System Control Interface driver (\\.\ATKACPI), method DEVS on device
    /// 0x00050021 (keyboard backlight) – ASUS laptops with x86 CPUs (TUF, Vivobook, Zenbook).
    /// Linux asus-wmi does the same on resume (kbd_led_update: 0x80 | level).
    /// </summary>
    internal static class AsusAtk
    {
        const string DevicePath = @"\\.\ATKACPI";
        const uint IoctlAcpi = 0x0022240C;
        const uint Dsts = 0x53545344; // "DSTS" – read state
        const uint Devs = 0x53564544; // "DEVS" – set state
        public const uint KbdBacklight = 0x00050021;
        const uint PresenceBit = 0x00010000;

        static SafeFileHandle Open()
        {
            var h = Native.CreateFile(DevicePath, Native.GENERIC_READ | Native.GENERIC_WRITE,
                Native.FILE_SHARE_READ | Native.FILE_SHARE_WRITE, IntPtr.Zero, Native.OPEN_EXISTING,
                Native.FILE_ATTRIBUTE_NORMAL, IntPtr.Zero);
            if (h.IsInvalid)
            {
                int err = Marshal.GetLastWin32Error();
                h.Dispose();
                throw new Win32Exception(err);
            }
            return h;
        }

        /// <summary>Input buffer: method id, argument length (8), device id, value – all 32-bit little endian.</summary>
        static uint Call(uint method, uint arg0, uint arg1)
        {
            using (var h = Open())
            {
                var input = new byte[16];
                BitConverter.GetBytes(method).CopyTo(input, 0);
                BitConverter.GetBytes(8u).CopyTo(input, 4);
                BitConverter.GetBytes(arg0).CopyTo(input, 8);
                BitConverter.GetBytes(arg1).CopyTo(input, 12);
                var output = new byte[16];
                if (!Native.DeviceIoControl(h, IoctlAcpi, input, (uint)input.Length, output, (uint)output.Length, out _, IntPtr.Zero))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                return BitConverter.ToUInt32(output, 0);
            }
        }

        /// <summary>Raw backlight state (DSTS). Throws Win32Exception when the driver is missing.</summary>
        public static uint ReadRaw() => Call(Dsts, KbdBacklight, 0);

        public static bool IsPresent(uint raw) =>
            raw != 0xFFFFFFFE && raw != 0xFFFFFFFF && (raw & PresenceBit) != 0;

        /// <summary>Bits 0–2: level 0–3 (as in asus-wmi).</summary>
        public static int LevelOf(uint raw) => Math.Min(3, (int)(raw & 0x7F));

        /// <summary>Sets level 0–3. Returns the DEVS result (1 = OK).</summary>
        public static uint SetLevel(int level) => Call(Devs, KbdBacklight, 0x80u | (uint)(level & 0x7F));
    }

    /// <summary>
    /// Path 2: the ASUS keyboard controller seen as a HID device (VID 0B05) with feature report
    /// 0x5A – e.g. Zenbook A14/A16 on Snapdragon (I2C-HID) and ROG keyboards.
    /// Brightness command: 5A BA C5 C4 level – the one Linux hid-asus sends on resume.
    /// </summary>
    internal static class AsusHid
    {
        public const ushort AsusVid = 0x0B05;
        public const byte ReportId = 0x5A;

        internal sealed class Collection
        {
            public string Path;
            public ushort Pid;
            public ushort UsagePage;
            public ushort Usage;
            public int FeatureLength;
            public bool HasReport5A;  // feature report 0x5A – the one we use
            public bool HasOutput5A;  // diagnostics only
            public bool HasInput5A;   // diagnostics only
            public string Product;

            public bool IsTarget => HasReport5A && FeatureLength >= 5;

            static string YesNo(bool b) => b ? "yes" : "no";

            public override string ToString() =>
                $"PID {Pid:X4}, usage {UsagePage:X4}:{Usage:X4}, feature report {FeatureLength} B, " +
                $"report 0x5A: feature {YesNo(HasReport5A)}, output {YesNo(HasOutput5A)}, input {YesNo(HasInput5A)}" +
                (string.IsNullOrEmpty(Product) ? "" : $", \"{Product}\"");
        }

        /// <summary>Paths of all present HID interfaces.</summary>
        public static List<string> InterfacePaths()
        {
            Native.HidD_GetHidGuid(out Guid hidGuid);
            for (int attempt = 0; attempt < 5; attempt++)
            {
                int cr = Native.CM_Get_Device_Interface_List_Size(out int len, ref hidGuid, null, Native.CM_GET_DEVICE_INTERFACE_LIST_PRESENT);
                if (cr != Native.CR_SUCCESS)
                    throw new InvalidOperationException("CM_Get_Device_Interface_List_Size: code " + cr);
                var buffer = new char[Math.Max(len, 1)];
                cr = Native.CM_Get_Device_Interface_List(ref hidGuid, null, buffer, buffer.Length, Native.CM_GET_DEVICE_INTERFACE_LIST_PRESENT);
                if (cr == Native.CR_BUFFER_SMALL) continue; // the list grew in the meantime
                if (cr != Native.CR_SUCCESS)
                    throw new InvalidOperationException("CM_Get_Device_Interface_List: code " + cr);

                var paths = new List<string>();
                int start = 0;
                for (int i = 0; i < buffer.Length; i++)
                {
                    if (buffer[i] != '\0') continue;
                    if (i == start) break; // double zero = end of list
                    paths.Add(new string(buffer, start, i - start));
                    start = i + 1;
                }
                return paths;
            }
            throw new InvalidOperationException("The HID device list kept changing.");
        }

        /// <summary>All ASUS HID collections with their capabilities; errors go to errors (may be null).</summary>
        public static List<Collection> Scan(List<string> errors)
        {
            var result = new List<Collection>();
            foreach (var path in InterfacePaths())
            {
                try
                {
                    // Access 0 is enough to read the descriptors, even for keyboards owned by the system.
                    using (var h = Native.CreateFile(path, 0, Native.FILE_SHARE_READ | Native.FILE_SHARE_WRITE,
                               IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero))
                    {
                        if (h.IsInvalid) continue;
                        var attr = new Native.HIDD_ATTRIBUTES { Size = Marshal.SizeOf(typeof(Native.HIDD_ATTRIBUTES)) };
                        if (!Native.HidD_GetAttributes(h, ref attr) || attr.VendorID != AsusVid) continue;

                        var c = new Collection { Path = path, Pid = attr.ProductID };
                        if (Native.HidD_GetPreparsedData(h, out IntPtr pp))
                        {
                            try
                            {
                                if (Native.HidP_GetCaps(pp, out var caps) == Native.HIDP_STATUS_SUCCESS)
                                {
                                    c.UsagePage = caps.UsagePage;
                                    c.Usage = caps.Usage;
                                    c.FeatureLength = caps.FeatureReportByteLength;
                                    c.HasReport5A = HasReport(pp, Native.HidP_Feature, caps.NumberFeatureValueCaps, caps.NumberFeatureButtonCaps);
                                    c.HasOutput5A = HasReport(pp, Native.HidP_Output, caps.NumberOutputValueCaps, caps.NumberOutputButtonCaps);
                                    c.HasInput5A = HasReport(pp, Native.HidP_Input, caps.NumberInputValueCaps, caps.NumberInputButtonCaps);
                                }
                            }
                            finally
                            {
                                Native.HidD_FreePreparsedData(pp);
                            }
                        }
                        c.Product = ProductString(h);
                        result.Add(c);
                    }
                }
                catch (Exception e)
                {
                    errors?.Add(path + ": " + e.Message);
                }
            }
            return result;
        }

        public static List<Collection> Targets(List<string> errors) => Scan(errors).Where(c => c.IsTarget).ToList();

        /// <summary>Does the collection have a report with id 0x5A of the given type (input, output, feature)?</summary>
        static bool HasReport(IntPtr pp, int reportType, ushort valueCaps, ushort buttonCaps)
        {
            if (valueCaps > 0)
            {
                ushort n = valueCaps;
                var buf = new byte[n * Native.HidpCapsSize];
                if (Native.HidP_GetValueCaps(reportType, buf, ref n, pp) == Native.HIDP_STATUS_SUCCESS)
                    for (int i = 0; i < n; i++)
                        if (buf[i * Native.HidpCapsSize + Native.HidpCapsReportIdOffset] == ReportId) return true;
            }
            if (buttonCaps > 0)
            {
                ushort n = buttonCaps;
                var buf = new byte[n * Native.HidpCapsSize];
                if (Native.HidP_GetButtonCaps(reportType, buf, ref n, pp) == Native.HIDP_STATUS_SUCCESS)
                    for (int i = 0; i < n; i++)
                        if (buf[i * Native.HidpCapsSize + Native.HidpCapsReportIdOffset] == ReportId) return true;
            }
            return false;
        }

        static string ProductString(SafeFileHandle h)
        {
            var sb = new StringBuilder(128);
            return Native.HidD_GetProductString(h, sb, sb.Capacity * 2) ? sb.ToString().Trim() : "";
        }

        static SafeFileHandle OpenForWrite(string path)
        {
            var h = Native.CreateFile(path, Native.GENERIC_READ | Native.GENERIC_WRITE,
                Native.FILE_SHARE_READ | Native.FILE_SHARE_WRITE, IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
            if (!h.IsInvalid) return h;
            h.Dispose();
            h = Native.CreateFile(path, 0, Native.FILE_SHARE_READ | Native.FILE_SHARE_WRITE,
                IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
            if (!h.IsInvalid) return h;
            int err = Marshal.GetLastWin32Error();
            h.Dispose();
            throw new Win32Exception(err);
        }

        /// <summary>Sends the brightness command 5A BA C5 C4 level to one collection.</summary>
        public static void SetLevel(Collection c, int level)
        {
            var buf = new byte[c.FeatureLength];
            buf[0] = ReportId;
            buf[1] = 0xBA;
            buf[2] = 0xC5;
            buf[3] = 0xC4;
            buf[4] = (byte)level;
            using (var h = OpenForWrite(c.Path))
            {
                if (!Native.HidD_SetFeature(h, buf, buf.Length))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }
    }

    /// <summary>Combines both paths. Safe to call from several threads (operations run one at a time).</summary>
    internal sealed class Backlight
    {
        readonly object _gate = new object();
        List<AsusHid.Collection> _hidCache;
        DateTime _hidCacheUtc;
        volatile bool _hidStale;

        /// <summary>auto (both paths), atk or hid.</summary>
        public string Method = "auto";

        bool UseAtk => Method != "hid";
        bool UseHid => Method != "atk";

        internal sealed class Result
        {
            public bool Ok;
            public string Summary;
        }

        /// <summary>
        /// After waking, devices may get new paths – the HID list is rebuilt on the next update.
        /// No lock here, because the window thread calls it.
        /// </summary>
        public void InvalidateHid() => _hidStale = true;

        List<AsusHid.Collection> HidTargets()
        {
            if (_hidStale || _hidCache == null || (DateTime.UtcNow - _hidCacheUtc).TotalMinutes > 30)
            {
                _hidStale = false;
                _hidCache = AsusHid.Targets(null);
                _hidCacheUtc = DateTime.UtcNow;
            }
            return _hidCache;
        }

        public Result Set(int level)
        {
            lock (_gate)
            {
                var parts = new List<string>();
                bool ok = false;

                if (UseAtk)
                {
                    try
                    {
                        uint raw = AsusAtk.ReadRaw();
                        if (!AsusAtk.IsPresent(raw))
                        {
                            parts.Add("ATK: no backlight");
                        }
                        else
                        {
                            uint r = AsusAtk.SetLevel(level);
                            ok |= r == 1;
                            parts.Add(r == 1 ? "ATK OK" : $"ATK result 0x{r:X}");
                        }
                    }
                    catch (Win32Exception e) when (e.NativeErrorCode == 2 || e.NativeErrorCode == 3)
                    {
                        parts.Add("ATK: no driver");
                    }
                    catch (Exception e)
                    {
                        parts.Add("ATK: " + e.Message);
                    }
                }

                if (UseHid)
                {
                    try
                    {
                        var targets = HidTargets();
                        int done = 0;
                        string lastError = null;
                        foreach (var t in targets)
                        {
                            try
                            {
                                AsusHid.SetLevel(t, level);
                                done++;
                            }
                            catch (Exception e)
                            {
                                lastError = $"{t.Pid:X4}: {e.Message}";
                            }
                        }
                        if (targets.Count == 0) parts.Add("HID: no device");
                        else parts.Add($"HID {done}/{targets.Count}" + (lastError != null ? $" (error {lastError})" : ""));
                        if (done < targets.Count || targets.Count == 0) _hidCache = null;
                        ok |= done > 0;
                    }
                    catch (Exception e)
                    {
                        _hidCache = null;
                        parts.Add("HID: " + e.Message);
                    }
                }

                return new Result { Ok = ok, Summary = string.Join(", ", parts) };
            }
        }

        /// <summary>Level from ATK (0–3), or -1 when that path isn't available.</summary>
        public int ReadAtkLevel()
        {
            if (!UseAtk) return -1;
            lock (_gate)
            {
                try
                {
                    uint raw = AsusAtk.ReadRaw();
                    return AsusAtk.IsPresent(raw) ? AsusAtk.LevelOf(raw) : -1;
                }
                catch
                {
                    return -1;
                }
            }
        }

        /// <summary>Short description of the available paths for the menu, e.g. "HID ×1" or "ATK + HID ×1".</summary>
        public string Describe(out bool any)
        {
            var parts = new List<string>();
            lock (_gate)
            {
                if (UseAtk)
                {
                    try
                    {
                        if (AsusAtk.IsPresent(AsusAtk.ReadRaw())) parts.Add("ATK");
                    }
                    catch
                    {
                        // no ATK driver – normal on Snapdragon
                    }
                }
                if (UseHid)
                {
                    try
                    {
                        _hidCache = AsusHid.Targets(null);
                        _hidCacheUtc = DateTime.UtcNow;
                        if (_hidCache.Count > 0) parts.Add($"HID ×{_hidCache.Count}");
                    }
                    catch
                    {
                        _hidCache = null;
                    }
                }
            }
            any = parts.Count > 0;
            return any ? string.Join(" + ", parts) : "none";
        }
    }
}
