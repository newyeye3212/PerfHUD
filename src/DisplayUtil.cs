using System;
using System.Windows.Forms;

namespace PerfHud
{
    /// <summary>v2.40: multi-monitor helpers (monitor list, resolution, labels and selected-monitor resolution).</summary>
    public static class DisplayUtil
    {
        public static Screen[] All
        {
            get
            {
                try
                {
                    Screen[] s = Screen.AllScreens;
                    if (s != null && s.Length > 0) return s;
                }
                catch { }
                return new Screen[] { Screen.PrimaryScreen };
            }
        }

        public static int IndexOfDevice(string deviceName)
        {
            Screen[] all = All;
            if (string.IsNullOrEmpty(deviceName)) return 0;
            for (int i = 0; i < all.Length; i++)
                if (string.Equals(all[i].DeviceName, deviceName, StringComparison.OrdinalIgnoreCase)) return i;
            return 0;
        }

        public static Screen ByIndex(int index)
        {
            Screen[] all = All;
            if (index < 0) index = 0;
            if (index >= all.Length) index = 0;
            return all[index];
        }

        public static Screen Resolve(string deviceName)
        {
            Screen[] all = All;
            if (!string.IsNullOrEmpty(deviceName))
                for (int i = 0; i < all.Length; i++)
                    if (string.Equals(all[i].DeviceName, deviceName, StringComparison.OrdinalIgnoreCase)) return all[i];
            return Screen.PrimaryScreen ?? all[0];
        }

        public static string ShortLabel(string deviceName)
        {
            Screen s = Resolve(deviceName);
            int idx = 0;
            Screen[] all = All;
            for (int i = 0; i < all.Length; i++)
                if (all[i].DeviceName == s.DeviceName) { idx = i; break; }
            return "显示器 " + (idx + 1) + "/" + all.Length;
        }

        public static string FullLabel(int index)
        {
            Screen s = ByIndex(index);
            string t = (index + 1) + " · 显示器 " + (index + 1);
            if (s.Primary) t += "（主显示器）";
            return t + " · " + s.Bounds.Width + "×" + s.Bounds.Height;
        }
    }
}