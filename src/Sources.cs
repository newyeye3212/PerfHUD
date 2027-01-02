using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Text.RegularExpressions;
using System.Net.NetworkInformation;
using LibreHardwareMonitor.Hardware;

namespace PerfHud
{
    public class HwReading
    {
        public int Type;          // HWiNFO SENSOR_READING_TYPE
        public int SensorIndex;
        public string SensorName;
        public string Label;
        public string Unit;
        public double Value;
    }

    public class GpuDeviceReading
    {
        public string Name = "";
        public double Temp = double.NaN, Hot = double.NaN, D3DLoad = double.NaN, Load = double.NaN;
        public double Clock = double.NaN, Power = double.NaN, Fan = double.NaN, FanPct = double.NaN;
        public double MemClock = double.NaN, MemTemp = double.NaN;
        public double VramUsedMb = double.NaN, VramTotalMb = double.NaN, RamPct = double.NaN;
        public int ReadingCount;
    }

    public class DiskDeviceReading
    {
        public string Name = "";
        public string ShortName = "";
        public double Temp = double.NaN;
        public int ReadingCount;
    }

    public class Snapshot
    {
        public const int MaxCores = 64;
        public string Source = "无";
        public string SourceDetail = "";
        public int ReadingCount;
        public double CpuTemp = double.NaN, CpuLoad = double.NaN, CpuClock = double.NaN, CpuPower = double.NaN;
        public double CpuVoltage = double.NaN;
        public double GpuTemp = double.NaN, GpuHot = double.NaN, GpuLoad = double.NaN, GpuClock = double.NaN, GpuPower = double.NaN, GpuFan = double.NaN;
        public double GpuVramUsedMb = double.NaN, GpuVramTotalMb = double.NaN, GpuRamPct = double.NaN;
        public double GpuMemClock = double.NaN, GpuFanPct = double.NaN, GpuMemTemp = double.NaN;
        public double GpuD3DLoad = double.NaN, GpuVramPct = double.NaN;
        public double CpuFan = double.NaN, Vcore = double.NaN;
        public double RamUsedMb, RamTotalMb, RamPct = double.NaN, RamTemp = double.NaN;
        public double DiskTemp = double.NaN, DiskBusy = double.NaN, DiskReadKBps = double.NaN, DiskWriteKBps = double.NaN;
        public double NetDownKBps = double.NaN, NetUpKBps = double.NaN;
        public List<HwReading> Readings = new List<HwReading>();
        // per physical core (index 0..CoreCount-1)
        public int CoreCount;
        public string CoreClockSource = "";
        public double[] CoreClock = NewCoreArray();
        public double[] CoreLoad = NewCoreArray();
        public double[] CoreTemp = NewCoreArray();
        static double[] NewCoreArray()
        {
            double[] a = new double[MaxCores];
            for (int i = 0; i < a.Length; i++) a[i] = double.NaN;
            return a;
        }
        public List<string> Extras = new List<string>();
        public string CpuName = "", GpuName = "";
        public List<GpuDeviceReading> Gpus = new List<GpuDeviceReading>();
        public List<DiskDeviceReading> Disks = new List<DiskDeviceReading>();
        public bool CpuTempValid = true;
    }

    public static class CoreTopology
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct SYSTEM_INFO { public ushort wProcessorArchitecture, wReserved; public uint dwPageSize; public IntPtr lpMinimumApplicationAddress, lpMaximumApplicationAddress; public IntPtr dwActiveProcessorMask; public uint dwNumberOfProcessors, dwProcessorType, dwAllocationGranularity; public ushort wProcessorLevel, wProcessorRevision; }
        [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern void GetSystemInfo(out SYSTEM_INFO si);
        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)] static extern bool GetLogicalProcessorInformationEx(int relationshipType, IntPtr buffer, ref uint length);

        static ulong[][] cached;
        static byte[] cachedClasses;

        /// <summary>EfficiencyClass per physical core (same order as GetPhysicalCoreMasks). Intel hybrid: higher = smaller core.</summary>
        public static byte[] GetCoreEfficiencyClasses()
        {
            GetPhysicalCoreMasks();
            return cachedClasses ?? new byte[0];
        }

        /// <summary>Returns one bitmask of logical processors per physical CPU core. Falls back to one logical per core.</summary>
        public static ulong[][] GetPhysicalCoreMasks()
        {
            if (cached != null) return cached;
            try
            {
                uint len = 0;
                GetLogicalProcessorInformationEx(0, IntPtr.Zero, ref len);
                if (len == 0) len = 4096;
                IntPtr buf = System.Runtime.InteropServices.Marshal.AllocHGlobal((int)len + 4096);
                try
                {
                    uint got = len + 4096;
                    if (GetLogicalProcessorInformationEx(0, buf, ref got))
                    {
                        List<ulong[]> list = new List<ulong[]>();
                        List<byte> clist = new List<byte>();
                        int off = 0;
                        int total = (int)got;
                        while (off + 8 <= total)
                        {
                            int rel = System.Runtime.InteropServices.Marshal.ReadInt32(buf, off);
                            int size = System.Runtime.InteropServices.Marshal.ReadInt32(buf, off + 4);
                            if (size <= 0) break;
                            if (rel == 0)
                            {
                                int groupCount = (ushort)System.Runtime.InteropServices.Marshal.ReadInt16(buf, off + 30);
                                List<ulong> masks = new List<ulong>();
                                for (int g = 0; g < groupCount; g++)
                                {
                                    int gm = off + 32 + g * 16;
                                    if (gm + 10 > off + size) break;
                                    int group = (ushort)System.Runtime.InteropServices.Marshal.ReadInt16(buf, gm + 8);
                                    ulong mask = (ulong)System.Runtime.InteropServices.Marshal.ReadInt64(buf, gm);
                                    if (group == 0 && mask != 0) masks.Add(mask);
                                }
                                if (masks.Count > 0) { list.Add(masks.ToArray()); clist.Add(System.Runtime.InteropServices.Marshal.ReadByte(buf, off + 9)); }
                            }
                            off += size;
                        }
                        if (list.Count > 0) { cached = list.ToArray(); cachedClasses = clist.ToArray(); return cached; }
                    }
                }
                finally { System.Runtime.InteropServices.Marshal.FreeHGlobal(buf); }
            }
            catch { }
            int n = Math.Min(64, Environment.ProcessorCount);
            ulong[][] fb = new ulong[n][];
            for (int i = 0; i < n; i++) fb[i] = new ulong[] { 1UL << i };
            cached = fb;
            cachedClasses = new byte[fb.Length];
            return cached;
        }

        public static int PhysicalCoreCount { get { return GetPhysicalCoreMasks().Length; } }
    }

    // ---------------------------------------------------------------------
    // Windows PDH per-logical-processor frequency fallback:
    //   freq(MHz) = "% Processor Performance" * base MHz / 100
    // Works on AMD/Intel without kernel drivers and reflects boost clocks.
    // ---------------------------------------------------------------------
    public class PdhCoreSource : IDisposable
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct PdhVal { public uint CStatus; public double DoubleValue; }
        [System.Runtime.InteropServices.DllImport("pdh.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern uint PdhOpenQuery(string src, IntPtr user, out IntPtr q);
        [System.Runtime.InteropServices.DllImport("pdh.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, EntryPoint = "PdhAddEnglishCounterW")] static extern uint PdhAddEnglishCounter(IntPtr q, string path, IntPtr user, out IntPtr counter);
        [System.Runtime.InteropServices.DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr q);
        [System.Runtime.InteropServices.DllImport("pdh.dll")] static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint fmt, out uint type, out PdhVal val);
        [System.Runtime.InteropServices.DllImport("pdh.dll")] static extern uint PdhCloseQuery(IntPtr q);

        IntPtr query;
        IntPtr[] perfCounters, loadCounters;
        int n;
        double baseMhz = 100;
        public readonly double[] LogicalClock = new double[64];
        public readonly double[] LogicalLoad = new double[64];
        readonly double[] lastClock = new double[64];
        readonly double[] lastLoad = new double[64];
        public bool IsOpen { get { return query != IntPtr.Zero; } }
        public string LastError = "";

        public bool Open()
        {
            Close();
            try
            {
                for (int i = 0; i < 64; i++) { lastClock[i] = double.NaN; lastLoad[i] = double.NaN; LogicalClock[i] = double.NaN; LogicalLoad[i] = double.NaN; }
                n = Math.Min(64, Environment.ProcessorCount);
                object mhz = Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "~MHz", 0);
                if (mhz is int && (int)mhz > 100) baseMhz = (int)mhz;
                IntPtr q;
                if (PdhOpenQuery(null, IntPtr.Zero, out q) != 0) { LastError = "PdhOpenQuery failed"; return false; }
                perfCounters = new IntPtr[n];
                loadCounters = new IntPtr[n];
                for (int i = 0; i < n; i++)
                {
                    uint a = PdhAddEnglishCounter(q, "\\Processor Information(0," + i + ")\\% Processor Performance", IntPtr.Zero, out perfCounters[i]);
                    uint b = PdhAddEnglishCounter(q, "\\Processor Information(0," + i + ")\\% Processor Time", IntPtr.Zero, out loadCounters[i]);
                    if (a != 0) perfCounters[i] = IntPtr.Zero;
                    if (b != 0) loadCounters[i] = IntPtr.Zero;
                }
                query = q;
                PdhCollectQueryData(query); // prime rate counters
                return true;
            }
            catch (Exception ex) { LastError = ex.Message; Close(); return false; }
        }

        public void Close()
        {
            if (query != IntPtr.Zero) { try { PdhCloseQuery(query); } catch { } query = IntPtr.Zero; }
        }
        public void Dispose() { Close(); }

        /// <summary>Collects a new sample. Returns true when at least one valid frequency reading was produced.</summary>
        public bool Update()
        {
            if (query == IntPtr.Zero) return false;
            if (PdhCollectQueryData(query) != 0) return false;
            for (int i = 0; i < n && i < 64; i++)
            {
                uint type; PdhVal v;
                if (perfCounters[i] != IntPtr.Zero && PdhGetFormattedCounterValue(perfCounters[i], 0x200, out type, out v) == 0 && v.CStatus == 0)
                {
                    double pct = v.DoubleValue;
                    // parked/idle cores may briefly report 0/invalid; keep the last good sample instead of flickering to --
                    if (pct > 0.5 && pct < 600) lastClock[i] = pct * baseMhz / 100.0;
                }
                if (loadCounters[i] != IntPtr.Zero && PdhGetFormattedCounterValue(loadCounters[i], 0x200, out type, out v) == 0 && v.CStatus == 0)
                {
                    double pct = v.DoubleValue;
                    if (pct >= 0 && pct <= 100.5) lastLoad[i] = Math.Min(100.0, pct);
                }
            }
            bool any = false;
            for (int i = 0; i < 64; i++)
            {
                LogicalClock[i] = lastClock[i];
                LogicalLoad[i] = lastLoad[i];
                if (!double.IsNaN(lastClock[i])) any = true;
            }
            return any;
        }
    }

    // ---------------------------------------------------------------------
    // Windows PDH disk throughput / busy fallback (physical disk _Total)
    // ---------------------------------------------------------------------
    public class PdhDiskSource : IDisposable
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        struct PdhVal { public uint CStatus; public double DoubleValue; }
        [System.Runtime.InteropServices.DllImport("pdh.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern uint PdhOpenQuery(string src, IntPtr user, out IntPtr q);
        [System.Runtime.InteropServices.DllImport("pdh.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, EntryPoint = "PdhAddEnglishCounterW")] static extern uint PdhAddEnglishCounter(IntPtr q, string path, IntPtr user, out IntPtr counter);
        [System.Runtime.InteropServices.DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr q);
        [System.Runtime.InteropServices.DllImport("pdh.dll")] static extern uint PdhGetFormattedCounterValue(IntPtr counter, uint fmt, out uint type, out PdhVal val);
        [System.Runtime.InteropServices.DllImport("pdh.dll")] static extern uint PdhCloseQuery(IntPtr q);

        IntPtr query, cRead, cWrite, cIdle;
        public bool IsOpen { get { return query != IntPtr.Zero; } }
        public double ReadKBps = double.NaN, WriteKBps = double.NaN, BusyPct = double.NaN;

        public bool Open()
        {
            Close();
            try
            {
                IntPtr q;
                if (PdhOpenQuery(null, IntPtr.Zero, out q) != 0) return false;
                IntPtr a, b, c;
                PdhAddEnglishCounter(q, "\\PhysicalDisk(_Total)\\Disk Read Bytes/sec", IntPtr.Zero, out a);
                PdhAddEnglishCounter(q, "\\PhysicalDisk(_Total)\\Disk Write Bytes/sec", IntPtr.Zero, out b);
                PdhAddEnglishCounter(q, "\\PhysicalDisk(_Total)\\% Idle Time", IntPtr.Zero, out c);
                cRead = a; cWrite = b; cIdle = c; query = q;
                PdhCollectQueryData(query);
                return true;
            }
            catch { Close(); return false; }
        }

        public void Close()
        {
            if (query != IntPtr.Zero) { try { PdhCloseQuery(query); } catch { } query = IntPtr.Zero; }
            cRead = cWrite = cIdle = IntPtr.Zero;
        }
        public void Dispose() { Close(); }

        double ReadOne(IntPtr c)
        {
            if (c == IntPtr.Zero) return double.NaN;
            uint type; PdhVal v;
            if (PdhGetFormattedCounterValue(c, 0x200, out type, out v) == 0 && v.CStatus == 0 && !double.IsNaN(v.DoubleValue) && !double.IsInfinity(v.DoubleValue))
                return v.DoubleValue;
            return double.NaN;
        }

        public bool Update()
        {
            if (query == IntPtr.Zero) return false;
            if (PdhCollectQueryData(query) != 0) return false;
            double r = ReadOne(cRead), w = ReadOne(cWrite), idle = ReadOne(cIdle);
            if (!double.IsNaN(r) && r >= 0) ReadKBps = r / 1024.0;
            if (!double.IsNaN(w) && w >= 0) WriteKBps = w / 1024.0;
            if (!double.IsNaN(idle)) { BusyPct = 100.0 - idle; if (BusyPct < 0) BusyPct = 0; if (BusyPct > 100) BusyPct = 100; }
            return true;
        }
    }

    // ---------------------------------------------------------------------
    // Windows PDH per-process GPU "3D" engine utilization ("GPU Engine" counter set).
    // RTSS also attaches to video players / browsers / cloud-drive players that present
    // fullscreen video through D3D — but those only use the Video Decode / Copy engines,
    // not the 3D engine. This probe tells a real game (busy 3D engine) apart from them.
    // ---------------------------------------------------------------------
    public class GpuEngineProbe : IDisposable
    {
        // PDH_FMT_COUNTERVALUE_ITEM_W on x64 = 24 bytes:
        //   offset 0  LPWSTR szName
        //   offset 8  DWORD CStatus (+4 padding)
        //   offset 16 union { double doubleValue; ... }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit, Size = 24)]
        struct PdhFmtItem { [System.Runtime.InteropServices.FieldOffset(0)] public IntPtr szName; [System.Runtime.InteropServices.FieldOffset(16)] public double DoubleValue; }
        [System.Runtime.InteropServices.DllImport("pdh.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern uint PdhOpenQuery(string src, IntPtr user, out IntPtr q);
        [System.Runtime.InteropServices.DllImport("pdh.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, EntryPoint = "PdhAddEnglishCounterW")] static extern uint PdhAddEnglishCounter(IntPtr q, string path, IntPtr user, out IntPtr counter);
        [System.Runtime.InteropServices.DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr q);
        [System.Runtime.InteropServices.DllImport("pdh.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern uint PdhGetFormattedCounterArrayW(IntPtr counter, uint fmt, ref uint bufSize, out uint itemCount, IntPtr itemBuffer);
        [System.Runtime.InteropServices.DllImport("pdh.dll")] static extern uint PdhCloseQuery(IntPtr q);

        const uint ERROR_MORE_DATA = 0x800007D2;
        IntPtr query, counter, buffer;
        uint bufferSize;
        public bool IsOpen { get { return query != IntPtr.Zero && counter != IntPtr.Zero; } }
        public bool LastOk;
        /// <summary>pid -> summed 3D engine utilization (%) of the last sample</summary>
        public readonly Dictionary<int, double> Pid3d = new Dictionary<int, double>();

        public bool Open()
        {
            Close();
            try
            {
                IntPtr q, c;
                if (PdhOpenQuery(null, IntPtr.Zero, out q) != 0) return false;
                uint r = PdhAddEnglishCounter(q, "\\GPU Engine(*)\\Utilization Percentage", IntPtr.Zero, out c);
                if (r != 0) { PdhCloseQuery(q); return false; }
                query = q; counter = c;
                PdhCollectQueryData(query); // prime rate counter
                return true;
            }
            catch { Close(); return false; }
        }

        public void Close()
        {
            if (buffer != IntPtr.Zero) { try { System.Runtime.InteropServices.Marshal.FreeHGlobal(buffer); } catch { } buffer = IntPtr.Zero; bufferSize = 0; }
            if (query != IntPtr.Zero) { try { PdhCloseQuery(query); } catch { } query = IntPtr.Zero; }
            counter = IntPtr.Zero;
            LastOk = false;
        }
        public void Dispose() { Close(); }

        static int ParsePid(string instance)
        {
            if (string.IsNullOrEmpty(instance)) return 0;
            int i = instance.IndexOf("pid_", StringComparison.OrdinalIgnoreCase);
            if (i < 0) return 0;
            i += 4;
            int v = 0, digits = 0;
            while (i < instance.Length && instance[i] >= '0' && instance[i] <= '9')
            {
                v = v * 10 + (instance[i] - '0');
                i++; digits++;
            }
            return digits > 0 ? v : 0;
        }

        /// <summary>Collect one sample. Returns true when at least one GPU Engine instance was parsed.</summary>
        public bool Update()
        {
            Pid3d.Clear();
            if (query == IntPtr.Zero || counter == IntPtr.Zero) { LastOk = false; return false; }
            if (PdhCollectQueryData(query) != 0) { LastOk = false; return false; }
            uint size = bufferSize, count;
            uint r = PdhGetFormattedCounterArrayW(counter, 0x200, ref size, out count, buffer);
            if (r == ERROR_MORE_DATA || buffer == IntPtr.Zero || size > bufferSize)
            {
                if (buffer != IntPtr.Zero) { System.Runtime.InteropServices.Marshal.FreeHGlobal(buffer); buffer = IntPtr.Zero; }
                bufferSize = Math.Max(size, (uint)(96 * 1024));
                buffer = System.Runtime.InteropServices.Marshal.AllocHGlobal((int)bufferSize);
                size = bufferSize;
                r = PdhGetFormattedCounterArrayW(counter, 0x200, ref size, out count, buffer);
            }
            if (r != 0) { LastOk = false; return false; }
            int itemSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(PdhFmtItem));
            bool any = false;
            for (uint i = 0; i < count; i++)
            {
                IntPtr p = new IntPtr(buffer.ToInt64() + (long)i * itemSize);
                PdhFmtItem it = (PdhFmtItem)System.Runtime.InteropServices.Marshal.PtrToStructure(p, typeof(PdhFmtItem));
                if (it.szName == IntPtr.Zero) continue;
                string nm = System.Runtime.InteropServices.Marshal.PtrToStringUni(it.szName);
                if (string.IsNullOrEmpty(nm)) continue;
                if (nm.IndexOf("engtype_3d", StringComparison.OrdinalIgnoreCase) < 0) continue;
                int pid = ParsePid(nm);
                if (pid <= 0) continue;
                double v = (it.DoubleValue > 0 && !double.IsNaN(it.DoubleValue) && !double.IsInfinity(it.DoubleValue)) ? it.DoubleValue : 0;
                double cur;
                Pid3d.TryGetValue(pid, out cur);
                Pid3d[pid] = cur + v;
                any = true;
            }
            LastOk = any;
            return any;
        }
    }

    // ---------------------------------------------------------------------
    // HWiNFO64 shared memory ("Global\HWiNFO_SENS_SM2", struct pack(1))
    // ---------------------------------------------------------------------
    public class HwInfoSource : IDisposable
    {
        const string MapName = "Global\\HWiNFO_SENS_SM2";
        const string MutexName = "Global\\HWiNFO_SM2_MUTEX";
        IntPtr hMap = IntPtr.Zero, pView = IntPtr.Zero, hMutex = IntPtr.Zero;
        int sensorOff, sensorSize, sensorCnt, readingOff, readingSize, readingCnt;
        public bool IsOpen { get { return pView != IntPtr.Zero; } }
        public long PollTime;
        // v2.37: cache static sensor/reading metadata so 10Hz sampling only reads the double values
        readonly byte[] strBuf = new byte[256];
        string[] cachedSensorNames;
        int cachedMetaReadings = -1;
        int[] metaType;
        int[] metaSIdx;
        string[] metaLabel;
        string[] metaUnit;
        string[] metaSensorName;

        void ResetCache()
        {
            cachedSensorNames = null;
            cachedMetaReadings = -1;
            metaType = null; metaSIdx = null; metaLabel = null; metaUnit = null; metaSensorName = null;
        }

        public bool TryOpen()
        {
            if (IsOpen) { Close(); }
            hMap = Native.OpenFileMapping(0x0004, false, MapName);
            if (hMap == IntPtr.Zero) return false;
            pView = Native.MapViewOfFile(hMap, 0x0004, 0, 0, UIntPtr.Zero);
            if (pView == IntPtr.Zero) { Native.CloseHandle(hMap); hMap = IntPtr.Zero; return false; }
            int sig = Marshal_ReadInt32(0);
            if (sig != unchecked((int)0x53695748)) // 'HWiS'
            {
                Close();
                return false;
            }
            sensorOff = Marshal_ReadInt32(20);
            sensorSize = Marshal_ReadInt32(24);
            sensorCnt = Marshal_ReadInt32(28);
            readingOff = Marshal_ReadInt32(32);
            readingSize = Marshal_ReadInt32(36);
            readingCnt = Marshal_ReadInt32(40);
            if (sensorSize < 264 || readingSize < 316 || sensorCnt <= 0 || sensorCnt > 4096 || readingCnt < 0 || readingCnt > 200000)
            {
                Close();
                return false;
            }
            hMutex = Native.OpenMutex(0x00100001 /* SYNCHRONIZE | MUTEX_MODIFY_STATE */, false, MutexName);
            return true;
        }

        public void Close()
        {
            ResetCache();
            if (hMutex != IntPtr.Zero) { Native.CloseHandle(hMutex); hMutex = IntPtr.Zero; }
            if (pView != IntPtr.Zero) { Native.UnmapViewOfFile(pView); pView = IntPtr.Zero; }
            if (hMap != IntPtr.Zero) { Native.CloseHandle(hMap); hMap = IntPtr.Zero; }
        }

        public void Dispose() { Close(); }

        int Marshal_ReadInt32(int off) { return System.Runtime.InteropServices.Marshal.ReadInt32(pView, off); }

        string ReadStr(int off, int max)
        {
            if (max > strBuf.Length) max = strBuf.Length;
            System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(pView, off), strBuf, 0, max);
            int n = 0;
            while (n < max && strBuf[n] != 0) n++;
            if (n == 0) return "";
            return Encoding.Default.GetString(strBuf, 0, n).Trim();
        }

        public List<HwReading> ReadAll()
        {
            if (!IsOpen) return new List<HwReading>();
            bool locked = false;
            if (hMutex != IntPtr.Zero)
            {
                uint w = Native.WaitForSingleObject(hMutex, 30);
                if (w == 0 || w == 0x80) locked = (w == 0); // WAIT_OBJECT_0 | WAIT_ABANDONED
            }
            try
            {
                PollTime = System.Runtime.InteropServices.Marshal.ReadInt64(pView, 12);
                int n = readingCnt;
                if (cachedSensorNames == null || cachedSensorNames.Length != sensorCnt)
                {
                    cachedSensorNames = new string[sensorCnt];
                    for (int i = 0; i < sensorCnt; i++)
                    {
                        int e = sensorOff + i * sensorSize;
                        string nm = ReadStr(e + 136, 128);
                        if (nm.Length == 0) nm = ReadStr(e + 8, 128);
                        cachedSensorNames[i] = nm;
                    }
                }
                if (cachedMetaReadings != n || metaLabel == null)
                {
                    cachedMetaReadings = n;
                    metaType = new int[n]; metaSIdx = new int[n]; metaLabel = new string[n]; metaUnit = new string[n]; metaSensorName = new string[n];
                    for (int i = 0; i < n; i++)
                    {
                        int e = readingOff + i * readingSize;
                        metaType[i] = System.Runtime.InteropServices.Marshal.ReadInt32(pView, e + 0);
                        int sIdx = System.Runtime.InteropServices.Marshal.ReadInt32(pView, e + 4);
                        metaSIdx[i] = sIdx;
                        string label = ReadStr(e + 140, 128);
                        if (label.Length == 0) label = ReadStr(e + 12, 128);
                        metaLabel[i] = label;
                        metaUnit[i] = ReadStr(e + 268, 16);
                        metaSensorName[i] = (sIdx >= 0 && sIdx < cachedSensorNames.Length) ? cachedSensorNames[sIdx] : "";
                    }
                }
                List<HwReading> list = new List<HwReading>(n);
                for (int i = 0; i < n; i++)
                {
                    int e = readingOff + i * readingSize;
                    double val = BitConverter.Int64BitsToDouble(System.Runtime.InteropServices.Marshal.ReadInt64(pView, e + 284));
                    if (double.IsNaN(val) || double.IsInfinity(val)) continue;
                    HwReading r = new HwReading();
                    r.Type = metaType[i]; r.SensorIndex = metaSIdx[i]; r.Label = metaLabel[i]; r.Unit = metaUnit[i]; r.SensorName = metaSensorName[i]; r.Value = val;
                    list.Add(r);
                }
                return list;
            }
            catch { return new List<HwReading>(); }
            finally
            {
                if (locked) Native.ReleaseMutex(hMutex);
            }
        }
    }

    // ---------------------------------------------------------------------
    // LibreHardwareMonitor fallback (GPU via NVAPI + RAM; CPU needs driver)
    // ---------------------------------------------------------------------
    public class LhmSource : IDisposable
    {
        Computer comp;
        public bool Opened;
        public string LastError = "";
        DateTime lastOpenTry = DateTime.MinValue;

        public bool EnsureOpen()
        {
            if (Opened) return true;
            if ((DateTime.Now - lastOpenTry).TotalSeconds < 20) return false;
            lastOpenTry = DateTime.Now;
            try
            {
                Computer c = new Computer();
                c.IsCpuEnabled = true;
                c.IsGpuEnabled = true;
                c.IsMemoryEnabled = true;
                c.IsMotherboardEnabled = true;
                c.Open();
                comp = c;
                Opened = true;
                LastError = "";
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.GetType().Name + ": " + ex.Message;
                Opened = false;
                return false;
            }
        }

        public void Close()
        {
            if (comp != null)
            {
                try { comp.Close(); } catch { }
                comp = null;
            }
            Opened = false;
        }

        public void Dispose() { Close(); }

        static double V(ISensor s)
        {
            if (s == null || !s.Value.HasValue) return double.NaN;
            return s.Value.Value;
        }

        static double NaNDef() { return double.NaN; }

        public void Fill(Snapshot snap)
        {
            if (!Opened || comp == null) return;
            double ramUsedDataGb = double.NaN, ramUsedPct = double.NaN;
            int logN = Math.Min(64, Environment.ProcessorCount);
            double[] logLoad = new double[64], logClock = new double[64], logTemp = new double[64];
            for (int i = 0; i < 64; i++) { logLoad[i] = double.NaN; logClock[i] = double.NaN; logTemp[i] = double.NaN; }
            foreach (IHardware hw in comp.Hardware)
            {
                try { hw.Update(); } catch { continue; }
                string hwType = hw.HardwareType.ToString();
                ISensor[] sensors = hw.Sensors;
                if (hwType == "Cpu")
                {
                    if (snap.CpuName.Length == 0) snap.CpuName = hw.Name;
                    ISensor temp = null, tdie = null, load = null, power = null;
                    foreach (ISensor s in sensors)
                    {
                        string st = s.SensorType.ToString();
                        string nm = s.Name.ToLowerInvariant();
                        double sv = V(s);
                        if (st == "Temperature")
                        {
                            if (nm.Contains("tctl/tdie") || nm.Contains("tctl")) { if (sv > 0) tdie = s; }
                            else if (nm.Contains("package") || nm.Contains("core average") || nm.Contains("core max")) { if (sv > 0 && temp == null) temp = s; }
                            else
                            {
                                Match mt = Regex.Match(s.Name, @"^Core\s*#?\s*(\d+)$", RegexOptions.IgnoreCase);
                                if (mt.Success) { int idx = int.Parse(mt.Groups[1].Value) - 1; if (idx >= 0 && idx < 64 && sv > 0) logTemp[idx] = sv; }
                            }
                        }
                        else if (st == "Load")
                        {
                            if (nm.Contains("cpu total") || nm == "cpu total") load = s;
                            else
                            {
                                Match ml = Regex.Match(s.Name, @"^CPU\s+Core\s*#\s*(\d+)$", RegexOptions.IgnoreCase);
                                if (ml.Success) { int idx = int.Parse(ml.Groups[1].Value) - 1; if (idx >= 0 && idx < 64 && !double.IsNaN(sv)) logLoad[idx] = sv; }
                            }
                        }
                        else if (st == "Power" && nm.Contains("package")) power = s;
                        else if (st == "Clock")
                        {
                            Match mc = Regex.Match(s.Name, @"^Core\s*#\s*(\d+)$", RegexOptions.IgnoreCase);
                            if (mc.Success) { int idx = int.Parse(mc.Groups[1].Value) - 1; if (idx >= 0 && idx < 64 && sv > 0) logClock[idx] = sv; }
                        }
                    }
                    if (tdie != null) snap.CpuTemp = V(tdie); else if (temp != null) snap.CpuTemp = V(temp);
                    if (load != null) snap.CpuLoad = V(load);
                    if (power != null) snap.CpuPower = V(power);
                }
                else if (hwType == "GpuNvidia" || hwType == "GpuAmd" || hwType == "GpuIntel")
                {
                    if (snap.GpuName.Length == 0) snap.GpuName = hw.Name;
                    double vramUsed = double.NaN, vramTotal = double.NaN;
                    ISensor fan = null;
                    foreach (ISensor s in sensors)
                    {
                        string st = s.SensorType.ToString();
                        string nm = s.Name.ToLowerInvariant();
                        double v = V(s);
                        if (double.IsNaN(v)) continue;
                        if (st == "Temperature")
                        {
                            if (nm.Contains("hot spot")) snap.GpuHot = v;
                            else if (nm.Contains("memory junction") || nm.Contains("vram") || nm.Contains("memory"))
                            {
                                if (v > 0 && v < 150 && double.IsNaN(snap.GpuMemTemp)) snap.GpuMemTemp = v;
                            }
                            else if (nm.Contains("core") || nm.Contains("gpu")) { if (double.IsNaN(snap.GpuTemp)) snap.GpuTemp = v; }
                        }
                        else if (st == "Load" && (nm.Contains("core") || nm.Contains("gpu"))) { if (double.IsNaN(snap.GpuLoad)) snap.GpuLoad = v; }
                        else if (st == "Clock" && nm.Contains("core")) { if (double.IsNaN(snap.GpuClock)) snap.GpuClock = v; }
                        else if (st == "Clock" && nm.Contains("memory")) { if (double.IsNaN(snap.GpuMemClock) && v > 0) snap.GpuMemClock = v; }
                        else if (st == "Control" && nm.Contains("fan")) { if (double.IsNaN(snap.GpuFanPct) && v >= 0 && v <= 100) snap.GpuFanPct = v; }
                        else if (st == "Power" && (nm.Contains("gpu") || nm.Contains("package") || nm.Contains("core"))) { if (double.IsNaN(snap.GpuPower)) snap.GpuPower = v; }
                        else if (st == "Fan") { if (fan == null) fan = s; }
                        else if (nm.Contains("memory used")) vramUsed = v;
                        else if (nm.Contains("memory total")) vramTotal = v;
                    }
                    if (fan != null) snap.GpuFan = V(fan);
                    if (!double.IsNaN(vramUsed))
                    {
                        snap.GpuVramUsedMb = vramUsed;
                        if (!double.IsNaN(vramTotal)) snap.GpuVramTotalMb = vramTotal;
                    }
                    if (double.IsNaN(snap.GpuRamPct) && !double.IsNaN(snap.GpuVramUsedMb) && !double.IsNaN(snap.GpuVramTotalMb) && snap.GpuVramTotalMb > 0)
                        snap.GpuRamPct = 100.0 * snap.GpuVramUsedMb / snap.GpuVramTotalMb;
                    snap.GpuVramPct = snap.GpuRamPct;
                }
                else if (hwType == "Memory")
                {
                    foreach (ISensor s in sensors)
                    {
                        string st = s.SensorType.ToString();
                        string nm = s.Name.ToLowerInvariant();
                        double v = V(s);
                        if (double.IsNaN(v)) continue;
                        if (st == "Load" && nm.Contains("memory")) ramUsedPct = v;
                        else if (nm.Contains("memory used") && (st == "Data" || st == "SmallData")) ramUsedDataGb = v;
                    }
                }
            }
            // aggregate logical LHM sensors into physical cores
            AggregateLogical(snap, logClock, logLoad, logTemp, true);
            if (snap.CoreClockSource.Length == 0)
            {
                for (int k = 0; k < snap.CoreCount && k < Snapshot.MaxCores; k++)
                    if (!double.IsNaN(snap.CoreClock[k])) { snap.CoreClockSource = "LHM"; break; }
            }
            if (!double.IsNaN(snap.CpuVoltage) && double.IsNaN(snap.Vcore)) snap.Vcore = snap.CpuVoltage;
        }

        /// <summary>Aggregates per-logical-processor arrays into physical cores using topology masks.</summary>
        internal static void AggregateLogical(Snapshot snap, double[] logClock, double[] logLoad, double[] logTemp, bool overwrite)
        {
            ulong[][] masks = CoreTopology.GetPhysicalCoreMasks();
            if (snap.CoreCount < masks.Length) snap.CoreCount = masks.Length;
            for (int k = 0; k < masks.Length && k < Snapshot.MaxCores; k++)
            {
                double maxClk = double.NaN, sumLoad = 0; int cntLoad = 0;
                double sumTemp = 0; int cntTemp = 0;
                for (int g = 0; g < masks[k].Length; g++)
                {
                    ulong mask = masks[k][g];
                    for (int t = 0; t < 64; t++)
                    {
                        if ((mask & (1UL << t)) == 0) continue;
                        if (t >= logClock.Length) continue;
                        double c = logClock[t];
                        if (!double.IsNaN(c) && c > 0) { if (double.IsNaN(maxClk) || c > maxClk) maxClk = c; }
                        double l = logLoad[t];
                        if (!double.IsNaN(l)) { sumLoad += l; cntLoad++; }
                        if (logTemp != null)
                        {
                            double tp = logTemp[t];
                            if (!double.IsNaN(tp) && tp > 0) { sumTemp += tp; cntTemp++; }
                        }
                    }
                }
                if (!double.IsNaN(maxClk) && (overwrite || double.IsNaN(snap.CoreClock[k]))) snap.CoreClock[k] = maxClk;
                if (cntLoad > 0 && (overwrite || double.IsNaN(snap.CoreLoad[k]))) snap.CoreLoad[k] = sumLoad / cntLoad;
                if (cntTemp > 0 && (overwrite || double.IsNaN(snap.CoreTemp[k]))) snap.CoreTemp[k] = sumTemp / cntTemp;
            }
        }
    }

    // ---------------------------------------------------------------------
    // Auto mapping of HWiNFO readings -> Snapshot
    // ---------------------------------------------------------------------
    public static class SensorMapper
    {
        static bool ContainsAny(string s, params string[] keys)
        {
            for (int i = 0; i < keys.Length; i++) if (s.IndexOf(keys[i], StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        static HwReading PickByLabel(List<HwReading> list, int type, params string[] keys)
        {
            for (int k = 0; k < keys.Length; k++)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    HwReading r = list[i];
                    if (type >= 0 && r.Type != type) continue;
                    if (r.Label.IndexOf(keys[k], StringComparison.OrdinalIgnoreCase) >= 0) return r;
                }
            }
            return null;
        }

        static string MostCommonSensor(List<HwReading> list)
        {
            string best = ""; int bestN = 0;
            for (int i = 0; i < list.Count; i++)
            {
                string s = list[i].SensorName;
                if (string.IsNullOrEmpty(s)) continue;
                int n = 0;
                for (int j = 0; j < list.Count; j++) if (list[j].SensorName == s) n++;
                if (n > bestN) { bestN = n; best = s; }
            }
            return best;
        }

        public static void FillFromHwInfo(Snapshot snap, List<HwReading> all, string[] extraKeys)
        {
            snap.ReadingCount = all.Count;
            snap.Readings = all;
            snap.Source = "HWiNFO";
            List<HwReading> cpu = new List<HwReading>();
            List<HwReading> gpu = new List<HwReading>();
            for (int i = 0; i < all.Count; i++)
            {
                HwReading r = all[i];
                string sn = r.SensorName;
                if (ContainsAny(sn, "CPU [#", "CPU Package", "Ryzen", "Core i", "Intel Core", "AMD Ryzen", "Processor")) cpu.Add(r);
                else if (ContainsAny(sn, "RTX", "GeForce", "Radeon", "Arc ", "GPU [#", "NVIDIA")) gpu.Add(r);
            }
            if (cpu.Count == 0 || gpu.Count == 0)
            {
                // relax: any sensor with matching labels
                for (int i = 0; i < all.Count; i++)
                {
                    HwReading r = all[i];
                    if (r.Label.IndexOf("GPU", StringComparison.OrdinalIgnoreCase) >= 0 && !ContainsAny(r.SensorName, "CPU", "Ryzen")) { if (!gpu.Contains(r)) gpu.Add(r); }
                    else if (r.Type == 1 && ContainsAny(r.Label, "Tctl", "CPU Package")) { if (!cpu.Contains(r)) cpu.Add(r); }
                }
            }
            if (cpu.Count > 0) snap.CpuName = MostCommonSensor(cpu);
            if (gpu.Count > 0) snap.GpuName = MostCommonSensor(gpu);

            // ---- CPU ----
            HwReading r0 = PickByLabel(cpu, 1, "CPU (Tctl/Tdie)", "Tctl/Tdie", "CPU Package", "Package Temperature", "Core Max", "CPU Temperature", "CPU 封装", "外壳");
            if (r0 == null) r0 = PickByLabel(cpu, 1, "CCD1 (Tdie)", "CCD", "Core");
            if (r0 != null && r0.Value > 0) snap.CpuTemp = r0.Value;
            r0 = PickByLabel(cpu, 7, "Total CPU Usage", "CPU Total Usage", "Total Usage", "CPU Usage", "CPU 总使用率", "总使用率");
            if (r0 != null) snap.CpuLoad = r0.Value;
            double clkMax = double.NaN;
            r0 = PickByLabel(cpu, 5, "CPU Package Power", "Package Power", "CPU Package Power", "CPU 封装功率", "CPU PPT", "PPT");
            if (r0 == null)
            {
                double pmax = double.NaN;
                for (int i = 0; i < cpu.Count; i++) if (cpu[i].Type == 5 && cpu[i].Value > pmax) pmax = cpu[i].Value;
                if (!double.IsNaN(pmax)) snap.CpuPower = pmax;
            }
            else snap.CpuPower = r0.Value;

            // per-core (physical core) clocks / usage / temps. HWiNFO labels (EN / ZH):
            // "Core 0 Clock" / "Core 0 频率", "Core 0 Usage" / "Core 0 T0 使用率", "Core 0 Temp" / "Core0 (CCD1)"
            double[] threadLoadSum = new double[Snapshot.MaxCores];
            int[] threadLoadCnt = new int[Snapshot.MaxCores];
            double[] coreMult = new double[Snapshot.MaxCores];
            int maxCoreIdx = -1;
            int clockFound = 0;
            for (int i = 0; i < cpu.Count; i++)
            {
                HwReading r = cpu[i];
                if (string.IsNullOrEmpty(r.Label)) continue;
                Match m;
                if (r.Type == 6)
                {
                    m = Regex.Match(r.Label, @"^(?:CCD\s*\d*\s+)?(?:P-|E-)?Core\s*#?\s*(\d+)\s+(?:Clock|频率)$", RegexOptions.IgnoreCase);
                    if (m.Success && r.Value > 0)
                    {
                        int idx = int.Parse(m.Groups[1].Value);
                        if (idx >= 0 && idx < Snapshot.MaxCores && double.IsNaN(snap.CoreClock[idx]))
                        {
                            snap.CoreClock[idx] = r.Value;
                            clockFound++;
                            if (idx > maxCoreIdx) maxCoreIdx = idx;
                        }
                        if (double.IsNaN(clkMax) || r.Value > clkMax) clkMax = r.Value;
                    }
                }
                else if (r.Type == 7)
                {
                    // HWiNFO Zen: one usage sensor per SMT thread ("Core 0 T0 使用率" / "Core 0 T1 使用率")
                    m = Regex.Match(r.Label, @"^(?:CCD\s*\d*\s+)?(?:P-|E-)?Core\s*#?\s*(\d+)\s+T\d+\s*(?:Usage|使用率)$", RegexOptions.IgnoreCase);
                    if (m.Success && r.Value >= 0)
                    {
                        int idx = int.Parse(m.Groups[1].Value);
                        if (idx >= 0 && idx < Snapshot.MaxCores) { threadLoadSum[idx] += r.Value; threadLoadCnt[idx]++; }
                        continue;
                    }
                    m = Regex.Match(r.Label, @"^(?:CPU\s+)?Core\s*#?\s*(\d+)\s+(?:Usage|Load|使用率)$", RegexOptions.IgnoreCase);
                    if (m.Success && r.Value >= 0)
                    {
                        int idx = int.Parse(m.Groups[1].Value);
                        if (idx >= 0 && idx < Snapshot.MaxCores && double.IsNaN(snap.CoreLoad[idx]))
                        {
                            snap.CoreLoad[idx] = r.Value;
                            if (idx > maxCoreIdx) maxCoreIdx = idx;
                        }
                    }
                }
                else if (r.Type == 1)
                {
                    m = Regex.Match(r.Label, @"^(?:CPU\s+)?Core\s*#?\s*(\d+)\s*(?:Temp|Temperature|温度)?$", RegexOptions.IgnoreCase);
                    if (!m.Success) m = Regex.Match(r.Label, @"^Core\s*#?\s*(\d+)\s*\(CCD\d*\)$", RegexOptions.IgnoreCase);
                    if (m.Success && r.Value > 0)
                    {
                        int idx = int.Parse(m.Groups[1].Value);
                        if (idx >= 0 && idx < Snapshot.MaxCores && double.IsNaN(snap.CoreTemp[idx]))
                        {
                            snap.CoreTemp[idx] = r.Value;
                            if (idx > maxCoreIdx) maxCoreIdx = idx;
                        }
                    }
                }
                else if (r.Type == 2)
                {
                    if (double.IsNaN(snap.CpuVoltage) && ContainsAny(r.Label, "CPU Core Voltage", "Core Voltage", "Vcore", "CPU VDDCR_VDD"))
                        snap.CpuVoltage = r.Value;
                }
                else if (r.Type == 8)
                {
                    m = Regex.Match(r.Label, @"^(?:CCD\s*\d*\s+)?Core\s*#?\s*(\d+)\s*(?:Multiplier|倍频)$", RegexOptions.IgnoreCase);
                    if (m.Success && r.Value > 0)
                    {
                        int idx = int.Parse(m.Groups[1].Value);
                        if (idx >= 0 && idx < Snapshot.MaxCores) coreMult[idx] = r.Value;
                    }
                }
            }
            // Some HWiNFO builds omit an individual "Core N 频率" clock sensor; derive it from the
            // core's multiplier x bus clock (bus clock measured from a core that has both readings).
            double busRatio = double.NaN; int ratioCnt = 0;
            for (int k = 0; k < Snapshot.MaxCores; k++)
            {
                if (!double.IsNaN(snap.CoreClock[k]) && coreMult[k] > 0 && snap.CoreClock[k] > 100)
                {
                    double rr = snap.CoreClock[k] / coreMult[k];
                    if (rr > 50 && rr < 300) { busRatio = double.IsNaN(busRatio) ? rr : (busRatio * ratioCnt + rr) / (ratioCnt + 1); ratioCnt++; }
                }
            }
            if (double.IsNaN(busRatio)) busRatio = 100.0;
            for (int k = 0; k < Snapshot.MaxCores; k++)
            {
                if (double.IsNaN(snap.CoreClock[k]) && coreMult[k] > 0)
                {
                    double c = coreMult[k] * busRatio;
                    if (c > 100)
                    {
                        snap.CoreClock[k] = c;
                        if (clockFound == 0) clockFound = 1;
                        if (k > maxCoreIdx) maxCoreIdx = k;
                        if (double.IsNaN(clkMax) || c > clkMax) clkMax = c;
                    }
                }
            }
            for (int k = 0; k < Snapshot.MaxCores; k++)
            {
                if (threadLoadCnt[k] > 0 && double.IsNaN(snap.CoreLoad[k]))
                {
                    snap.CoreLoad[k] = threadLoadSum[k] / threadLoadCnt[k];
                    if (k > maxCoreIdx) maxCoreIdx = k;
                }
            }
            if (double.IsNaN(clkMax))
            {
                // fallback: any core-ish clock sensor, skipping fabric/effective/limit entries
                for (int i = 0; i < cpu.Count; i++)
                {
                    HwReading r = cpu[i];
                    if (r.Type != 6 || r.Value <= 0) continue;
                    if (ContainsAny(r.Label, "Bus", "Effective", "T0 Effective", "FCLK", "UCLK", "缓存", "L3", "限制", "Limit", "有效", "视频", "Video")) continue;
                    if (double.IsNaN(clkMax) || r.Value > clkMax) clkMax = r.Value;
                }
            }
            if (!double.IsNaN(clkMax)) snap.CpuClock = clkMax;
            if (maxCoreIdx >= 0 && maxCoreIdx + 1 > snap.CoreCount) snap.CoreCount = maxCoreIdx + 1;
            if (clockFound > 0) snap.CoreClockSource = "HWiNFO";

            // CPU fan RPM + motherboard Vcore (GamePP-style standalone rows)
            HwReading cpuFan = PickByLabel(all, 3, "CPU Fan", "CPU 风扇", "CPU风扇", "CPU_FAN", "CPU FAN", "CPU_Fan");
            if (cpuFan == null)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    HwReading r = all[i];
                    if (r.Type == 3 && ContainsAny(r.SensorName + " " + r.Label, "CPU", "处理器") && ContainsAny(r.Label, "Fan", "风扇")) { cpuFan = r; break; }
                }
            }
            if (cpuFan == null)
            {
                // HWiNFO SuperIO headers are often labelled just "CPU" (e.g. ASUS Nuvoton "CPU" = CPU_FAN header)
                for (int i = 0; i < all.Count; i++)
                {
                    HwReading r = all[i];
                    if (r.Type != 3 || r.Value <= 0) continue;
                    string lbl = (r.Label ?? "").Trim();
                    string sn = r.SensorName ?? "";
                    if (ContainsAny(sn, "GPU", "NVIDIA", "GeForce", "Radeon", "AMD Radeon")) continue;
                    if (lbl.Equals("CPU", StringComparison.OrdinalIgnoreCase) || lbl.Equals("CPU Fan", StringComparison.OrdinalIgnoreCase) ||
                        lbl.Equals("CPU_FAN", StringComparison.OrdinalIgnoreCase) || lbl.Equals("处理器", StringComparison.OrdinalIgnoreCase))
                    { cpuFan = r; break; }
                }
            }
            if (cpuFan == null)
            {
                // liquid-cooling fallback: pump RPM (AIO 泵 / Pump / 水泵)
                for (int i = 0; i < all.Count; i++)
                {
                    HwReading r = all[i];
                    if (r.Type == 3 && r.Value > 0 && ContainsAny(r.Label, "AIO", "Pump", "泵", "水泵")) { cpuFan = r; break; }
                }
            }
            if (cpuFan != null && cpuFan.Value > 0) snap.CpuFan = cpuFan.Value;
            HwReading vcore = null;
            for (int i = 0; i < all.Count; i++)
            {
                HwReading r = all[i];
                if (r.Type != 2 || r.Value <= 0.05 || r.Value > 3.0) continue;
                if (!ContainsAny(r.Label, "Vcore", "VCORE", "核心电压")) continue;
                if (ContainsAny(r.Label, "Offset", "偏移", "VID", "SoC", "SOC")) continue;
                bool moboSensor = ContainsAny(r.SensorName, "Motherboard", "主板", "Mainboard", "Nuvoton", "ITE", "ASUS", "MSI", "Gigabyte", "Aorus", "ROG");
                if (vcore == null || moboSensor) { vcore = r; if (moboSensor) break; }
            }
            if (vcore != null) snap.Vcore = vcore.Value;
            if (double.IsNaN(snap.Vcore) && !double.IsNaN(snap.CpuVoltage)) snap.Vcore = snap.CpuVoltage;
            if (double.IsNaN(snap.CpuVoltage) && !double.IsNaN(snap.Vcore)) snap.CpuVoltage = snap.Vcore;

            // ---- GPU ---- (HWiNFO labels may be English or Chinese localized)
            r0 = PickByLabel(gpu, 1, "GPU Temperature", "GPU Temp", "Core Temperature", "GPU 温度", "核心温度");
            if (r0 == null)
            {
                for (int i = 0; i < gpu.Count; i++)
                {
                    HwReading r = gpu[i];
                    if (r.Type == 1 && !ContainsAny(r.Label, "Memory", "Hot", "Hotspot", "Junction", "显存", "热点", "结温")) { r0 = r; break; }
                }
            }
            if (r0 != null && r0.Value > 0) snap.GpuTemp = r0.Value;
            r0 = PickByLabel(gpu, 1, "Hot Spot", "Hotspot", "Junction", "热点");
            if (r0 != null && r0.Value > 0 && !ContainsAny(r0.Label, "显存", "Memory")) snap.GpuHot = r0.Value;
            r0 = PickByLabel(gpu, 7, "GPU Core Load", "GPU Usage", "Core Load", "GPU Load", "Utilization", "GPU 核心使用率", "核心使用率");
            if (r0 == null)
            {
                for (int i = 0; i < gpu.Count; i++)
                    if (gpu[i].Type == 7 && !ContainsAny(gpu[i].Label, "Memory", "Controller", "Bus", "显存", "总线", "控制器") && gpu[i].Unit == "%") { r0 = gpu[i]; break; }
            }
            if (r0 != null) snap.GpuLoad = r0.Value;
            r0 = PickByLabel(gpu, 7, "GPU D3D Usage", "D3D Usage", "D3D 使用率", "D3D使用率", "D3D Usage", "3D Usage");
            if (r0 != null && r0.Value >= 0 && r0.Value <= 100) snap.GpuD3DLoad = r0.Value;
            r0 = PickByLabel(gpu, 6, "GPU Clock", "Graphics Clock", "Core Clock", "GPU 频率");
            if (r0 != null) snap.GpuClock = r0.Value;
            else
            {
                for (int i = 0; i < gpu.Count; i++)
                {
                    HwReading r = gpu[i];
                    if (r.Type == 6 && !ContainsAny(r.Label, "Memory", "Effective", "Video", "显存", "有效", "视频", "Crossbar", "总线")) { snap.GpuClock = r.Value; break; }
                }
            }
            r0 = PickByLabel(gpu, 5, "Total GPU Power", "GPU Power", "GPU Chip Power", "Package Power", "GPU 功率");
            if (r0 != null) snap.GpuPower = r0.Value;
            r0 = PickByLabel(gpu, 3, "GPU Fan", "Fan 1", "Fan1", "Fan", "GPU 风扇");
            if (r0 != null) snap.GpuFan = r0.Value;
            r0 = PickByLabel(gpu, 6, "GPU Memory Clock", "Memory Clock", "VRAM Clock", "显存频率");
            if (r0 != null && r0.Value > 0) snap.GpuMemClock = r0.Value;
            r0 = PickByLabel(gpu, 1, "GPU Memory Junction Temperature", "GPU Memory Temperature", "VRAM Temperature", "Memory Junction", "显存结温", "显存温度", "结温");
            if (r0 != null && r0.Value > 0 && r0.Value < 150) snap.GpuMemTemp = r0.Value;
            for (int i = 0; i < gpu.Count; i++)
            {
                HwReading r = gpu[i];
                if (ContainsAny(r.Label, "Fan", "风扇") && r.Unit != null && r.Unit.IndexOf('%') >= 0 && r.Value >= 0 && r.Value <= 100)
                { snap.GpuFanPct = r.Value; break; }
            }
            // VRAM used / total (HWiNFO 8.5x Chinese: "分配显存" MB, "可用显存" MB)
            r0 = PickByLabel(gpu, -1, "GPU Memory Usage", "Memory Usage", "VRAM Usage", "分配显存", "GPU D3D 专用显存", "GPU 内存使用");
            if (r0 == null) r0 = PickByLabel(gpu, 8, "分配显存", "GPU Memory Allocated");
            if (r0 != null)
            {
                string u = r0.Unit.ToUpperInvariant();
                double v = r0.Value;
                if (u == "GB") v *= 1024;
                else if (u == "%") v = double.NaN;
                if (!double.IsNaN(v)) snap.GpuVramUsedMb = v;
            }
            r0 = PickByLabel(gpu, -1, "GPU Memory Total", "Memory Total", "显存总量", "显存总共");
            if (r0 != null && r0.Value > 0)
            {
                double v = r0.Value;
                if (r0.Unit.ToUpperInvariant() == "GB") v *= 1024;
                snap.GpuVramTotalMb = v;
            }
            else if (!double.IsNaN(snap.GpuVramUsedMb))
            {
                HwReading avail = PickByLabel(gpu, 8, "可用显存", "Available Memory");
                if (avail != null && avail.Value > 0)
                {
                    double av = avail.Value;
                    if (avail.Unit.ToUpperInvariant() == "GB") av *= 1024;
                    snap.GpuVramTotalMb = snap.GpuVramUsedMb + av;
                }
            }
            HwReading vramPct = PickByLabel(gpu, 7, "显存使用", "GPU Memory Usage", "Memory Usage");
            if (vramPct != null && vramPct.Unit == "%" && vramPct.Value >= 0 && vramPct.Value <= 100) snap.GpuRamPct = vramPct.Value;
            if (double.IsNaN(snap.GpuRamPct) && !double.IsNaN(snap.GpuVramUsedMb) && !double.IsNaN(snap.GpuVramTotalMb) && snap.GpuVramTotalMb > 0)
                snap.GpuRamPct = 100.0 * snap.GpuVramUsedMb / snap.GpuVramTotalMb;
            snap.GpuVramPct = snap.GpuRamPct;

            // RAM temperature + disk sensors (GamePP-style extras; shown only when enabled)
            for (int i = 0; i < all.Count; i++)
            {
                HwReading r = all[i];
                if (r.Type == 1 && r.Value > 0 && r.Value < 120)
                {
                    bool memSensor = ContainsAny(r.SensorName, "Memory", "内存", "DIMM", "SPD");
                    bool memLabel = ContainsAny(r.Label, "SPD Hub", "DIMM", "内存温度", "Memory Temperature", "RAM Temperature", "内存");
                    if (double.IsNaN(snap.RamTemp) && memSensor && (memLabel || ContainsAny(r.Label, "Temp", "温度")))
                        snap.RamTemp = r.Value;
                    bool driveSensor = ContainsAny(r.SensorName, "Drive", "Disk", "SSD", "NVMe", "HDD", "硬盘", "存储", "固态");
                    if (driveSensor && ContainsAny(r.Label, "Temperature", "温度", "Temp"))
                    {
                        if (double.IsNaN(snap.DiskTemp) || r.Value > snap.DiskTemp) snap.DiskTemp = r.Value;
                    }
                }
                else if (r.Type == 7 && r.Value >= 0 && r.Value <= 100)
                {
                    bool driveSensor = ContainsAny(r.SensorName, "Drive", "Disk", "SSD", "NVMe", "HDD", "硬盘", "存储", "固态");
                    if (driveSensor && double.IsNaN(snap.DiskBusy) && ContainsAny(r.Label, "Total Activity", "Drive Activity", "Activity", "Active", "使用率", "活动", "占用"))
                        snap.DiskBusy = r.Value;
                }
            }

            // ---- extras ----
            if (extraKeys != null)
            {
                for (int k = 0; k < extraKeys.Length; k++)
                {
                    string key = extraKeys[k] == null ? "" : extraKeys[k].Trim();
                    if (key.Length == 0) continue;
                    HwReading hit = null;
                    for (int i = 0; i < all.Count; i++)
                    {
                        if (all[i].Label.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0 ||
                            (all[i].SensorName + " " + all[i].Label).IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0)
                        { hit = all[i]; break; }
                    }
                    if (hit != null) snap.Extras.Add(FormatExtra(hit));
                }
            }

            MapMultiDevices(snap, all);
        }

        // v3.12: collect every GPU / every temperature-capable drive separately so the panel can list them all.
        static void MapMultiDevices(Snapshot snap, List<HwReading> all)
        {
            snap.Gpus.Clear();
            snap.Disks.Clear();

            // ---- group GPU sensors ----
            // HWiNFO may expose one physical card as several sensor groups with the same name
            // (main GPU group + auxiliary VRM/board group). Merge those; only multiple load-capable
            // groups with the same name are treated as separate identical cards.
            Dictionary<string, List<List<HwReading>>> gpuByName = new Dictionary<string, List<List<HwReading>>>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, Dictionary<int, List<HwReading>>> gpuIndex = new Dictionary<string, Dictionary<int, List<HwReading>>>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < all.Count; i++)
            {
                HwReading r = all[i];
                if (r == null || string.IsNullOrEmpty(r.SensorName)) continue;
                if (!IsGpuSensorName(r.SensorName)) continue;
                string nm = r.SensorName.Trim();
                Dictionary<int, List<HwReading>> byIdx;
                if (!gpuIndex.TryGetValue(nm, out byIdx)) { byIdx = new Dictionary<int, List<HwReading>>(); gpuIndex[nm] = byIdx; gpuByName[nm] = new List<List<HwReading>>(); }
                List<HwReading> g;
                if (!byIdx.TryGetValue(r.SensorIndex, out g)) { g = new List<HwReading>(); byIdx[r.SensorIndex] = g; gpuByName[nm].Add(g); }
                g.Add(r);
            }
            List<GpuDeviceReading> gpus = new List<GpuDeviceReading>();
            foreach (KeyValuePair<string, List<List<HwReading>>> kv in gpuByName)
            {
                List<List<HwReading>> sub = kv.Value;
                List<List<HwReading>> primary = new List<List<HwReading>>();
                for (int i = 0; i < sub.Count; i++) if (IsGpuPrimaryGroup(sub[i])) primary.Add(sub[i]);
                if (primary.Count == 0) primary.AddRange(sub);
                for (int pi = 0; pi < primary.Count; pi++)
                {
                    List<HwReading> merged;
                    if (primary.Count == 1)
                    {
                        merged = new List<HwReading>();
                        for (int i = 0; i < sub.Count; i++) merged.AddRange(sub[i]);
                    }
                    else merged = primary[pi];
                    if (merged.Count == 0) continue;
                    GpuDeviceReading dev = ReadGpuDevice(merged);
                    if (dev == null) continue;
                    // identical cards: keep both, add an ordinal suffix to the next one
                    string baseName = dev.Name;
                    int dup = 1;
                    for (int k = 0; k < gpus.Count; k++) if (gpus[k].Name == dev.Name) dup++;
                    if (dup > 1) dev.Name = baseName + " #" + dup.ToString(CultureInfo.InvariantCulture);
                    gpus.Add(dev);
                }
            }
            // discrete card with VRAM first, then the sensor with most readings
            gpus.Sort(delegate(GpuDeviceReading a, GpuDeviceReading b)
            {
                int sa = (!double.IsNaN(a.VramTotalMb) && a.VramTotalMb > 0 ? 100000 : 0) + a.ReadingCount;
                int sb = (!double.IsNaN(b.VramTotalMb) && b.VramTotalMb > 0 ? 100000 : 0) + b.ReadingCount;
                return sb.CompareTo(sa);
            });
            snap.Gpus.AddRange(gpus);
            if (gpus.Count > 0) ApplyPrimaryGpu(snap, gpus[0]);

            // ---- group drive temperature sensors by physical sensor index ----
            Dictionary<int, List<HwReading>> diskMap = new Dictionary<int, List<HwReading>>();
            List<List<HwReading>> diskGroups = new List<List<HwReading>>();
            for (int i = 0; i < all.Count; i++)
            {
                HwReading r = all[i];
                if (r == null || string.IsNullOrEmpty(r.SensorName)) continue;
                if (!IsDriveSensorName(r.SensorName)) continue;
                int key = r.SensorIndex;
                List<HwReading> g;
                if (!diskMap.TryGetValue(key, out g)) { g = new List<HwReading>(); diskMap[key] = g; diskGroups.Add(g); }
                g.Add(r);
            }
            List<DiskDeviceReading> disks = new List<DiskDeviceReading>();
            for (int di = 0; di < diskGroups.Count; di++)
            {
                List<HwReading> grp = diskGroups[di];
                if (grp.Count == 0) continue;
                HwReading chosen = null;
                string[] primaryLabels = { "磁盘温度", "Drive Temperature", "Temperature", "硬盘温度", "温度", "Temp" };
                for (int k = 0; k < primaryLabels.Length && chosen == null; k++)
                {
                    for (int j = 0; j < grp.Count; j++)
                    {
                        HwReading r = grp[j];
                        if (r.Type != 1 || r.Value <= 0 || r.Value >= 120) continue;
                        if (string.Equals(r.Label.Trim(), primaryLabels[k], StringComparison.OrdinalIgnoreCase)) { chosen = r; break; }
                    }
                }
                if (chosen == null)
                {
                    for (int j = 0; j < grp.Count && chosen == null; j++)
                    {
                        HwReading r = grp[j];
                        if (r.Type == 1 && r.Value > 0 && r.Value < 120 && ContainsAny(r.Label, "Temperature", "温度", "Temp")) chosen = r;
                    }
                }
                if (chosen == null) continue; // this drive exposes no temperature sensor
                DiskDeviceReading d = new DiskDeviceReading();
                d.Name = grp[0].SensorName.Trim();
                d.ShortName = CleanDiskName(d.Name);
                d.Temp = chosen.Value;
                d.ReadingCount = grp.Count;
                for (int k = 0; k < disks.Count; k++) if (disks[k].ShortName == d.ShortName) { d.ShortName = d.ShortName + " #" + (k + 2).ToString(CultureInfo.InvariantCulture); break; }
                disks.Add(d);
            }
            disks.Sort(delegate(DiskDeviceReading a, DiskDeviceReading b) { return string.Compare(a.ShortName, b.ShortName, StringComparison.OrdinalIgnoreCase); });
            snap.Disks.AddRange(disks);
            double maxTemp = double.NaN;
            for (int i = 0; i < disks.Count; i++) if (double.IsNaN(maxTemp) || disks[i].Temp > maxTemp) maxTemp = disks[i].Temp;
            if (!double.IsNaN(maxTemp)) snap.DiskTemp = maxTemp;
        }

        static bool IsGpuPrimaryGroup(List<HwReading> grp)
        {
            for (int i = 0; i < grp.Count; i++)
            {
                HwReading r = grp[i];
                if (r.Type == 7 && (r.Label.IndexOf("Load", StringComparison.OrdinalIgnoreCase) >= 0 || r.Label.IndexOf("Usage", StringComparison.OrdinalIgnoreCase) >= 0 || r.Label.IndexOf("使用率", StringComparison.OrdinalIgnoreCase) >= 0)) return true;
                if ((r.Type == 8 || r.Type == -1) && ContainsAny(r.Label, "分配显存", "可用显存", "GPU Memory")) return true;
            }
            return false;
        }

        static bool IsGpuSensorName(string sn)
        {
            return ContainsAny(sn, "RTX", "GeForce", "Radeon", "Arc ", "Arc(", "GPU [#", "NVIDIA", "Intel(R) Graphics", "Intel Graphics", "UHD Graphics", "Iris Xe", "Iris Graphics");
        }

        static bool IsDriveSensorName(string sn)
        {
            // Only real drive sensor groups (Drive: / S.M.A.R.T.: ...), never GPU/CPU sensors.
            if (IsGpuSensorName(sn)) return false;
            return ContainsAny(sn, "Drive", "S.M.A.R.T.", "SMART", "Disk", "SSD", "NVMe", "HDD", "硬盘", "存储", "固态");
        }

        static string CleanDiskName(string n)
        {
            n = (n ?? "").Trim();
            string[] prefixes = { "S.M.A.R.T.:", "SMART:", "Drive:", "Disk:", "硬盘:" };
            for (int i = 0; i < prefixes.Length; i++)
                if (n.StartsWith(prefixes[i], StringComparison.OrdinalIgnoreCase)) { n = n.Substring(prefixes[i].Length).Trim(); break; }
            // drop the serial-number parentheses right before the drive-letter bracket
            int p = n.IndexOf(" ("); int q = p >= 0 ? n.IndexOf(") [", p, StringComparison.Ordinal) : -1;
            if (p > 0 && q > p) n = n.Remove(p, q + 1 - p);
            n = n.Replace(", ", " ");
            return n.Length == 0 ? "硬盘" : n;
        }

        static GpuDeviceReading ReadGpuDevice(List<HwReading> gpu)
        {
            GpuDeviceReading d = new GpuDeviceReading();
            d.Name = gpu[0].SensorName.Trim();
            d.ReadingCount = gpu.Count;
            HwReading r0 = PickByLabel(gpu, 1, "GPU Temperature", "GPU Temp", "Core Temperature", "GPU 温度", "核心温度");
            if (r0 == null)
            {
                for (int i = 0; i < gpu.Count; i++)
                {
                    HwReading r = gpu[i];
                    if (r.Type == 1 && !ContainsAny(r.Label, "Memory", "Hot", "Hotspot", "Junction", "显存", "热点", "结温")) { r0 = r; break; }
                }
            }
            if (r0 != null && r0.Value > 0) d.Temp = r0.Value;
            r0 = PickByLabel(gpu, 1, "Hot Spot", "Hotspot", "Junction", "热点");
            if (r0 != null && r0.Value > 0 && !ContainsAny(r0.Label, "显存", "Memory")) d.Hot = r0.Value;
            r0 = PickByLabel(gpu, 7, "GPU Core Load", "GPU Usage", "Core Load", "GPU Load", "Utilization", "GPU 核心使用率", "核心使用率");
            if (r0 == null)
            {
                for (int i = 0; i < gpu.Count; i++)
                    if (gpu[i].Type == 7 && !ContainsAny(gpu[i].Label, "Memory", "Controller", "Bus", "显存", "总线", "控制器") && gpu[i].Unit == "%") { r0 = gpu[i]; break; }
            }
            if (r0 != null) d.Load = r0.Value;
            r0 = PickByLabel(gpu, 7, "GPU D3D Usage", "D3D Usage", "D3D 使用率", "D3D使用率", "3D Usage");
            if (r0 != null && r0.Value >= 0 && r0.Value <= 100) d.D3DLoad = r0.Value;
            r0 = PickByLabel(gpu, 6, "GPU Clock", "Graphics Clock", "Core Clock", "GPU 频率");
            if (r0 != null) d.Clock = r0.Value;
            else
            {
                for (int i = 0; i < gpu.Count; i++)
                {
                    HwReading r = gpu[i];
                    if (r.Type == 6 && !ContainsAny(r.Label, "Memory", "Effective", "Video", "显存", "有效", "视频", "Crossbar", "总线")) { d.Clock = r.Value; break; }
                }
            }
            r0 = PickByLabel(gpu, 5, "Total GPU Power", "GPU Power", "GPU Chip Power", "Package Power", "GPU 功率");
            if (r0 != null) d.Power = r0.Value;
            r0 = PickByLabel(gpu, 3, "GPU Fan", "Fan 1", "Fan1", "Fan", "GPU 风扇");
            if (r0 != null) d.Fan = r0.Value;
            r0 = PickByLabel(gpu, 6, "GPU Memory Clock", "Memory Clock", "VRAM Clock", "显存频率");
            if (r0 != null && r0.Value > 0) d.MemClock = r0.Value;
            r0 = PickByLabel(gpu, 1, "GPU Memory Junction Temperature", "GPU Memory Temperature", "VRAM Temperature", "Memory Junction", "显存结温", "显存温度", "结温");
            if (r0 != null && r0.Value > 0 && r0.Value < 150) d.MemTemp = r0.Value;
            for (int i = 0; i < gpu.Count; i++)
            {
                HwReading r = gpu[i];
                if (ContainsAny(r.Label, "Fan", "风扇") && r.Unit != null && r.Unit.IndexOf('%') >= 0 && r.Value >= 0 && r.Value <= 100) { d.FanPct = r.Value; break; }
            }
            r0 = PickByLabel(gpu, -1, "GPU Memory Usage", "Memory Usage", "VRAM Usage", "分配显存", "GPU D3D 专用显存", "GPU 内存使用");
            if (r0 == null) r0 = PickByLabel(gpu, 8, "分配显存", "GPU Memory Allocated");
            if (r0 != null)
            {
                string u = (r0.Unit ?? "").ToUpperInvariant();
                double v = r0.Value;
                if (u == "GB") v *= 1024;
                else if (u == "%") v = double.NaN;
                if (!double.IsNaN(v)) d.VramUsedMb = v;
            }
            r0 = PickByLabel(gpu, -1, "GPU Memory Total", "Memory Total", "显存总量", "显存总共");
            if (r0 != null && r0.Value > 0)
            {
                double v = r0.Value;
                if ((r0.Unit ?? "").ToUpperInvariant() == "GB") v *= 1024;
                d.VramTotalMb = v;
            }
            else if (!double.IsNaN(d.VramUsedMb))
            {
                HwReading avail = PickByLabel(gpu, 8, "可用显存", "Available Memory");
                if (avail != null && avail.Value > 0)
                {
                    double av = avail.Value;
                    if ((avail.Unit ?? "").ToUpperInvariant() == "GB") av *= 1024;
                    d.VramTotalMb = d.VramUsedMb + av;
                }
            }
            HwReading vramPct = PickByLabel(gpu, 7, "显存使用", "GPU Memory Usage", "Memory Usage");
            if (vramPct != null && vramPct.Unit == "%" && vramPct.Value >= 0 && vramPct.Value <= 100) d.RamPct = vramPct.Value;
            if (double.IsNaN(d.RamPct) && !double.IsNaN(d.VramUsedMb) && !double.IsNaN(d.VramTotalMb) && d.VramTotalMb > 0)
                d.RamPct = 100.0 * d.VramUsedMb / d.VramTotalMb;
            return d;
        }

        static void ApplyPrimaryGpu(Snapshot snap, GpuDeviceReading p)
        {
            if (p == null) return;
            snap.GpuName = p.Name;
            if (!double.IsNaN(p.Temp)) snap.GpuTemp = p.Temp;
            if (!double.IsNaN(p.Hot)) snap.GpuHot = p.Hot;
            if (!double.IsNaN(p.Load)) snap.GpuLoad = p.Load;
            if (!double.IsNaN(p.D3DLoad)) snap.GpuD3DLoad = p.D3DLoad;
            if (!double.IsNaN(p.Clock)) snap.GpuClock = p.Clock;
            if (!double.IsNaN(p.Power)) snap.GpuPower = p.Power;
            if (!double.IsNaN(p.Fan)) snap.GpuFan = p.Fan;
            if (!double.IsNaN(p.FanPct)) snap.GpuFanPct = p.FanPct;
            if (!double.IsNaN(p.MemClock)) snap.GpuMemClock = p.MemClock;
            if (!double.IsNaN(p.MemTemp)) snap.GpuMemTemp = p.MemTemp;
            if (!double.IsNaN(p.VramUsedMb)) snap.GpuVramUsedMb = p.VramUsedMb;
            if (!double.IsNaN(p.VramTotalMb)) snap.GpuVramTotalMb = p.VramTotalMb;
            if (!double.IsNaN(p.RamPct)) snap.GpuRamPct = p.RamPct;
            if (!double.IsNaN(snap.GpuRamPct)) snap.GpuVramPct = snap.GpuRamPct;
        }

        static string FormatExtra(HwReading r)
        {
            string label = r.Label;
            if (label.Length > 16) label = label.Substring(0, 16);
            string v = Fmt(r.Value, Math.Abs(r.Value) >= 100 ? 0 : 1);
            return label + " " + v + r.Unit;
        }

        public static string Fmt(double v, int digits)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "--";
            return v.ToString("F" + digits.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        }
    }

    // ---------------------------------------------------------------------
    // Background sensor poller thread
    // ---------------------------------------------------------------------
    public class SensorHub
    {
        readonly HwInfoSource hw = new HwInfoSource();
        readonly LhmSource lhm = new LhmSource();
        readonly PdhCoreSource pdh = new PdhCoreSource();
        readonly PdhDiskSource pdisk = new PdhDiskSource();
        DateTime lastPdhOpenTry = DateTime.MinValue;
        DateTime lastDiskOpenTry = DateTime.MinValue;
        DateTime lastDiskPoll = DateTime.MinValue;
        DateTime lastNetPoll = DateTime.MinValue;
        bool netPrimed;
        long netLastTick, netLastRx, netLastTx;
        double netLastDown, netLastUp;
        Thread th;
        volatile bool running;
        volatile Snapshot current = new Snapshot();
        string[] extraKeys = new string[0];
        public string StatusLine = "";
        public event Action<Snapshot> Updated;
        public volatile bool PreciseHw = true;   // v2.55: false = 不读取 HWiNFO 共享内存，回退 LHM（性能模式）
        public volatile int HwPollMs = 1000;     // v3.14: 精确读数模式下读取 HWiNFO 共享内存的周期（1000 / 500 / 250 ms）

        public Snapshot Current { get { return current; } }

        public void SetExtraKeys(string[] keys) { extraKeys = keys ?? new string[0]; }

        public void Start()
        {
            running = true;
            th = new Thread(Loop);
            th.IsBackground = true;
            th.Name = "PerfHUD-Sensors";
            try { th.Priority = ThreadPriority.BelowNormal; } catch { }
            th.Start();
        }

        public void Stop()
        {
            running = false;
            if (th != null) { try { th.Join(1500); } catch { } }
            try { lhm.Close(); } catch { }
            try { pdh.Close(); } catch { }
            try { pdisk.Close(); } catch { }
            try { hw.Close(); } catch { }
        }

        void SampleNetwork(Snapshot snap)
        {
            try
            {
                long rx = 0, tx = 0;
                NetworkInterface[] nis = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < nis.Length; i++)
                {
                    NetworkInterface ni = nis[i];
                    try
                    {
                        if (ni.OperationalStatus != OperationalStatus.Up) continue;
                        if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                        IPv4InterfaceStatistics st = ni.GetIPv4Statistics();
                        rx += st.BytesReceived; tx += st.BytesSent;
                    }
                    catch { }
                }
                long now = Environment.TickCount;
                if (!netPrimed)
                {
                    netPrimed = true; netLastTick = now; netLastRx = rx; netLastTx = tx;
                    snap.NetDownKBps = 0; snap.NetUpKBps = 0;
                    return;
                }
                double dt = (now - netLastTick) / 1000.0;
                if (dt >= 0.15)
                {
                    long dr = rx - netLastRx, du = tx - netLastTx;
                    if (dr < 0) dr = 0;
                    if (du < 0) du = 0;
                    netLastDown = dr / dt / 1024.0;
                    netLastUp = du / dt / 1024.0;
                    netLastTick = now; netLastRx = rx; netLastTx = tx;
                }
                snap.NetDownKBps = netLastDown;
                snap.NetUpKBps = netLastUp;
            }
            catch { snap.NetDownKBps = 0; snap.NetUpKBps = 0; }
        }

        public void TryStopLhm() { lhm.Close(); }

        public static bool IsHwinfoProcessRunning()
        {
            Process[] ps = null, ps2 = null;
            try
            {
                ps = Process.GetProcessesByName("HWiNFO64");
                if (ps.Length > 0) return true;
                ps2 = Process.GetProcessesByName("HWiNFO32");
                bool any = ps2.Length > 0;
                for (int i = 0; i < ps2.Length; i++) { try { ps2[i].Dispose(); } catch { } }
                return any;
            }
            catch { return true; }
            finally
            {
                if (ps != null) for (int i = 0; i < ps.Length; i++) { try { ps[i].Dispose(); } catch { } }
            }
        }

        void Loop()
        {
            DateTime lastHwTry = DateTime.MinValue;
            DateTime lastProcCheck = DateTime.MinValue;
            while (running)
            {
                Snapshot snap = new Snapshot();
                bool hwOk = false;
                try
                {
                    if (!PreciseHw)
                    {
                        // v2.55: 精确读数关闭：释放 HWiNFO 共享内存映射，不再读取，直接走 LHM 性能模式。
                        if (hw.IsOpen) { try { hw.Close(); } catch { } }
                        hwOk = false;
                    }
                    else
                    {
                        // If HWiNFO was closed/crashed, the shared-memory section can linger while our handle is open.
                        // Close it promptly so we fall back to LHM and map the new section once HWiNFO restarts.
                        if (hw.IsOpen && (DateTime.Now - lastProcCheck).TotalMilliseconds > 2000)
                        {
                            lastProcCheck = DateTime.Now;
                            if (!IsHwinfoProcessRunning()) { try { hw.Close(); } catch { } }
                        }
                        if (!hw.IsOpen)
                        {
                            if ((DateTime.Now - lastHwTry).TotalMilliseconds > 1000)
                            {
                                lastHwTry = DateTime.Now;
                                hwOk = hw.TryOpen();
                            }
                        }
                        else hwOk = true;
                        if (hwOk)
                        {
                            List<HwReading> all = hw.ReadAll();
                            if (all.Count > 0)
                            {
                                SensorMapper.FillFromHwInfo(snap, all, extraKeys);
                                if (lhm.Opened) lhm.Close();
                            }
                            else { hwOk = false; hw.Close(); }
                        }
                    }
                }
                catch { try { hw.Close(); } catch { } hwOk = false; }

                if (!hwOk)
                {
                    snap.Source = "LHM";
                    try
                    {
                        if (lhm.EnsureOpen()) lhm.Fill(snap);
                    }
                    catch (Exception ex) { lhm.LastError = ex.GetType().Name + ": " + ex.Message; }
                    if (lhm.Opened && double.IsNaN(snap.CpuTemp)) snap.CpuTempValid = false;
                }

                Native.GetRam(out snap.RamUsedMb, out snap.RamTotalMb);
                if (snap.RamTotalMb > 0) snap.RamPct = 100.0 * snap.RamUsedMb / snap.RamTotalMb;
                // v2.51: network polling disabled entirely (GetAllNetworkInterfaces every second caused periodic overhead)
                snap.NetDownKBps = double.NaN; snap.NetUpKBps = double.NaN;

                // v2.75: 磁盘实时读取/写入/占用率采集已关闭（不再轮询 PhysicalDisk PDH 计数器，也不在后台打开磁盘性能查询）
                snap.DiskReadKBps = double.NaN;
                snap.DiskWriteKBps = double.NaN;
                snap.DiskBusy = double.NaN;

                // ---- per-core clock/load fallback via PDH (+ physical topology) ----
                try
                {
                    int physCount = Math.Min(Snapshot.MaxCores, CoreTopology.PhysicalCoreCount);
                    if (snap.CoreCount < physCount) snap.CoreCount = physCount;
                    if (snap.CoreCount > Snapshot.MaxCores) snap.CoreCount = Snapshot.MaxCores;
                    // v2.32: HWiNFO already supplied CPU load + all per-core clocks -> skip expensive PDH fallback
                    bool needPdh = double.IsNaN(snap.CpuLoad);
                    if (!needPdh)
                    {
                        for (int k = 0; k < snap.CoreCount && k < Snapshot.MaxCores; k++)
                            if (double.IsNaN(snap.CoreClock[k]) || snap.CoreClock[k] <= 0) { needPdh = true; break; }
                    }
                    bool justOpened = false;
                    if (needPdh)
                    {
                        if (!pdh.IsOpen && (DateTime.Now - lastPdhOpenTry).TotalSeconds >= 10)
                        {
                            lastPdhOpenTry = DateTime.Now;
                            justOpened = pdh.Open(); // primed; first PDH read happens next poll (interval > 0)
                        }
                    }
                    bool pdhOk = needPdh && !justOpened && pdh.IsOpen && pdh.Update();
                    if (pdhOk)
                    {
                        LhmSource.AggregateLogical(snap, pdh.LogicalClock, pdh.LogicalLoad, null, false);
                    }
                    if (snap.CoreClockSource.Length == 0)
                    {
                        bool anyClk = false;
                        for (int k = 0; k < snap.CoreCount && k < Snapshot.MaxCores; k++)
                            if (!double.IsNaN(snap.CoreClock[k])) { anyClk = true; break; }
                        if (anyClk) snap.CoreClockSource = "PDH";
                    }
                    // summary CpuClock = fastest core
                    if (double.IsNaN(snap.CpuClock) || snap.CpuClock <= 0)
                    {
                        double mx = double.NaN;
                        for (int k = 0; k < snap.CoreCount && k < Snapshot.MaxCores; k++)
                            if (!double.IsNaN(snap.CoreClock[k]) && (double.IsNaN(mx) || snap.CoreClock[k] > mx)) mx = snap.CoreClock[k];
                        if (!double.IsNaN(mx)) snap.CpuClock = mx;
                    }
                    if (double.IsNaN(snap.CpuLoad) && pdhOk)
                    {
                        double sum = 0; int cnt = 0;
                        for (int i = 0; i < Environment.ProcessorCount && i < 64; i++)
                            if (!double.IsNaN(pdh.LogicalLoad[i])) { sum += pdh.LogicalLoad[i]; cnt++; }
                        if (cnt > 0) snap.CpuLoad = sum / cnt;
                    }
                }
                catch { }

                current = snap;
                int hwPoll = PreciseHw ? Math.Max(100, Math.Min(5000, HwPollMs)) : 2000;
                try
                {
                    string coreInfo = snap.CoreClockSource.Length > 0 ? (" 核心频率:" + snap.CoreClockSource + " " + snap.CoreCount + "核") : "";
                    string lhmLine = (snap.CpuTempValid && !double.IsNaN(snap.CpuTemp) && snap.CpuTemp > 0)
                            ? "LHM 管理员直读 (CPU 温度/功耗可用)"
                            : "LHM 降级 (GPU/内存可用，CPU 温度/功耗需以管理员运行或 HWiNFO)";
                    StatusLine = snap.Source == "HWiNFO"
                        ? ("HWiNFO (共享内存, " + snap.ReadingCount + " 项 · " + hwPoll + " ms)" + coreInfo)
                        : ("LHM 性能模式" + coreInfo);
                    Action<Snapshot> ev = Updated;
                    if (ev != null) ev(snap);
                }
                catch { }
                // v2.52: 默认 1 Hz 轮询以降低后台 CPU/GC 开销。
                // v2.55: 性能模式（关闭精确读数）降到 2 秒一次。
                // v3.14: 精确读数模式按 HwPollMs（1000 / 500 / 250 ms）分片休眠，设置变更后下一轮立即生效。
                int slept = 0;
                while (slept < hwPoll && running)
                {
                    int chunk = Math.Min(50, hwPoll - slept);
                    Thread.Sleep(chunk);
                    slept += chunk;
                    if (PreciseHw) hwPoll = Math.Max(100, Math.Min(5000, HwPollMs));
                    else hwPoll = 2000;
                }
            }
        }
    }
}


