using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AppVolumeHotkeys
{
    public enum AudioGroup
    {
        Game,
        Media,
        Chat
    }

    public class ThemePalette
    {
        public bool IsDark;
        public Color BgGrouped;
        public Color BgCell;
        public Color BgSecondary;
        public Color Border;
        public Color Label;
        public Color LabelSecondary;
        public Color AccentFill;
        public Color AccentText;
        public Color RedFill;
        public Color Green;
        public Color FillTrack;
        public Color SegmentTrack;
        public Color SegmentSelected;

        public static ThemePalette Dark()
        {
            return new ThemePalette
            {
                IsDark = true,
                BgGrouped = Color.FromArgb(12, 12, 14),
                BgCell = Color.FromArgb(28, 28, 30),
                BgSecondary = Color.FromArgb(38, 38, 42),
                Border = Color.FromArgb(56, 56, 62),
                Label = Color.FromArgb(255, 255, 255),
                LabelSecondary = Color.FromArgb(165, 165, 176),
                AccentFill = Color.FromArgb(10, 132, 255),
                AccentText = Color.FromArgb(77, 163, 255),
                RedFill = Color.FromArgb(215, 0, 21),
                Green = Color.FromArgb(48, 209, 88),
                FillTrack = Color.FromArgb(62, 62, 70),
                SegmentTrack = Color.FromArgb(44, 44, 50),
                SegmentSelected = Color.FromArgb(88, 88, 96)
            };
        }

        public static ThemePalette Light()
        {
            return new ThemePalette
            {
                IsDark = false,
                BgGrouped = Color.FromArgb(242, 242, 247),
                BgCell = Color.FromArgb(255, 255, 255),
                BgSecondary = Color.FromArgb(244, 244, 248),
                Border = Color.FromArgb(216, 216, 222),
                Label = Color.FromArgb(0, 0, 0),
                LabelSecondary = Color.FromArgb(95, 95, 104),
                AccentFill = Color.FromArgb(0, 113, 236),
                AccentText = Color.FromArgb(0, 98, 206),
                RedFill = Color.FromArgb(215, 0, 21),
                Green = Color.FromArgb(52, 199, 89),
                FillTrack = Color.FromArgb(216, 216, 224),
                SegmentTrack = Color.FromArgb(230, 230, 236),
                SegmentSelected = Color.FromArgb(255, 255, 255)
            };
        }
    }

    static class GfxHelper
    {
        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            float d = radius * 2f;
            var path = new GraphicsPath();
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class AppConfig
    {
        public int Step = 5;
        public bool DarkMode = true;
        public bool SafeProtectEnabled = true;
        public int MasterCapPercent = 60;
        public Dictionary<AudioGroup, int> GroupVolumes = new Dictionary<AudioGroup, int>
        {
            { AudioGroup.Game, 100 },
            { AudioGroup.Media, 100 },
            { AudioGroup.Chat, 100 }
        };
        public Dictionary<AudioGroup, bool> GroupMutes = new Dictionary<AudioGroup, bool>
        {
            { AudioGroup.Game, false },
            { AudioGroup.Media, false },
            { AudioGroup.Chat, false }
        };
        public HashSet<string> ChatApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "discord", "line", "teamspeak", "ts3client_win64", "ms-teams", "teams", "zoom", "skype"
        };
        public HashSet<string> MediaApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "arc",
            "spotify", "vlc", "potplayermini64", "potplayermini", "mpv", "mpc-hc64",
            "applemusic", "itunes", "foobar2000", "musicbee", "bilibili"
        };
        public HashSet<string> ExplicitGameApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private static string ConfigPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.ini"); }
        }

        public AudioGroup GetGroup(string processName)
        {
            if (string.IsNullOrEmpty(processName)) return AudioGroup.Game;
            string p = processName.Trim();
            if (ExplicitGameApps.Contains(p)) return AudioGroup.Game;
            if (ChatApps.Contains(p)) return AudioGroup.Chat;
            if (MediaApps.Contains(p)) return AudioGroup.Media;
            return AudioGroup.Game;
        }

        public void SetGroup(string processName, AudioGroup group)
        {
            if (string.IsNullOrEmpty(processName)) return;
            string p = processName.Trim();
            ChatApps.Remove(p);
            MediaApps.Remove(p);
            ExplicitGameApps.Remove(p);
            if (group == AudioGroup.Chat) ChatApps.Add(p);
            else if (group == AudioGroup.Media) MediaApps.Add(p);
            else ExplicitGameApps.Add(p);
            Save();
        }

        public void Save()
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("Step=" + Step);
                sb.AppendLine("DarkMode=" + (DarkMode ? "1" : "0"));
                sb.AppendLine("SafeProtect=" + (SafeProtectEnabled ? "1" : "0"));
                sb.AppendLine("MasterCap=" + MasterCapPercent);
                sb.AppendLine("GameVol=" + GroupVolumes[AudioGroup.Game]);
                sb.AppendLine("MediaVol=" + GroupVolumes[AudioGroup.Media]);
                sb.AppendLine("ChatVol=" + GroupVolumes[AudioGroup.Chat]);
                sb.AppendLine("GameMute=" + (GroupMutes[AudioGroup.Game] ? "1" : "0"));
                sb.AppendLine("MediaMute=" + (GroupMutes[AudioGroup.Media] ? "1" : "0"));
                sb.AppendLine("ChatMute=" + (GroupMutes[AudioGroup.Chat] ? "1" : "0"));
                sb.AppendLine("Chat=" + string.Join(",", ChatApps.OrderBy(x => x)));
                sb.AppendLine("Media=" + string.Join(",", MediaApps.OrderBy(x => x)));
                sb.AppendLine("Game=" + string.Join(",", ExplicitGameApps.OrderBy(x => x)));
                File.WriteAllText(ConfigPath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        public static AppConfig Load()
        {
            var cfg = new AppConfig();
            try
            {
                if (!File.Exists(ConfigPath)) { cfg.Save(); return cfg; }
                foreach (string rawLine in File.ReadAllLines(ConfigPath, Encoding.UTF8))
                {
                    string line = rawLine.Trim();
                    int idx = line.IndexOf('=');
                    if (idx <= 0) continue;
                    string k = line.Substring(0, idx).Trim();
                    string v = line.Substring(idx + 1).Trim();
                    if (k == "Step")
                    {
                        int s;
                        if (int.TryParse(v, out s) && s >= 1 && s <= 25) cfg.Step = s;
                    }
                    else if (k == "DarkMode") cfg.DarkMode = (v != "0");
                    else if (k == "SafeProtect") cfg.SafeProtectEnabled = (v != "0");
                    else if (k == "MasterCap") { int x; if (int.TryParse(v, out x)) cfg.MasterCapPercent = Math.Max(20, Math.Min(100, x)); }
                    else if (k == "GameVol") { int x; if (int.TryParse(v, out x)) cfg.GroupVolumes[AudioGroup.Game] = Math.Max(0, Math.Min(100, x)); }
                    else if (k == "MediaVol") { int x; if (int.TryParse(v, out x)) cfg.GroupVolumes[AudioGroup.Media] = Math.Max(0, Math.Min(100, x)); }
                    else if (k == "ChatVol") { int x; if (int.TryParse(v, out x)) cfg.GroupVolumes[AudioGroup.Chat] = Math.Max(0, Math.Min(100, x)); }
                    else if (k == "GameMute") cfg.GroupMutes[AudioGroup.Game] = (v == "1");
                    else if (k == "MediaMute") cfg.GroupMutes[AudioGroup.Media] = (v == "1");
                    else if (k == "ChatMute") cfg.GroupMutes[AudioGroup.Chat] = (v == "1");
                    else if (k == "Chat") cfg.ChatApps = ParseList(v);
                    else if (k == "Media") cfg.MediaApps = ParseList(v);
                    else if (k == "Game") cfg.ExplicitGameApps = ParseList(v);
                }
            }
            catch { }
            return cfg;
        }

        private static HashSet<string> ParseList(string csv)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(csv)) return set;
            foreach (string item in csv.Split(','))
            {
                string t = item.Trim();
                if (t.Length > 0) set.Add(t);
            }
            return set;
        }
    }

    public class SessionInfo
    {
        public string ProcessName;
        public int VolumePercent;
        public bool IsMuted;
        public AudioGroup Group;
    }

    public class GroupAdjustResult
    {
        public bool HasApps;
        public int VolumePercent;
        public bool IsMuted;
        public List<string> AppNames = new List<string>();
    }

    static class AudioSessionEngine
    {
        [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"), ComImport]
        private class MMDeviceEnumerator { }

        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int dwStateMask, out IMMDeviceCollection ppDevices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
        }

        [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection
        {
            [PreserveSig] int GetCount(out uint pcDevices);
            [PreserveSig] int Item(uint nDevice, out IMMDevice ppDevice);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROPERTYKEY { public Guid fmtid; public uint pid; }

        [StructLayout(LayoutKind.Explicit)]
        private struct PROPVARIANT { [FieldOffset(0)] public ushort vt; [FieldOffset(8)] public IntPtr pwszVal; }

        [Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPropertyStore
        {
            [PreserveSig] int GetCount(out uint cProps);
            [PreserveSig] int GetAt(uint iProp, out PROPERTYKEY pkey);
            [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT pv);
        }

        [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
            [PreserveSig] int OpenPropertyStore(int stgmAccess, out IPropertyStore ppProperties);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
        }

        [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioMeterInformation
        {
            [PreserveSig] int GetPeakValue(out float pfPeak);
            [PreserveSig] int GetMeteringChannelCount(out int pnChannelCount);
            [PreserveSig] int GetChannelsPeakValues(int u32ChannelCount, [Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] float[] afPeakValues);
            [PreserveSig] int QueryHardwareSupport(out int pdwHardwareSupportMask);
        }

        [Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            int RegisterControlChangeNotify(IntPtr pNotify);
            int UnregisterControlChangeNotify(IntPtr pNotify);
            int GetChannelCount(out int pnChannelCount);
            int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);
            [PreserveSig] int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);
            int GetMasterVolumeLevel(out float pfLevelDB);
            [PreserveSig] int GetMasterVolumeLevelScalar(out float pfLevel);
            int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);
            int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);
            int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);
            int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);
            [PreserveSig] int SetMute(bool bMute, ref Guid pguidEventContext);
            [PreserveSig] int GetMute(out bool pbMute);
        }

        [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionManager2
        {
            int NotImpl1();
            int NotImpl2();
            [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator SessionEnum);
        }

        [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionEnumerator
        {
            [PreserveSig] int GetCount(out int SessionCount);
            [PreserveSig] int GetSession(int SessionCount, out IAudioSessionControl Session);
        }

        [Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl
        {
            [PreserveSig] int GetState(out int pRetVal);
            int NotImpl2(); int NotImpl3(); int NotImpl4(); int NotImpl5();
            int NotImpl6(); int NotImpl7(); int NotImpl8(); int NotImpl9();
        }

        [Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl2
        {
            [PreserveSig] int GetState(out int pRetVal);
            int NotImpl2(); int NotImpl3(); int NotImpl4(); int NotImpl5();
            int NotImpl6(); int NotImpl7(); int NotImpl8(); int NotImpl9();
            [PreserveSig] int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);
            [PreserveSig] int GetProcessId(out uint pRetVal);
            [PreserveSig] int IsSystemSoundsSession();
            [PreserveSig] int SetDuckingPreference(bool optOut);
        }

        [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISimpleAudioVolume
        {
            [PreserveSig] int SetMasterVolume(float fLevel, ref Guid EventContext);
            [PreserveSig] int GetMasterVolume(out float pfLevel);
            [PreserveSig] int SetMute(bool bMute, ref Guid EventContext);
            [PreserveSig] int GetMute(out bool pbMute);
        }

        private class RawSession
        {
            public string ProcessName;
            public int State;
            public ISimpleAudioVolume Volume;
            public object ComOwner;
        }

        private static List<RawSession> CollectSessions()
        {
            var list = new List<RawSession>();
            IMMDeviceEnumerator enumerator = null;
            IMMDeviceCollection devices = null;
            try
            {
                enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumerator());
                if (enumerator.EnumAudioEndpoints(0, 1, out devices) != 0 || devices == null) return list;

                uint devCount;
                devices.GetCount(out devCount);
                Guid iidMgr = typeof(IAudioSessionManager2).GUID;

                for (uint d = 0; d < devCount; d++)
                {
                    IMMDevice dev = null;
                    IAudioSessionManager2 mgr = null;
                    IAudioSessionEnumerator sEnum = null;
                    try
                    {
                        if (devices.Item(d, out dev) != 0 || dev == null) continue;
                        object oMgr;
                        if (dev.Activate(ref iidMgr, 23, IntPtr.Zero, out oMgr) != 0 || oMgr == null) continue;
                        mgr = (IAudioSessionManager2)oMgr;
                        if (mgr.GetSessionEnumerator(out sEnum) != 0 || sEnum == null) continue;

                        int sCount;
                        sEnum.GetCount(out sCount);
                        for (int i = 0; i < sCount; i++)
                        {
                            IAudioSessionControl ctl = null;
                            if (sEnum.GetSession(i, out ctl) != 0 || ctl == null) continue;
                            var ctl2 = ctl as IAudioSessionControl2;
                            var vol = ctl as ISimpleAudioVolume;
                            if (ctl2 == null || vol == null) { Marshal.ReleaseComObject(ctl); continue; }
                            if (ctl2.IsSystemSoundsSession() == 0) { Marshal.ReleaseComObject(ctl); continue; }
                            int state = 0;
                            ctl.GetState(out state);
                            if (state == 2) { Marshal.ReleaseComObject(ctl); continue; }
                            uint pid = 0;
                            ctl2.GetProcessId(out pid);
                            if (pid == 0) { Marshal.ReleaseComObject(ctl); continue; }

                            string pName = "";
                            try { using (var proc = Process.GetProcessById((int)pid)) pName = proc.ProcessName; }
                            catch { Marshal.ReleaseComObject(ctl); continue; }

                            if (string.IsNullOrEmpty(pName) || pName.Equals("AppVolumeHotkeys", StringComparison.OrdinalIgnoreCase))
                            {
                                Marshal.ReleaseComObject(ctl);
                                continue;
                            }
                            list.Add(new RawSession { ProcessName = pName, State = state, Volume = vol, ComOwner = ctl });
                        }
                    }
                    finally
                    {
                        if (sEnum != null) Marshal.ReleaseComObject(sEnum);
                        if (mgr != null) Marshal.ReleaseComObject(mgr);
                        if (dev != null) Marshal.ReleaseComObject(dev);
                    }
                }
            }
            catch { }
            finally
            {
                if (devices != null) Marshal.ReleaseComObject(devices);
                if (enumerator != null) Marshal.ReleaseComObject(enumerator);
            }
            return list;
        }

        private static void ReleaseAll(List<RawSession> sessions)
        {
            foreach (var s in sessions) { try { Marshal.ReleaseComObject(s.ComOwner); } catch { } }
        }

        public static Dictionary<string, SessionInfo> GetActiveAppsByInstance(AppConfig cfg)
        {
            var raw = CollectSessions();
            var map = new Dictionary<string, SessionInfo>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var s in raw.OrderByDescending(x => x.State))
                {
                    // key by process name (case-insensitive)
                    if (map.ContainsKey(s.ProcessName)) continue;
                    float v = 1f; bool m = false;
                    s.Volume.GetMasterVolume(out v);
                    s.Volume.GetMute(out m);
                    map[s.ProcessName] = new SessionInfo
                    {
                        ProcessName = s.ProcessName,
                        VolumePercent = (int)Math.Round(v * 100f),
                        IsMuted = m,
                        Group = cfg.GetGroup(s.ProcessName)
                    };
                }
            }
            finally { ReleaseAll(raw); }
            return map;
        }

        public static List<SessionInfo> GetActiveApps(AppConfig cfg)
        {
            var raw = CollectSessions();
            var map = new Dictionary<string, SessionInfo>(StringComparer.OrdinalIgnoreCase);
            try
            {
                foreach (var s in raw.OrderByDescending(x => x.State))
                {
                    if (map.ContainsKey(s.ProcessName)) continue;
                    float v = 1f; bool m = false;
                    s.Volume.GetMasterVolume(out v);
                    s.Volume.GetMute(out m);
                    map[s.ProcessName] = new SessionInfo
                    {
                        ProcessName = s.ProcessName,
                        VolumePercent = (int)Math.Round(v * 100f),
                        IsMuted = m,
                        Group = cfg.GetGroup(s.ProcessName)
                    };
                }
            }
            finally { ReleaseAll(raw); }
            return map.Values.OrderBy(x => x.ProcessName, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public class MasterInfo
        {
            public bool Available;
            public string DeviceName = "系統主輸出";
            public int VolumePercent;
            public bool IsMuted;
        }

        private static string GetDeviceFriendlyName(IMMDevice dev)
        {
            IPropertyStore store;
            if (dev.OpenPropertyStore(0, out store) != 0 || store == null) return "系統主輸出";
            try
            {
                var key = new PROPERTYKEY { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 };
                PROPVARIANT pv;
                if (store.GetValue(ref key, out pv) == 0 && pv.vt == 31 && pv.pwszVal != IntPtr.Zero)
                    return Marshal.PtrToStringUni(pv.pwszVal) ?? "系統主輸出";
                return "系統主輸出";
            }
            finally { Marshal.ReleaseComObject(store); }
        }

        public static MasterInfo GetMasterVolume()
        {
            var info = new MasterInfo();
            IMMDeviceEnumerator enumerator = null;
            IMMDevice dev = null;
            try
            {
                enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumerator());
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out dev) != 0 || dev == null) return info;
                info.DeviceName = GetDeviceFriendlyName(dev);
                Guid iidVol = typeof(IAudioEndpointVolume).GUID;
                object oVol;
                if (dev.Activate(ref iidVol, 23, IntPtr.Zero, out oVol) == 0 && oVol != null)
                {
                    var epv = (IAudioEndpointVolume)oVol;
                    try
                    {
                        float level; bool muted;
                        epv.GetMasterVolumeLevelScalar(out level);
                        epv.GetMute(out muted);
                        info.Available = true;
                        info.VolumePercent = (int)Math.Round(level * 100f);
                        info.IsMuted = muted;
                    }
                    finally { Marshal.ReleaseComObject(epv); }
                }
            }
            catch { }
            finally
            {
                if (dev != null) Marshal.ReleaseComObject(dev);
                if (enumerator != null) Marshal.ReleaseComObject(enumerator);
            }
            return info;
        }

        public static void SetMasterVolume(int volumePercent, bool isMuted)
        {
            IMMDeviceEnumerator enumerator = null;
            IMMDevice dev = null;
            try
            {
                enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumerator());
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out dev) != 0 || dev == null) return;
                Guid iidVol = typeof(IAudioEndpointVolume).GUID;
                object oVol;
                if (dev.Activate(ref iidVol, 23, IntPtr.Zero, out oVol) == 0 && oVol != null)
                {
                    var epv = (IAudioEndpointVolume)oVol;
                    try
                    {
                        Guid ctx = Guid.Empty;
                        float scalar = Math.Max(0, Math.Min(100, volumePercent)) / 100f;
                        epv.SetMasterVolumeLevelScalar(scalar, ref ctx);
                        epv.SetMute(isMuted, ref ctx);
                    }
                    finally { Marshal.ReleaseComObject(epv); }
                }
            }
            catch { }
            finally
            {
                if (dev != null) Marshal.ReleaseComObject(dev);
                if (enumerator != null) Marshal.ReleaseComObject(enumerator);
            }
        }

        public static float GetMasterPeak()
        {
            IMMDeviceEnumerator enumerator = null;
            IMMDevice dev = null;
            try
            {
                enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumerator());
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out dev) != 0 || dev == null) return 0f;
                Guid iidMeter = typeof(IAudioMeterInformation).GUID;
                object oMeter;
                if (dev.Activate(ref iidMeter, 23, IntPtr.Zero, out oMeter) == 0 && oMeter != null)
                {
                    var meter = (IAudioMeterInformation)oMeter;
                    try
                    {
                        float peak;
                        if (meter.GetPeakValue(out peak) == 0) return peak;
                    }
                    finally { Marshal.ReleaseComObject(meter); }
                }
            }
            catch { }
            finally
            {
                if (dev != null) Marshal.ReleaseComObject(dev);
                if (enumerator != null) Marshal.ReleaseComObject(enumerator);
            }
            return 0f;
        }

        public static void FadeMasterTo(int targetPercent)
        {
            int target = Math.Max(0, Math.Min(100, targetPercent));
            SetMasterVolume(0, false);
            if (target <= 0) return;
            const int steps = 8;
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                float eased = 1f - (1f - t) * (1f - t);
                int v = (int)Math.Round(target * eased);
                SetMasterVolume(v, false);
                Thread.Sleep(22);
            }
        }

        public static void FadeProcessAudio(string processName, int targetPercent, bool targetMuted)
        {
            if (targetMuted || targetPercent <= 0)
            {
                SetProcessAudio(processName, targetPercent, targetMuted);
                return;
            }
            SetProcessAudio(processName, 0, false);
            const int steps = 8;
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                float eased = 1f - (1f - t) * (1f - t);
                SetProcessAudio(processName, (int)Math.Round(targetPercent * eased), false);
                Thread.Sleep(22);
            }
        }

        public static void FadeGroupUnmute(AppConfig cfg, AudioGroup group, int targetPercent)
        {
            int target = Math.Max(0, Math.Min(100, targetPercent));
            AdjustGroup(cfg, group, 0, false, 0);
            if (target <= 0) return;
            const int steps = 8;
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                float eased = 1f - (1f - t) * (1f - t);
                AdjustGroup(cfg, group, 0, false, (int)Math.Round(target * eased));
                Thread.Sleep(22);
            }
        }

        public static void SetProcessAudio(string processName, int volumePercent, bool isMuted)
        {
            var raw = CollectSessions();
            try
            {
                Guid ctx = Guid.Empty;
                float scalar = Math.Max(0, Math.Min(100, volumePercent)) / 100f;
                foreach (var s in raw)
                {
                    if (s.ProcessName.Equals(processName, StringComparison.OrdinalIgnoreCase))
                    {
                        s.Volume.SetMasterVolume(scalar, ref ctx);
                        s.Volume.SetMute(isMuted, ref ctx);
                    }
                }
            }
            finally { ReleaseAll(raw); }
        }

        public static GroupAdjustResult AdjustGroup(AppConfig cfg, AudioGroup group, int deltaPercent, bool toggleMute, int? absolutePercent = null)
        {
            var raw = CollectSessions();
            var result = new GroupAdjustResult();
            try
            {
                var matched = raw.Where(s => cfg.GetGroup(s.ProcessName) == group).ToList();
                if (matched.Count == 0) { result.HasApps = false; return result; }

                var primary = matched.OrderByDescending(x => x.State).First();
                float curVol = 1f; bool curMute = false;
                primary.Volume.GetMasterVolume(out curVol);
                primary.Volume.GetMute(out curMute);

                int targetPct = (int)Math.Round(curVol * 100f);
                bool targetMute = curMute;

                if (toggleMute) targetMute = !curMute;
                else if (absolutePercent.HasValue)
                {
                    targetPct = Math.Max(0, Math.Min(100, absolutePercent.Value));
                    if (targetPct > 0 && targetMute) targetMute = false;
                }
                else
                {
                    targetPct = Math.Max(0, Math.Min(100, targetPct + deltaPercent));
                    if (deltaPercent > 0 && targetMute) targetMute = false;
                }

                Guid ctx = Guid.Empty;
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var s in matched)
                {
                    if (toggleMute) s.Volume.SetMute(targetMute, ref ctx);
                    else
                    {
                        s.Volume.SetMasterVolume(targetPct / 100f, ref ctx);
                        if (deltaPercent > 0 || (absolutePercent.HasValue && absolutePercent.Value > 0))
                            s.Volume.SetMute(false, ref ctx);
                    }
                    names.Add(s.ProcessName);
                }

                result.HasApps = true;
                result.VolumePercent = targetPct;
                result.IsMuted = targetMute;
                result.AppNames = names.OrderBy(x => x).ToList();
                return result;
            }
            finally { ReleaseAll(raw); }
        }
    }

    /* =========================================================================
       Custom Apple HIG Controls (60fps double-buffered GDI+)
       ========================================================================= */
    class AppleCard : Panel
    {
        public ThemePalette Theme { get; set; }
        public int Radius { get; set; }
        public bool UseSecondaryBg { get; set; }

        public AppleCard()
        {
            this.DoubleBuffered = true;
            this.Radius = 16;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Theme == null) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Theme.BgGrouped);

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = GfxHelper.RoundRect(rect, Radius))
            using (var bg = new SolidBrush(UseSecondaryBg ? Theme.BgSecondary : Theme.BgCell))
            using (var border = new Pen(Theme.Border, 1f))
            {
                g.FillPath(bg, path);
                g.DrawPath(border, path);
            }
        }
    }

    class AppleSlider : Control
    {
        private int _value = 80;
        private float _animValue = 80f;
        private bool _dragging = false;
        private readonly System.Windows.Forms.Timer _animTimer;
        public Color AccentColor { get; set; }
        public ThemePalette Theme { get; set; }
        public int CapMarkerPercent { get; set; }
        public event EventHandler ValueChanged;

        public int Value
        {
            get { return _value; }
            set { SetValue(value, false); }
        }

        public void SetValue(int value, bool animate)
        {
            int clamped = Math.Max(0, Math.Min(100, value));
            _value = clamped;
            if (!animate || _dragging)
            {
                _animValue = clamped;
                _animTimer.Stop();
                Invalidate();
            }
            else if (Math.Abs(_animValue - _value) > 0.1f)
            {
                if (!_animTimer.Enabled) _animTimer.Start();
            }
        }

        public AppleSlider()
        {
            this.DoubleBuffered = true;
            this.Height = 32;
            this.CapMarkerPercent = 100;
            this.Cursor = Cursors.Hand;
            this.AccentColor = Color.FromArgb(10, 132, 255);
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            this.BackColor = Color.Transparent;

            _animTimer = new System.Windows.Forms.Timer { Interval = 15 };
            _animTimer.Tick += (s, e) =>
            {
                float diff = _value - _animValue;
                if (Math.Abs(diff) < 0.25f)
                {
                    _animValue = _value;
                    _animTimer.Stop();
                }
                else
                {
                    _animValue += diff * 0.30f;
                }
                Invalidate();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _animTimer != null) _animTimer.Dispose();
            base.Dispose(disposing);
        }

        private void UpdateFromMouse(int x)
        {
            if (!Enabled) return;
            int pad = 12;
            int usable = Math.Max(1, Width - pad * 2);
            int pct = (int)Math.Round((x - pad) * 100.0 / usable);
            pct = Math.Max(0, Math.Min(100, pct));
            if (pct != _value)
            {
                _value = pct;
                _animValue = pct;
                _animTimer.Stop();
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                _dragging = true;
                Capture = true;
                UpdateFromMouse(e.X);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_dragging) UpdateFromMouse(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_dragging) { _dragging = false; Capture = false; Invalidate(); }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Theme == null) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int pad = 12;
            float trackH = 6f;
            float trackY = (Height - trackH) / 2f;
            float trackW = Width - pad * 2;

            using (var bgPath = GfxHelper.RoundRect(new RectangleF(pad, trackY, trackW, trackH), 3f))
            using (var bgBrush = new SolidBrush(Theme.FillTrack))
                g.FillPath(bgBrush, bgPath);

            float fillW = trackW * (_animValue / 100f);
            if (fillW > 2f)
            {
                Color fillCol = Enabled ? AccentColor : Color.FromArgb(110, 110, 120);
                using (var fillPath = GfxHelper.RoundRect(new RectangleF(pad, trackY, fillW, trackH), 3f))
                using (var fillBrush = new SolidBrush(fillCol))
                    g.FillPath(fillBrush, fillPath);
            }

            if (CapMarkerPercent > 0 && CapMarkerPercent < 100)
            {
                float capX = pad + trackW * (CapMarkerPercent / 100f);
                using (var capPen = new Pen(Color.FromArgb(220, 239, 68, 68), 2f))
                    g.DrawLine(capPen, capX, trackY - 5f, capX, trackY + trackH + 5f);
            }

            float thumbSize = _dragging ? 22f : 20f;
            float thumbX = pad + fillW - thumbSize / 2f;
            float thumbY = (Height - thumbSize) / 2f;

            using (var shadow = new SolidBrush(Color.FromArgb(45, 0, 0, 0)))
                g.FillEllipse(shadow, thumbX, thumbY + 1.5f, thumbSize, thumbSize);
            using (var thumbBrush = new SolidBrush(Enabled ? Color.White : Color.FromArgb(180, 180, 185)))
                g.FillEllipse(thumbBrush, thumbX, thumbY, thumbSize, thumbSize);
            using (var thumbBorder = new Pen(Color.FromArgb(40, 0, 0, 0), 0.8f))
                g.DrawEllipse(thumbBorder, thumbX, thumbY, thumbSize, thumbSize);
        }
    }

    class AppleButton : Control
    {
        public ThemePalette Theme { get; set; }
        public bool IsProminent { get; set; }
        public bool IsDestructive { get; set; }
        private bool _hover = false;
        private bool _down = false;

        public AppleButton()
        {
            this.DoubleBuffered = true;
            this.Height = 36;
            this.Cursor = Cursors.Hand;
            this.Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold);
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            this.BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Theme == null) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Color bg, fg;
            if (IsDestructive)
            {
                bg = Theme.RedFill;
                fg = Color.White;
            }
            else if (IsProminent)
            {
                bg = Theme.AccentFill;
                fg = Color.White;
            }
            else
            {
                bg = Theme.SegmentTrack;
                fg = Theme.Label;
            }

            if (_down) bg = ControlPaint.Dark(bg, 0.08f);
            else if (_hover) bg = Theme.IsDark ? ControlPaint.Light(bg, 0.08f) : ControlPaint.Dark(bg, 0.04f);

            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var path = GfxHelper.RoundRect(rect, 10f))
            using (var brush = new SolidBrush(bg))
            {
                g.FillPath(brush, path);
            }

            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            using (var textBrush = new SolidBrush(fg))
            {
                g.DrawString(Text, Font, textBrush, rect, sf);
            }
        }
    }

    class AppleSegmented : Control
    {
        public string[] Items { get; set; }
        public ThemePalette Theme { get; set; }
        private int _selectedIndex = 0;
        private float _animIndex = 0f;
        private readonly System.Windows.Forms.Timer _animTimer;
        public event EventHandler SelectedIndexChanged;

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set { SetSelectedIndex(value, true); }
        }

        public void SetSelectedIndex(int value, bool animate)
        {
            if (Items == null || Items.Length == 0) return;
            int v = Math.Max(0, Math.Min(Items.Length - 1, value));
            bool changed = (_selectedIndex != v);
            _selectedIndex = v;

            if (!animate)
            {
                _animIndex = v;
                _animTimer.Stop();
                Invalidate();
            }
            else if (Math.Abs(_animIndex - _selectedIndex) > 0.005f)
            {
                if (!_animTimer.Enabled) _animTimer.Start();
            }

            if (changed && SelectedIndexChanged != null)
                SelectedIndexChanged(this, EventArgs.Empty);
        }

        public AppleSegmented(params string[] items)
        {
            Items = items;
            this.DoubleBuffered = true;
            this.Height = 32;
            this.Cursor = Cursors.Hand;
            this.Font = new Font("Microsoft JhengHei UI", 8.8f, FontStyle.Bold);
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            this.BackColor = Color.Transparent;

            _animTimer = new System.Windows.Forms.Timer { Interval = 15 };
            _animTimer.Tick += (s, e) =>
            {
                float diff = _selectedIndex - _animIndex;
                if (Math.Abs(diff) < 0.015f)
                {
                    _animIndex = _selectedIndex;
                    _animTimer.Stop();
                }
                else
                {
                    _animIndex += diff * 0.28f; // smooth ease-out glide
                }
                Invalidate();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _animTimer != null) _animTimer.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Items != null && Items.Length > 0)
            {
                int idx = (int)Math.Floor(e.X / (Width / (double)Items.Length));
                SetSelectedIndex(idx, true);
            }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Theme == null || Items == null || Items.Length == 0) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (var trackPath = GfxHelper.RoundRect(new RectangleF(0, 0, Width - 1, Height - 1), 9f))
            using (var trackBrush = new SolidBrush(Theme.SegmentTrack))
                g.FillPath(trackBrush, trackPath);

            float itemW = (Width - 6f) / Items.Length;
            float selX = 3f + _animIndex * itemW;
            using (var selPath = GfxHelper.RoundRect(new RectangleF(selX, 3f, itemW, Height - 7f), 7f))
            using (var selBrush = new SolidBrush(Theme.SegmentSelected))
                g.FillPath(selBrush, selPath);

            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                for (int i = 0; i < Items.Length; i++)
                {
                    var r = new RectangleF(3f + i * itemW, 0, itemW, Height);
                    Color c = (i == _selectedIndex) ? Theme.Label : Theme.LabelSecondary;
                    using (var tb = new SolidBrush(c))
                        g.DrawString(Items[i], Font, tb, r, sf);
                }
            }
        }
    }

    class AppleSwitch : Control
    {
        public ThemePalette Theme { get; set; }
        private bool _checked = true;
        private float _anim = 1f;
        private readonly System.Windows.Forms.Timer _timer;
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    if (!_timer.Enabled) _timer.Start();
                    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                }
            }
        }

        public void SetCheckedSilent(bool value)
        {
            _checked = value;
            _anim = value ? 1f : 0f;
            _timer.Stop();
            Invalidate();
        }

        public AppleSwitch()
        {
            this.DoubleBuffered = true;
            this.Size = new Size(44, 24);
            this.Cursor = Cursors.Hand;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            this.BackColor = Color.Transparent;
            _timer = new System.Windows.Forms.Timer { Interval = 15 };
            _timer.Tick += (s, e) =>
            {
                float target = _checked ? 1f : 0f;
                float diff = target - _anim;
                if (Math.Abs(diff) < 0.02f) { _anim = target; _timer.Stop(); }
                else _anim += diff * 0.30f;
                Invalidate();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _timer != null) _timer.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Checked = !Checked;
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Theme == null) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color offCol = Theme.IsDark ? Color.FromArgb(57, 57, 61) : Color.FromArgb(220, 220, 226);
            Color onCol = Theme.Green;
            int r = (int)(offCol.R + (onCol.R - offCol.R) * _anim);
            int gr = (int)(offCol.G + (onCol.G - offCol.G) * _anim);
            int b = (int)(offCol.B + (onCol.B - offCol.B) * _anim);

            using (var bgPath = GfxHelper.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), (Height - 1.5f) / 2f))
            using (var bgBrush = new SolidBrush(Color.FromArgb(r, gr, b)))
                g.FillPath(bgBrush, bgPath);

            float knob = Height - 4f;
            float x = 2f + _anim * (Width - knob - 4f);
            using (var sh = new SolidBrush(Color.FromArgb(40, 0, 0, 0)))
                g.FillEllipse(sh, x, 2.8f, knob, knob);
            using (var kb = new SolidBrush(Color.White))
                g.FillEllipse(kb, x, 2f, knob, knob);
        }
    }

    class AppleScrollPanel : Panel
    {
        public ThemePalette Theme { get; set; }
        public readonly Panel ContentPanel;
        private int _scrollY = 0;
        private int _maxScroll = 0;
        private bool _draggingThumb = false;
        private int _dragStartY = 0;
        private int _dragStartScroll = 0;

        public AppleScrollPanel()
        {
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            ContentPanel = new Panel { Location = new Point(0, 0), Width = 400, Height = 100 };
            this.Controls.Add(ContentPanel);
            this.MouseWheel += (s, e) => ScrollBy(-e.Delta / 2);
            ContentPanel.MouseWheel += (s, e) => ScrollBy(-e.Delta / 2);
        }

        public void SetContentHeight(int h)
        {
            ContentPanel.Width = Math.Max(100, this.ClientSize.Width - 14);
            ContentPanel.Height = Math.Max(this.ClientSize.Height, h);
            RecalcScroll();
        }

        public void BindWheelRecursive(Control c)
        {
            c.MouseWheel += (s, e) => ScrollBy(-e.Delta / 2);
            foreach (Control child in c.Controls) BindWheelRecursive(child);
        }

        private void RecalcScroll()
        {
            _maxScroll = Math.Max(0, ContentPanel.Height - this.ClientSize.Height);
            if (_scrollY > _maxScroll) _scrollY = _maxScroll;
            if (_scrollY < 0) _scrollY = 0;
            ContentPanel.Top = -_scrollY;
            Invalidate();
        }

        private void ScrollBy(int delta)
        {
            if (_maxScroll <= 0) return;
            int next = Math.Max(0, Math.Min(_maxScroll, _scrollY + delta));
            if (next != _scrollY)
            {
                _scrollY = next;
                ContentPanel.Top = -_scrollY;
                Invalidate();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ContentPanel.Width = Math.Max(100, this.ClientSize.Width - 14);
            RecalcScroll();
        }

        private RectangleF GetThumbRect()
        {
            if (_maxScroll <= 0 || ContentPanel.Height <= 0) return RectangleF.Empty;
            float trackH = this.ClientSize.Height - 16f;
            float ratio = (float)this.ClientSize.Height / ContentPanel.Height;
            float thumbH = Math.Max(32f, trackH * ratio);
            float thumbY = 8f + (trackH - thumbH) * (_scrollY / (float)_maxScroll);
            return new RectangleF(this.ClientSize.Width - 10f, thumbY, 6f, thumbH);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            var thumb = GetThumbRect();
            if (!thumb.IsEmpty && e.X >= this.ClientSize.Width - 16)
            {
                _draggingThumb = true;
                _dragStartY = e.Y;
                _dragStartScroll = _scrollY;
                Capture = true;
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_draggingThumb && _maxScroll > 0)
            {
                var thumb = GetThumbRect();
                float trackH = Math.Max(1f, (this.ClientSize.Height - 16f) - thumb.Height);
                int dy = e.Y - _dragStartY;
                int next = _dragStartScroll + (int)Math.Round(dy * (_maxScroll / trackH));
                _scrollY = Math.Max(0, Math.Min(_maxScroll, next));
                ContentPanel.Top = -_scrollY;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_draggingThumb) { _draggingThumb = false; Capture = false; Invalidate(); }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (Theme == null || _maxScroll <= 0) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var thumb = GetThumbRect();
            if (thumb.IsEmpty) return;

            Color thumbColor = Theme.IsDark
                ? (_draggingThumb ? Color.FromArgb(145, 145, 156) : Color.FromArgb(88, 88, 98))
                : (_draggingThumb ? Color.FromArgb(140, 140, 150) : Color.FromArgb(190, 190, 200));

            using (var path = GfxHelper.RoundRect(thumb, 3f))
            using (var brush = new SolidBrush(thumbColor))
                g.FillPath(brush, path);
        }
    }

    /* =========================================================================
       Floating Apple HIG OSD (No-Activate, Rounded, Crisp)
       ========================================================================= */
    class OsdForm : Form
    {
        private string _title = "";
        private string _apps = "";
        private string _rightText = "";
        private int _targetPercent = 0;
        private float _displayPercent = 0f;
        private bool _isMuted = false;
        private bool _isWarning = false;
        private Color _accent = Color.FromArgb(10, 132, 255);
        private readonly System.Windows.Forms.Timer _hideTimer;
        private readonly System.Windows.Forms.Timer _animTimer;

        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_TOOLWINDOW = 0x00000080;

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        private const int SW_SHOWNOACTIVATE = 4;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOPMOST | WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        public OsdForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.Size = new Size(326, 88);
            this.BackColor = Color.FromArgb(24, 24, 28);
            this.Opacity = 0.94;
            this.DoubleBuffered = true;
            this.TopMost = true;
            this.ShowInTaskbar = false;

            _hideTimer = new System.Windows.Forms.Timer { Interval = 1500 };
            _hideTimer.Tick += (s, e) => { _hideTimer.Stop(); _animTimer.Stop(); this.Hide(); };

            _animTimer = new System.Windows.Forms.Timer { Interval = 15 };
            _animTimer.Tick += (s, e) =>
            {
                float target = _isMuted ? 0f : _targetPercent;
                float diff = target - _displayPercent;
                if (Math.Abs(diff) < 0.25f)
                {
                    _displayPercent = target;
                    _animTimer.Stop();
                }
                else
                {
                    _displayPercent += diff * 0.32f;
                }
                this.Invalidate();
            };

            using (var path = GfxHelper.RoundRect(new RectangleF(0, 0, this.Width, this.Height), 18))
                this.Region = new Region(path);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_hideTimer != null) _hideTimer.Dispose();
                if (_animTimer != null) _animTimer.Dispose();
            }
            base.Dispose(disposing);
        }

        public void ShowGroupVolume(string title, string appsText, int percent, bool isMuted, Color accent)
        {
            bool sameGroup = this.Visible && _title == title && !_isWarning;
            _title = title;
            _apps = appsText;
            _rightText = isMuted ? "已靜音" : (percent + "%");
            _targetPercent = percent;
            _isMuted = isMuted;
            _isWarning = false;
            _accent = isMuted ? Color.FromArgb(215, 0, 21) : accent;

            if (!sameGroup)
            {
                _displayPercent = isMuted ? 0f : percent;
            }
            Popup();
            if (!_animTimer.Enabled) _animTimer.Start();
            this.Update(); // Force immediate paint even under rapid WM_HOTKEY bursts
        }

        public void ShowEmpty(string title, Color accent)
        {
            _title = title;
            _apps = "目前沒有此分類的發聲程式";
            _rightText = "--";
            _targetPercent = 0;
            _displayPercent = 0f;
            _isMuted = false;
            _isWarning = true;
            _accent = accent;
            _animTimer.Stop();
            Popup();
            this.Update();
        }

        private void Popup()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            this.Location = new Point(wa.Left + (wa.Width - this.Width) / 2, wa.Bottom - this.Height - 48);
            if (!this.Visible) ShowWindow(this.Handle, SW_SHOWNOACTIVATE);
            this.Invalidate();
            _hideTimer.Stop();
            _hideTimer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (Pen borderPen = new Pen(Color.FromArgb(64, 64, 74), 1.2f))
            using (GraphicsPath borderPath = GfxHelper.RoundRect(new RectangleF(0.5f, 0.5f, this.Width - 1.5f, this.Height - 1.5f), 17.5f))
                g.DrawPath(borderPen, borderPath);

            using (Font titleFont = new Font("Microsoft JhengHei UI", 10.5f, FontStyle.Bold))
            using (Font subFont = new Font("Microsoft JhengHei UI", 8.5f))
            using (Brush textBrush = new SolidBrush(Color.FromArgb(248, 248, 252)))
            using (Brush subBrush = new SolidBrush(Color.FromArgb(165, 165, 178)))
            using (Brush accentBrush = new SolidBrush(_accent))
            {
                g.DrawString(_title, titleFont, textBrush, new PointF(18, 13));
                SizeF valSize = g.MeasureString(_rightText, titleFont);
                g.DrawString(_rightText, titleFont, _isMuted ? accentBrush : textBrush, new PointF(this.Width - valSize.Width - 18, 13));

                string clippedApps = _apps.Length > 34 ? (_apps.Substring(0, 33) + "…") : _apps;
                g.DrawString(clippedApps, subFont, subBrush, new PointF(18, 36));
            }

            if (!_isWarning)
            {
                RectangleF barBg = new RectangleF(18, 60, this.Width - 36, 9);
                using (Brush bgBrush = new SolidBrush(Color.FromArgb(52, 52, 60)))
                using (GraphicsPath bgPath = GfxHelper.RoundRect(barBg, 4.5f))
                    g.FillPath(bgBrush, bgPath);

                float fillW = barBg.Width * (_displayPercent / 100f);
                if (fillW > 0.5f)
                {
                    if (fillW < 9f) fillW = 9f;
                    RectangleF barFill = new RectangleF(barBg.X, barBg.Y, fillW, barBg.Height);
                    using (Brush fillBrush = new SolidBrush(_accent))
                    using (GraphicsPath fillPath = GfxHelper.RoundRect(barFill, 4.5f))
                        g.FillPath(fillBrush, fillPath);
                }
            }
        }
    }

    /* =========================================================================
       Apple HIG Native Desktop Mixer Window
       ========================================================================= */
    class MixerForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly AppConfig _cfg;
        private readonly Action<AudioGroup, int, bool, int?> _onGroupControl;
        private ThemePalette _theme;

        private readonly Panel _headerPanel;
        private readonly Label _titleLabel;
        private readonly Label _subtitleLabel;
        private readonly AppleSegmented _themeSegment;
        private readonly AppleButton _btnRefresh;

        private readonly Panel _masterContainer;
        private readonly AppleCard _masterCard;
        private readonly Label _masterTitleLabel;
        private readonly Label _masterDeviceLabel;
        private readonly Label _masterPctLabel;
        private readonly AppleSlider _masterSlider;
        private readonly AppleButton _masterMuteBtn;
        private readonly AppleSwitch _safeSwitch;
        private readonly Label _safeLabel;
        private readonly AppleButton _capBtn;
        private readonly Label _limiterStatusLabel;
        private bool _masterMuted = false;
        public Action OnSafeSettingsChanged;
        public Action<int> OnUserMasterAdjusted;

        private readonly Panel _cardsContainer;
        private readonly AppleScrollPanel _appsScrollPanel;
        private readonly Label _listHeaderLabel;

        private readonly Dictionary<AudioGroup, AppleCard> _cards = new Dictionary<AudioGroup, AppleCard>();
        private readonly Dictionary<AudioGroup, AppleSlider> _sliders = new Dictionary<AudioGroup, AppleSlider>();
        private readonly Dictionary<AudioGroup, Label> _pctLabels = new Dictionary<AudioGroup, Label>();
        private readonly Dictionary<AudioGroup, Label> _hintLabels = new Dictionary<AudioGroup, Label>();
        private readonly Dictionary<AudioGroup, AppleButton> _muteButtons = new Dictionary<AudioGroup, AppleButton>();
        private readonly Dictionary<string, Label> _rowVolLabels = new Dictionary<string, Label>(StringComparer.OrdinalIgnoreCase);

        private readonly object _audioWorkerLock = new object();
        private readonly AutoResetEvent _audioWorkerSignal = new AutoResetEvent(false);
        private AudioGroup? _queuedGroup = null;
        private int _queuedVolume = 0;
        private bool _hasQueuedMaster = false;
        private int _queuedMasterVol = 0;
        private bool _queuedMasterMute = false;
        private bool _queuedMasterFade = false;
        private volatile bool _workerRunning = true;
        private bool _updatingUi = false;

        public MixerForm(AppConfig cfg, Action<AudioGroup, int, bool, int?> onGroupControl)
        {
            _cfg = cfg;
            _onGroupControl = onGroupControl;
            _theme = _cfg.DarkMode ? ThemePalette.Dark() : ThemePalette.Light();

            this.Text = "快捷聲源混音器";
            this.Size = new Size(650, 680);
            this.MinimumSize = new Size(600, 590);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.DoubleBuffered = true;
            this.Font = new Font("Microsoft JhengHei UI", 9.5f);
            this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? CreateAppIcon();

            // Dedicated MTA background worker thread for zero-lag audio volume writes
            var worker = new Thread(() =>
            {
                while (_workerRunning)
                {
                    _audioWorkerSignal.WaitOne();
                    if (!_workerRunning) break;
                    while (_workerRunning)
                    {
                        AudioGroup? grp = null;
                        int val = 0;
                        bool doMaster = false;
                        int mVol = 0;
                        bool mMute = false;

                        lock (_audioWorkerLock)
                        {
                            if (_hasQueuedMaster)
                            {
                                doMaster = true;
                                mVol = _queuedMasterVol;
                                mMute = _queuedMasterMute;
                                _hasQueuedMaster = false;
                            }
                            else if (_queuedGroup.HasValue)
                            {
                                grp = _queuedGroup;
                                val = _queuedVolume;
                                _queuedGroup = null;
                            }
                        }

                        if (!doMaster && !grp.HasValue) break;
                        try
                        {
                            if (doMaster)
                            {
                                if (!mMute && _queuedMasterFade)
                                {
                                    _queuedMasterFade = false;
                                    AudioSessionEngine.FadeMasterTo(mVol);
                                }
                                else
                                {
                                    AudioSessionEngine.SetMasterVolume(mVol, mMute);
                                }
                            }
                            else if (grp.HasValue) _onGroupControl(grp.Value, 0, false, val);
                        }
                        catch { }
                    }
                }
            });
            worker.IsBackground = true;
            worker.SetApartmentState(ApartmentState.MTA);
            worker.Start();

            // Top Header
            _headerPanel = new Panel { Dock = DockStyle.Top, Height = 74, Padding = new Padding(20, 14, 20, 8) };
            _titleLabel = new Label
            {
                Text = "快捷聲源混音器",
                Font = new Font("Microsoft JhengHei UI", 16f, FontStyle.Bold),
                Location = new Point(20, 12),
                AutoSize = true
            };
            _subtitleLabel = new Label
            {
                Text = "免虛擬音效卡 · 三軌固定快捷鍵同時生效",
                Font = new Font("Microsoft JhengHei UI", 8.8f),
                Location = new Point(22, 44),
                AutoSize = true
            };
            _themeSegment = new AppleSegmented("淺色", "深色")
            {
                Size = new Size(104, 32)
            };
            _themeSegment.SetSelectedIndex(_cfg.DarkMode ? 1 : 0, false);
            _themeSegment.SelectedIndexChanged += (s, e) =>
            {
                _cfg.DarkMode = (_themeSegment.SelectedIndex == 1);
                _cfg.Save();
                ApplyTheme();
                RefreshData();
            };

            _btnRefresh = new AppleButton
            {
                Text = "重新整理",
                Size = new Size(88, 32)
            };
            _btnRefresh.Click += (s, e) => RefreshData();

            _headerPanel.Controls.Add(_titleLabel);
            _headerPanel.Controls.Add(_subtitleLabel);
            _headerPanel.Controls.Add(_themeSegment);
            _headerPanel.Controls.Add(_btnRefresh);
            _headerPanel.Resize += (s, e) =>
            {
                _btnRefresh.Location = new Point(_headerPanel.ClientSize.Width - _btnRefresh.Width - 20, 20);
                _themeSegment.Location = new Point(_btnRefresh.Left - _themeSegment.Width - 10, 20);
            };

            // Master Global Volume Bar + Anti-Ear-Blast Protection Bar
            _masterContainer = new Panel { Dock = DockStyle.Top, Height = 122, Padding = new Padding(20, 4, 20, 8) };
            _masterCard = new AppleCard { Dock = DockStyle.Fill, Radius = 16, Theme = _theme };
            _masterTitleLabel = new Label
            {
                Text = "全域音量",
                Font = new Font("Microsoft JhengHei UI", 11.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 159, 10),
                BackColor = Color.Transparent,
                Location = new Point(16, 12),
                AutoSize = true
            };
            _masterDeviceLabel = new Label
            {
                Text = "Ctrl + Num+ / Num- · Num0 靜音",
                Font = new Font("Microsoft JhengHei UI", 8f),
                BackColor = Color.Transparent,
                Location = new Point(16, 38),
                Size = new Size(192, 20)
            };
            _masterSlider = new AppleSlider
            {
                Height = 34,
                AccentColor = Color.FromArgb(255, 159, 10),
                CapMarkerPercent = _cfg.SafeProtectEnabled ? _cfg.MasterCapPercent : 100,
                Theme = _theme
            };
            _masterPctLabel = new Label
            {
                Text = "--%",
                Font = new Font("Microsoft JhengHei UI", 11f, FontStyle.Bold),
                BackColor = Color.Transparent,
                Size = new Size(56, 24),
                TextAlign = ContentAlignment.MiddleRight
            };
            _masterMuteBtn = new AppleButton
            {
                Text = "靜音",
                Size = new Size(76, 34),
                Theme = _theme
            };

            _safeSwitch = new AppleSwitch { Theme = _theme };
            _safeSwitch.SetCheckedSilent(_cfg.SafeProtectEnabled);
            _safeLabel = new Label
            {
                Text = "防爆音保護（峰值壓限＋漸入）",
                Font = new Font("Microsoft JhengHei UI", 8.5f, FontStyle.Bold),
                BackColor = Color.Transparent,
                AutoSize = true
            };
            _capBtn = new AppleButton
            {
                Text = "上限 " + _cfg.MasterCapPercent + "%",
                Size = new Size(88, 26),
                Font = new Font("Microsoft JhengHei UI", 8.3f, FontStyle.Bold),
                Theme = _theme
            };
            _limiterStatusLabel = new Label
            {
                Text = _cfg.SafeProtectEnabled ? "監控保護中" : "已停用",
                Font = new Font("Microsoft JhengHei UI", 8.3f),
                BackColor = Color.Transparent,
                Size = new Size(124, 22),
                TextAlign = ContentAlignment.MiddleRight
            };

            _safeSwitch.CheckedChanged += (s, e) =>
            {
                _cfg.SafeProtectEnabled = _safeSwitch.Checked;
                _cfg.Save();
                _masterSlider.CapMarkerPercent = _cfg.SafeProtectEnabled ? _cfg.MasterCapPercent : 100;
                _masterSlider.Invalidate();
                _limiterStatusLabel.Text = _cfg.SafeProtectEnabled ? "監控保護中" : "已停用";
                _limiterStatusLabel.ForeColor = _cfg.SafeProtectEnabled ? _theme.Green : _theme.LabelSecondary;
                if (OnSafeSettingsChanged != null) OnSafeSettingsChanged();
            };

            _capBtn.Click += (s, e) =>
            {
                int nextCap = _cfg.MasterCapPercent == 40 ? 60 : (_cfg.MasterCapPercent == 60 ? 80 : (_cfg.MasterCapPercent == 80 ? 100 : 40));
                _cfg.MasterCapPercent = nextCap;
                _cfg.Save();
                _capBtn.Text = nextCap == 100 ? "上限 無" : ("上限 " + nextCap + "%");
                _capBtn.Invalidate();
                _masterSlider.CapMarkerPercent = _cfg.SafeProtectEnabled ? _cfg.MasterCapPercent : 100;
                _masterSlider.Invalidate();
                if (_cfg.SafeProtectEnabled && _masterSlider.Value > nextCap)
                {
                    _masterSlider.SetValue(nextCap, true);
                    _masterPctLabel.Text = nextCap + "%";
                    lock (_audioWorkerLock) { _hasQueuedMaster = true; _queuedMasterVol = nextCap; _queuedMasterMute = _masterMuted; _queuedMasterFade = false; }
                    _audioWorkerSignal.Set();
                }
                if (OnSafeSettingsChanged != null) OnSafeSettingsChanged();
            };

            _masterCard.Resize += (s, e) =>
            {
                int w = _masterCard.ClientSize.Width;
                _masterMuteBtn.Location = new Point(w - 16 - _masterMuteBtn.Width, 18);
                _masterPctLabel.Location = new Point(_masterMuteBtn.Left - 8 - _masterPctLabel.Width, 23);
                int sliderLeft = 208;
                int sliderRight = _masterPctLabel.Left - 8;
                _masterSlider.Location = new Point(sliderLeft, 18);
                _masterSlider.Width = Math.Max(80, sliderRight - sliderLeft);

                int row2Y = 70;
                _safeSwitch.Location = new Point(16, row2Y);
                _safeLabel.Location = new Point(68, row2Y + 4);
                _limiterStatusLabel.Location = new Point(w - 16 - _limiterStatusLabel.Width, row2Y + 2);
                _capBtn.Location = new Point(_limiterStatusLabel.Left - 10 - _capBtn.Width, row2Y - 1);
            };

            _masterSlider.ValueChanged += (s, e) =>
            {
                if (_updatingUi) return;
                int v = _masterSlider.Value;
                if (_cfg.SafeProtectEnabled && v > _cfg.MasterCapPercent)
                {
                    v = _cfg.MasterCapPercent;
                    _masterSlider.SetValue(v, false);
                }
                bool wasMuted = _masterMuted;
                if (v > 0 && _masterMuted) _masterMuted = false;
                _masterPctLabel.Text = v + "%";
                _masterPctLabel.ForeColor = _theme.Label;
                _masterMuteBtn.Text = "靜音";
                _masterMuteBtn.IsDestructive = false;
                _masterMuteBtn.Invalidate();
                if (OnUserMasterAdjusted != null) OnUserMasterAdjusted(v);
                lock (_audioWorkerLock)
                {
                    _hasQueuedMaster = true;
                    _queuedMasterVol = v;
                    _queuedMasterMute = false;
                    _queuedMasterFade = (wasMuted && _cfg.SafeProtectEnabled);
                }
                _audioWorkerSignal.Set();
            };

            _masterMuteBtn.Click += (s, e) =>
            {
                bool wasMuted = _masterMuted;
                _masterMuted = !_masterMuted;
                int v = _masterSlider.Value;
                if (_cfg.SafeProtectEnabled && !_masterMuted && v > _cfg.MasterCapPercent)
                {
                    v = _cfg.MasterCapPercent;
                    _masterSlider.SetValue(v, true);
                }
                _masterPctLabel.Text = _masterMuted ? "靜音" : (v + "%");
                _masterPctLabel.ForeColor = _masterMuted ? _theme.RedFill : _theme.Label;
                _masterMuteBtn.Text = _masterMuted ? "取消靜音" : "靜音";
                _masterMuteBtn.IsDestructive = _masterMuted;
                _masterMuteBtn.Invalidate();
                if (OnUserMasterAdjusted != null) OnUserMasterAdjusted(v);
                lock (_audioWorkerLock)
                {
                    _hasQueuedMaster = true;
                    _queuedMasterVol = v;
                    _queuedMasterMute = _masterMuted;
                    _queuedMasterFade = (wasMuted && !_masterMuted && _cfg.SafeProtectEnabled);
                }
                _audioWorkerSignal.Set();
            };

            _masterCard.Controls.Add(_masterTitleLabel);
            _masterCard.Controls.Add(_masterDeviceLabel);
            _masterCard.Controls.Add(_masterSlider);
            _masterCard.Controls.Add(_masterPctLabel);
            _masterCard.Controls.Add(_masterMuteBtn);
            _masterCard.Controls.Add(_safeSwitch);
            _masterCard.Controls.Add(_safeLabel);
            _masterCard.Controls.Add(_capBtn);
            _masterCard.Controls.Add(_limiterStatusLabel);
            _masterContainer.Controls.Add(_masterCard);

            // 3 Group Cards
            _cardsContainer = new Panel { Dock = DockStyle.Top, Height = 192, Padding = new Padding(14, 4, 14, 10) };
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));

            grid.Controls.Add(CreateGroupCard(AudioGroup.Game, "遊戲", "Ctrl + Num4 / 1 · 7靜音", Color.FromArgb(10, 132, 255)), 0, 0);
            grid.Controls.Add(CreateGroupCard(AudioGroup.Media, "媒體", "Ctrl + Num5 / 2 · 8靜音", Color.FromArgb(48, 209, 88)), 1, 0);
            grid.Controls.Add(CreateGroupCard(AudioGroup.Chat, "聊天", "Ctrl + Num6 / 3 · 9靜音", Color.FromArgb(167, 139, 250)), 2, 0);
            _cardsContainer.Controls.Add(grid);

            // Section Title
            var listTitleBar = new Panel { Dock = DockStyle.Top, Height = 32, Padding = new Padding(22, 6, 20, 4) };
            _listHeaderLabel = new Label
            {
                Text = "發聲中的應用程式（點擊膠囊一鍵分類）",
                Font = new Font("Microsoft JhengHei UI", 9f, FontStyle.Bold),
                Dock = DockStyle.Fill
            };
            listTitleBar.Controls.Add(_listHeaderLabel);

            // App List Panel (Custom macOS-style Dark/Light Scrollbar)
            _appsScrollPanel = new AppleScrollPanel { Dock = DockStyle.Fill, Theme = _theme };

            this.Controls.Add(_appsScrollPanel);
            this.Controls.Add(listTitleBar);
            this.Controls.Add(_cardsContainer);
            this.Controls.Add(_masterContainer);
            this.Controls.Add(_headerPanel);

            this.HandleCreated += (s, e) => UpdateTitleBarTheme();
            this.FormClosing += (s, e) =>
            {
                if (e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    this.Hide();
                }
            };

            ApplyTheme();
        }

        private Icon CreateAppIcon()
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var path = GfxHelper.RoundRect(new RectangleF(1, 1, 30, 30), 8))
                using (var bg = new SolidBrush(Color.FromArgb(10, 132, 255)))
                    g.FillPath(bg, path);
                using (var bar = new SolidBrush(Color.White))
                {
                    g.FillRectangle(bar, 8, 15, 4, 10);
                    g.FillRectangle(bar, 14, 9, 4, 16);
                    g.FillRectangle(bar, 20, 12, 4, 13);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        private void UpdateTitleBarTheme()
        {
            try
            {
                int useDark = _theme.IsDark ? 1 : 0;
                DwmSetWindowAttribute(this.Handle, 20, ref useDark, sizeof(int));
            }
            catch { }
        }

        private AppleCard CreateGroupCard(AudioGroup group, string title, string hotkeyHint, Color accent)
        {
            var card = new AppleCard { Dock = DockStyle.Fill, Margin = new Padding(6), Padding = new Padding(14), Theme = _theme };

            var lblTitle = new Label
            {
                Text = title,
                Font = new Font("Microsoft JhengHei UI", 12.5f, FontStyle.Bold),
                ForeColor = accent,
                BackColor = Color.Transparent,
                Location = new Point(14, 12),
                AutoSize = true
            };

            var lblPct = new Label
            {
                Text = "--%",
                Font = new Font("Microsoft JhengHei UI", 11f, FontStyle.Bold),
                BackColor = Color.Transparent,
                Size = new Size(84, 24),
                TextAlign = ContentAlignment.MiddleRight
            };

            var lblHint = new Label
            {
                Text = hotkeyHint,
                Font = new Font("Microsoft JhengHei UI", 8f),
                BackColor = Color.Transparent,
                Location = new Point(14, 42),
                AutoSize = true
            };

            var slider = new AppleSlider
            {
                Height = 34,
                AccentColor = accent,
                Theme = _theme
            };
            var btnMute = new AppleButton
            {
                Text = "靜音",
                Height = 36,
                Theme = _theme
            };

            card.Resize += (s, e) =>
            {
                int w = card.ClientSize.Width;
                int pad = 14;
                lblPct.Location = new Point(w - pad - lblPct.Width, 13);
                // AppleSlider has 12px internal thumb padding on each side, so align track edges exactly with pad
                int sPad = Math.Max(2, pad - 12);
                slider.Location = new Point(sPad, 72);
                slider.Width = Math.Max(60, w - sPad * 2);
                btnMute.Location = new Point(pad, 118);
                btnMute.Width = Math.Max(60, w - pad * 2);
            };

            slider.ValueChanged += (s, e) =>
            {
                if (_updatingUi) return;
                int v = slider.Value;
                _cfg.GroupVolumes[group] = v;
                if (v > 0 && _cfg.GroupMutes[group]) _cfg.GroupMutes[group] = false;
                lblPct.Text = v + "%";
                lblPct.ForeColor = _theme.Label;
                btnMute.Text = "靜音";
                btnMute.IsDestructive = false;
                btnMute.Invalidate();
                UpdateRowVolumeLabels(group, v, false);
                lock (_audioWorkerLock)
                {
                    _queuedGroup = group;
                    _queuedVolume = v;
                }
                _audioWorkerSignal.Set();
            };

            btnMute.Click += (s, e) =>
            {
                bool nextMute = !_cfg.GroupMutes[group];
                _cfg.GroupMutes[group] = nextMute;
                _cfg.Save();
                _onGroupControl(group, 0, true, null);
                RefreshTopCardsOnly();
                UpdateRowVolumeLabels(group, _cfg.GroupVolumes[group], nextMute);
            };

            card.Controls.Add(lblTitle);
            card.Controls.Add(lblPct);
            card.Controls.Add(lblHint);
            card.Controls.Add(slider);
            card.Controls.Add(btnMute);

            _cards[group] = card;
            _sliders[group] = slider;
            _pctLabels[group] = lblPct;
            _hintLabels[group] = lblHint;
            _muteButtons[group] = btnMute;
            return card;
        }

        private void ApplyTheme()
        {
            _theme = _cfg.DarkMode ? ThemePalette.Dark() : ThemePalette.Light();
            this.BackColor = _theme.BgGrouped;
            this.ForeColor = _theme.Label;
            _headerPanel.BackColor = _theme.BgGrouped;
            _masterContainer.BackColor = _theme.BgGrouped;
            _masterCard.Theme = _theme; _masterCard.Invalidate();
            _masterSlider.Theme = _theme; _masterSlider.Invalidate();
            _masterDeviceLabel.ForeColor = _theme.LabelSecondary;
            _masterPctLabel.ForeColor = _masterMuted ? _theme.RedFill : _theme.Label;
            _masterMuteBtn.Theme = _theme; _masterMuteBtn.Invalidate();
            _safeSwitch.Theme = _theme; _safeSwitch.Invalidate();
            _safeLabel.ForeColor = _theme.Label;
            _capBtn.Theme = _theme; _capBtn.Invalidate();
            _limiterStatusLabel.ForeColor = _cfg.SafeProtectEnabled ? _theme.Green : _theme.LabelSecondary;
            _cardsContainer.BackColor = _theme.BgGrouped;
            _appsScrollPanel.BackColor = _theme.BgGrouped;
            _appsScrollPanel.ContentPanel.BackColor = _theme.BgGrouped;
            _appsScrollPanel.Theme = _theme;
            _appsScrollPanel.Invalidate();

            _titleLabel.ForeColor = _theme.Label;
            _subtitleLabel.ForeColor = _theme.LabelSecondary;
            _listHeaderLabel.ForeColor = _theme.LabelSecondary;

            _themeSegment.Theme = _theme; _themeSegment.Invalidate();
            _btnRefresh.Theme = _theme; _btnRefresh.Invalidate();

            foreach (AudioGroup g in new[] { AudioGroup.Game, AudioGroup.Media, AudioGroup.Chat })
            {
                _cards[g].Theme = _theme; _cards[g].Invalidate();
                _sliders[g].Theme = _theme; _sliders[g].Invalidate();
                _pctLabels[g].ForeColor = _theme.Label;
                _hintLabels[g].ForeColor = _theme.LabelSecondary;
                _muteButtons[g].Theme = _theme; _muteButtons[g].Invalidate();
            }

            if (IsHandleCreated) UpdateTitleBarTheme();
        }

        public void RefreshData()
        {
            _updatingUi = true;
            try
            {
                var master = AudioSessionEngine.GetMasterVolume();
                if (master.Available)
                {
                    _masterMuted = master.IsMuted;
                    _masterSlider.Enabled = true;
                    _masterSlider.SetValue(master.VolumePercent, false);
                    _masterPctLabel.Text = master.IsMuted ? "靜音" : (master.VolumePercent + "%");
                    _masterPctLabel.ForeColor = master.IsMuted ? _theme.RedFill : _theme.Label;
                    _masterMuteBtn.Text = master.IsMuted ? "取消靜音" : "靜音";
                    _masterMuteBtn.IsDestructive = master.IsMuted;
                    _masterMuteBtn.Invalidate();
                }

                var apps = AudioSessionEngine.GetActiveApps(_cfg);

                foreach (AudioGroup g in new[] { AudioGroup.Game, AudioGroup.Media, AudioGroup.Chat })
                {
                    var grpApps = apps.Where(a => a.Group == g).ToList();
                    int vol = _cfg.GroupVolumes[g];
                    bool muted = _cfg.GroupMutes[g];
                    _sliders[g].Enabled = true;
                    _sliders[g].SetValue(vol, false);
                    _pctLabels[g].Text = muted ? "靜音" : (grpApps.Count > 0 ? (vol + "%") : (vol + "% · 空"));
                    _pctLabels[g].ForeColor = muted ? _theme.RedFill : (grpApps.Count > 0 ? _theme.Label : _theme.LabelSecondary);
                    _muteButtons[g].Text = muted ? "取消靜音" : "靜音";
                    _muteButtons[g].IsDestructive = muted;
                    _muteButtons[g].Invalidate();
                }

                var container = _appsScrollPanel.ContentPanel;
                container.SuspendLayout();
                container.Controls.Clear();
                _rowVolLabels.Clear();

                if (apps.Count == 0)
                {
                    container.Controls.Add(new Label
                    {
                        Text = "目前沒有偵測到正在發聲的應用程式。",
                        ForeColor = _theme.LabelSecondary,
                        AutoSize = true,
                        Location = new Point(22, 12)
                    });
                    _appsScrollPanel.SetContentHeight(60);
                }
                else
                {
                    int y = 4;
                    int rowW = Math.Max(460, _appsScrollPanel.ClientSize.Width - 40);
                    foreach (var app in apps)
                    {
                        var row = new AppleCard
                        {
                            Location = new Point(20, y),
                            Size = new Size(rowW, 50),
                            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                            Radius = 12,
                            Theme = _theme
                        };

                        var lblName = new Label
                        {
                            Text = app.ProcessName,
                            Font = new Font("Microsoft JhengHei UI", 10f, FontStyle.Bold),
                            ForeColor = _theme.Label,
                            BackColor = Color.Transparent,
                            Location = new Point(16, 14),
                            AutoSize = true
                        };

                        var lblVol = new Label
                        {
                            Text = app.IsMuted ? "已靜音" : (app.VolumePercent + "%"),
                            Font = new Font("Microsoft JhengHei UI", 9.5f, FontStyle.Bold),
                            ForeColor = app.IsMuted ? _theme.RedFill : _theme.LabelSecondary,
                            BackColor = Color.Transparent,
                            Location = new Point(rowW - 238, 15),
                            Size = new Size(64, 22),
                            TextAlign = ContentAlignment.MiddleRight,
                            Anchor = AnchorStyles.Top | AnchorStyles.Right
                        };

                        var seg = new AppleSegmented("遊戲", "媒體", "聊天")
                        {
                            Location = new Point(rowW - 164, 9),
                            Size = new Size(150, 32),
                            Anchor = AnchorStyles.Top | AnchorStyles.Right,
                            Theme = _theme
                        };
                        seg.SetSelectedIndex(app.Group == AudioGroup.Game ? 0 : (app.Group == AudioGroup.Media ? 1 : 2), false);

                        string pName = app.ProcessName;
                        seg.SelectedIndexChanged += (s, e) =>
                        {
                            if (_updatingUi) return;
                            AudioGroup newG = seg.SelectedIndex == 0 ? AudioGroup.Game : (seg.SelectedIndex == 1 ? AudioGroup.Media : AudioGroup.Chat);
                            _cfg.SetGroup(pName, newG);

                            // Apply target track's remembered volume & mute state to this moved app!
                            int targetVol = _cfg.GroupVolumes[newG];
                            bool targetMute = _cfg.GroupMutes[newG];
                            lblVol.Text = targetMute ? "已靜音" : (targetVol + "%");
                            lblVol.ForeColor = targetMute ? _theme.RedFill : _theme.LabelSecondary;
                            ThreadPool.QueueUserWorkItem(_ =>
                            {
                                try
                                {
                                    if (_cfg.SafeProtectEnabled && !targetMute)
                                        AudioSessionEngine.FadeProcessAudio(pName, targetVol, false);
                                    else
                                        AudioSessionEngine.SetProcessAudio(pName, targetVol, targetMute);
                                }
                                catch { }
                            });
                            RefreshTopCardsOnly();
                        };

                        row.Controls.Add(lblName);
                        row.Controls.Add(lblVol);
                        row.Controls.Add(seg);
                        _rowVolLabels[app.ProcessName] = lblVol;
                        container.Controls.Add(row);
                        _appsScrollPanel.BindWheelRecursive(row);
                        y += 58;
                    }
                    _appsScrollPanel.SetContentHeight(y + 14);
                }
                container.ResumeLayout();
            }
            finally
            {
                _updatingUi = false;
            }
        }

        private void RefreshTopCardsOnly()
        {
            _updatingUi = true;
            try
            {
                var apps = AudioSessionEngine.GetActiveApps(_cfg);
                foreach (AudioGroup g in new[] { AudioGroup.Game, AudioGroup.Media, AudioGroup.Chat })
                {
                    var grpApps = apps.Where(a => a.Group == g).ToList();
                    int vol = _cfg.GroupVolumes[g];
                    bool muted = _cfg.GroupMutes[g];
                    _sliders[g].Enabled = true;
                    _sliders[g].SetValue(vol, true);
                    _pctLabels[g].Text = muted ? "靜音" : (grpApps.Count > 0 ? (vol + "%") : (vol + "% · 空"));
                    _pctLabels[g].ForeColor = muted ? _theme.RedFill : (grpApps.Count > 0 ? _theme.Label : _theme.LabelSecondary);
                    _muteButtons[g].Text = muted ? "取消靜音" : "靜音";
                    _muteButtons[g].IsDestructive = muted;
                    _muteButtons[g].Invalidate();
                }
            }
            finally { _updatingUi = false; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _workerRunning = false;
                _audioWorkerSignal.Set();
                _audioWorkerSignal.Dispose();
            }
            base.Dispose(disposing);
        }

        public void SetLimiterActiveUi(bool active)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)(() =>
                {
                    if (!_cfg.SafeProtectEnabled) { _limiterStatusLabel.Text = "已停用"; _limiterStatusLabel.ForeColor = _theme.LabelSecondary; return; }
                    if (active)
                    {
                        _limiterStatusLabel.Text = "⚡ 自動壓限中";
                        _limiterStatusLabel.ForeColor = _theme.RedFill;
                    }
                    else
                    {
                        _limiterStatusLabel.Text = "監控保護中";
                        _limiterStatusLabel.ForeColor = _theme.Green;
                    }
                }));
            }
            catch { }
        }

        public void SyncMasterAnimated(int pct, bool muted)
        {
            _updatingUi = true;
            try
            {
                _masterMuted = muted;
                _masterSlider.Enabled = true;
                _masterSlider.SetValue(pct, true);
                _masterPctLabel.Text = muted ? "靜音" : (pct + "%");
                _masterPctLabel.ForeColor = muted ? _theme.RedFill : _theme.Label;
                _masterMuteBtn.Text = muted ? "取消靜音" : "靜音";
                _masterMuteBtn.IsDestructive = muted;
                _masterMuteBtn.Invalidate();
            }
            finally { _updatingUi = false; }
        }

        public void SyncGroupAnimated(AudioGroup group, int pct, bool muted)
        {
            if (!_sliders.ContainsKey(group)) return;
            _updatingUi = true;
            try
            {
                _sliders[group].Enabled = true;
                _sliders[group].SetValue(pct, true);
                _pctLabels[group].Text = muted ? "靜音" : (pct + "%");
                _pctLabels[group].ForeColor = muted ? _theme.RedFill : _theme.Label;
                _muteButtons[group].Text = muted ? "取消靜音" : "靜音";
                _muteButtons[group].IsDestructive = muted;
                _muteButtons[group].Invalidate();
                UpdateRowVolumeLabels(group, pct, muted);
            }
            finally { _updatingUi = false; }
        }

        private void UpdateRowVolumeLabels(AudioGroup group, int pct, bool muted)
        {
            foreach (var kv in _rowVolLabels)
            {
                if (_cfg.GetGroup(kv.Key) == group)
                {
                    kv.Value.Text = muted ? "已靜音" : (pct + "%");
                    kv.Value.ForeColor = muted ? _theme.RedFill : _theme.LabelSecondary;
                }
            }
        }
    }

    class HotkeyWindow : NativeWindow, IDisposable
    {
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_CONTROL = 0x0002;
        private readonly List<int> _ids = new List<int>();
        public Action<int> OnHotkey;

        public HotkeyWindow() { this.CreateHandle(new CreateParams()); }

        public List<string> RegisterAll()
        {
            var failed = new List<string>();
            var map = new[]
            {
                Tuple.Create(1, 0x64u, "Ctrl + Num4 (遊戲+)"),
                Tuple.Create(2, 0x61u, "Ctrl + Num1 (遊戲-)"),
                Tuple.Create(3, 0x67u, "Ctrl + Num7 (遊戲靜音)"),
                Tuple.Create(4, 0x65u, "Ctrl + Num5 (媒體+)"),
                Tuple.Create(5, 0x62u, "Ctrl + Num2 (媒體-)"),
                Tuple.Create(6, 0x68u, "Ctrl + Num8 (媒體靜音)"),
                Tuple.Create(7, 0x66u, "Ctrl + Num6 (聊天+)"),
                Tuple.Create(8, 0x63u, "Ctrl + Num3 (聊天-)"),
                Tuple.Create(9, 0x69u, "Ctrl + Num9 (聊天靜音)"),
                Tuple.Create(10, 0x6Bu, "Ctrl + Num+ (全域+)"),
                Tuple.Create(11, 0x6Du, "Ctrl + Num- (全域-)"),
                Tuple.Create(12, 0x60u, "Ctrl + Num0 (全域靜音)")
            };
            foreach (var item in map)
            {
                if (RegisterHotKey(this.Handle, item.Item1, MOD_CONTROL, item.Item2)) _ids.Add(item.Item1);
                else failed.Add(item.Item3);
            }
            return failed;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && OnHotkey != null) OnHotkey(m.WParam.ToInt32());
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            foreach (int id in _ids) UnregisterHotKey(this.Handle, id);
            _ids.Clear();
            this.DestroyHandle();
        }
    }

    class TrayApp : ApplicationContext
    {
        private readonly AppConfig _cfg;
        private readonly NotifyIcon _tray;
        private readonly HotkeyWindow _hotkeys;
        private readonly OsdForm _osd;
        private readonly MixerForm _mixer;
        private const string StartupRegKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "AppVolumeHotkeys";

        private static readonly Color MasterColor = Color.FromArgb(255, 159, 10);
        private static readonly Color GameColor = Color.FromArgb(10, 132, 255);
        private static readonly Color MediaColor = Color.FromArgb(48, 209, 88);
        private static readonly Color ChatColor = Color.FromArgb(167, 139, 250);

        private readonly GroupCache _masterCache = new GroupCache();
        private bool _hkHasMasterWrite = false;
        private int _hkMasterVol = 0;
        private bool _hkMasterMute = false;
        private bool _hkMasterFade = false;
        private readonly object _limiterLock = new object();
        private bool _isLimiting = false;
        private int _preLimitMasterVol = -1;
        private DateTime _lastPeakHit = DateTime.MinValue;
        private DateTime _lastUserMasterChange = DateTime.MinValue;

        private class GroupCache
        {
            public bool HasApps;
            public int VolumePercent;
            public bool IsMuted;
            public string AppNamesText = "";
            public DateTime LastSynced = DateTime.MinValue;
        }

        private readonly Dictionary<AudioGroup, GroupCache> _groupCache = new Dictionary<AudioGroup, GroupCache>
        {
            { AudioGroup.Game, new GroupCache() },
            { AudioGroup.Media, new GroupCache() },
            { AudioGroup.Chat, new GroupCache() }
        };
        private readonly object _hkWorkerLock = new object();
        private readonly AutoResetEvent _hkWorkerSignal = new AutoResetEvent(false);
        private readonly Dictionary<AudioGroup, Tuple<int, bool>> _hkPendingWrites = new Dictionary<AudioGroup, Tuple<int, bool>>();
        private volatile bool _hkWorkerRunning = true;

        public TrayApp(bool showWindowOnStart)
        {
            _cfg = AppConfig.Load();
            _osd = new OsdForm();
            _mixer = new MixerForm(_cfg, ControlGroup);
            _mixer.OnUserMasterAdjusted = (v) =>
            {
                lock (_limiterLock)
                {
                    _isLimiting = false;
                    _preLimitMasterVol = -1;
                    _lastUserMasterChange = DateTime.UtcNow;
                }
            };
            _mixer.OnSafeSettingsChanged = () =>
            {
                lock (_limiterLock)
                {
                    _isLimiting = false;
                    _preLimitMasterVol = -1;
                }
            };
            _hotkeys = new HotkeyWindow { OnHotkey = HandleHotkey };
            var failed = _hotkeys.RegisterAll();

            // Dedicated MTA background watcher: auto-apply track volume/mute to newly launched apps
            var newAppWatcher = new Thread(() =>
            {
                var knownApps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                bool initialized = false;
                while (_hkWorkerRunning)
                {
                    Thread.Sleep(750);
                    if (!_hkWorkerRunning) break;
                    try
                    {
                        var current = AudioSessionEngine.GetActiveAppsByInstance(_cfg);
                        bool listChanged = false;

                        foreach (var kv in current)
                        {
                            string pName = kv.Key;
                            var info = kv.Value;
                            if (!knownApps.Contains(pName))
                            {
                                knownApps.Add(pName);
                                if (initialized) listChanged = true;

                                // Auto-sync new app (or out-of-sync app on first detect) to its group's remembered volume & mute
                                int targetVol = _cfg.GroupVolumes[info.Group];
                                bool targetMute = _cfg.GroupMutes[info.Group];
                                if (Math.Abs(info.VolumePercent - targetVol) > 1 || info.IsMuted != targetMute)
                                {
                                    AudioSessionEngine.SetProcessAudio(pName, targetVol, targetMute);
                                    listChanged = true;
                                }
                            }
                        }

                        // Remove closed apps so re-launching them later will auto-sync again
                        var closed = knownApps.Where(k => !current.ContainsKey(k)).ToList();
                        if (closed.Count > 0)
                        {
                            foreach (var c in closed) knownApps.Remove(c);
                            if (initialized) listChanged = true;
                        }

                        initialized = true;

                        if (listChanged && _mixer.Visible && !_mixer.IsDisposed && _mixer.IsHandleCreated)
                        {
                            _mixer.BeginInvoke((Action)(() => _mixer.RefreshData()));
                        }
                    }
                    catch { }
                }
            });
            newAppWatcher.IsBackground = true;
            newAppWatcher.SetApartmentState(ApartmentState.MTA);
            newAppWatcher.Start();

            // Dedicated MTA background Auto Peak Limiter (checks every 35ms, <0.1% CPU)
            var limiterThread = new Thread(() =>
            {
                while (_hkWorkerRunning)
                {
                    Thread.Sleep(35);
                    if (!_hkWorkerRunning || !_cfg.SafeProtectEnabled) continue;
                    try
                    {
                        // Pause limiter briefly right after user manually adjusts master volume
                        DateTime lastUser;
                        lock (_limiterLock) lastUser = _lastUserMasterChange;
                        if ((DateTime.UtcNow - lastUser).TotalMilliseconds < 350) continue;

                        var m = AudioSessionEngine.GetMasterVolume();
                        if (!m.Available || m.IsMuted) continue;

                        // 1. Enforce Master Volume Safety Cap
                        if (m.VolumePercent > _cfg.MasterCapPercent)
                        {
                            AudioSessionEngine.SetMasterVolume(_cfg.MasterCapPercent, false);
                            if (_mixer.Visible) _mixer.BeginInvoke((Action)(() => _mixer.SyncMasterAnimated(_cfg.MasterCapPercent, false)));
                            continue;
                        }

                        // 2. Real-time Peak Limiter (catches sudden loud spikes / ear blasts)
                        float peak = AudioSessionEngine.GetMasterPeak();
                        const float triggerPeak = 0.85f;
                        const float targetPeak = 0.72f;

                        if (peak > triggerPeak && m.VolumePercent > 6)
                        {
                            int duckVol;
                            lock (_limiterLock)
                            {
                                if (!_isLimiting)
                                {
                                    _isLimiting = true;
                                    _preLimitMasterVol = m.VolumePercent;
                                }
                                _lastPeakHit = DateTime.UtcNow;
                                duckVol = Math.Max(6, (int)Math.Floor(m.VolumePercent * (targetPeak / peak)));
                            }
                            if (duckVol < m.VolumePercent)
                            {
                                AudioSessionEngine.SetMasterVolume(duckVol, false);
                                if (_mixer.Visible)
                                {
                                    _mixer.SetLimiterActiveUi(true);
                                    _mixer.BeginInvoke((Action)(() => _mixer.SyncMasterAnimated(duckVol, false)));
                                }
                            }
                        }
                        else
                        {
                            bool shouldRecover = false;
                            int restoreTarget = -1;
                            lock (_limiterLock)
                            {
                                if (_isLimiting && (DateTime.UtcNow - _lastPeakHit).TotalMilliseconds > 1100 && peak < 0.70f)
                                {
                                    shouldRecover = true;
                                    restoreTarget = Math.Min(_preLimitMasterVol, _cfg.MasterCapPercent);
                                }
                            }
                            if (shouldRecover && restoreTarget > 0)
                            {
                                int nextVol = Math.Min(restoreTarget, m.VolumePercent + 2);
                                AudioSessionEngine.SetMasterVolume(nextVol, false);
                                bool done = (nextVol >= restoreTarget);
                                if (done)
                                {
                                    lock (_limiterLock) { _isLimiting = false; _preLimitMasterVol = -1; }
                                }
                                if (_mixer.Visible)
                                {
                                    if (done) _mixer.SetLimiterActiveUi(false);
                                    _mixer.BeginInvoke((Action)(() => _mixer.SyncMasterAnimated(nextVol, false)));
                                }
                            }
                        }
                    }
                    catch { }
                }
            });
            limiterThread.IsBackground = true;
            limiterThread.SetApartmentState(ApartmentState.MTA);
            limiterThread.Start();

            // Dedicated MTA background thread for non-blocking hotkey volume writes
            var hkWorker = new Thread(() =>
            {
                while (_hkWorkerRunning)
                {
                    _hkWorkerSignal.WaitOne();
                    if (!_hkWorkerRunning) break;
                    while (_hkWorkerRunning)
                    {
                        bool doMaster = false;
                        int mVol = 0;
                        bool mMute = false;
                        KeyValuePair<AudioGroup, Tuple<int, bool>>? work = null;
                        lock (_hkWorkerLock)
                        {
                            if (_hkHasMasterWrite)
                            {
                                doMaster = true;
                                mVol = _hkMasterVol;
                                mMute = _hkMasterMute;
                                _hkHasMasterWrite = false;
                            }
                            else if (_hkPendingWrites.Count > 0)
                            {
                                var first = _hkPendingWrites.First();
                                work = first;
                                _hkPendingWrites.Remove(first.Key);
                            }
                        }
                        if (!doMaster && !work.HasValue) break;
                        try
                        {
                            if (doMaster)
                            {
                                if (!mMute && _hkMasterFade)
                                {
                                    _hkMasterFade = false;
                                    AudioSessionEngine.FadeMasterTo(mVol);
                                }
                                else
                                {
                                    AudioSessionEngine.SetMasterVolume(mVol, mMute);
                                }
                            }
                            else
                            {
                                var grp = work.Value.Key;
                                int targetVol = work.Value.Value.Item1;
                                bool targetMute = work.Value.Value.Item2;
                                var res = AudioSessionEngine.AdjustGroup(_cfg, grp, 0, false, targetVol);
                                if (res.HasApps && res.IsMuted != targetMute)
                                {
                                    AudioSessionEngine.AdjustGroup(_cfg, grp, 0, true, null);
                                }
                            }
                        }
                        catch { }
                    }
                }
            });
            hkWorker.IsBackground = true;
            hkWorker.SetApartmentState(ApartmentState.MTA);
            hkWorker.Start();

            _tray = new NotifyIcon
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? CreateIcon(),
                Text = "快捷聲源混音器 (遊戲 / 媒體 / 聊天)",
                Visible = true,
                ContextMenuStrip = BuildMenu()
            };
            _tray.DoubleClick += (s, e) => OpenMixer();

            if (failed.Count > 0)
            {
                _tray.ShowBalloonTip(4000, "部分快捷鍵被其他程式佔用", string.Join("\n", failed), ToolTipIcon.Warning);
            }
            if (showWindowOnStart)
            {
                OpenMixer();
            }
            else if (failed.Count == 0)
            {
                _osd.ShowGroupVolume("快捷聲源混音器已就緒", "遊戲(4/1) · 媒體(5/2) · 聊天(6/3)", 100, false, GameColor);
            }
        }

        private void OpenMixer()
        {
            _mixer.RefreshData();
            _mixer.Show();
            _mixer.Activate();
        }

        private Icon CreateIcon()
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (var path = GfxHelper.RoundRect(new RectangleF(1, 1, 30, 30), 8))
                using (var bg = new SolidBrush(Color.FromArgb(10, 132, 255)))
                    g.FillPath(bg, path);
                using (var b1 = new SolidBrush(Color.White))
                {
                    g.FillRectangle(b1, 8, 15, 4, 10);
                    g.FillRectangle(b1, 14, 9, 4, 16);
                    g.FillRectangle(b1, 20, 12, 4, 13);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        private ContextMenuStrip BuildMenu()
        {
            var menu = new ContextMenuStrip();
            var openItem = new ToolStripMenuItem("開啟混音器與分類設定") { Font = new Font("Microsoft JhengHei UI", 9f, FontStyle.Bold) };
            openItem.Click += (s, e) => OpenMixer();

            var showcaseItem = new ToolStripMenuItem("開啟 Apple HIG 展示頁");
            showcaseItem.Click += (s, e) =>
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "showcase", "index.html");
                if (File.Exists(path)) Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            };

            var k0 = new ToolStripMenuItem("全域：Ctrl + Num+ / Num- (Num0 靜音)") { Enabled = false };
            var k1 = new ToolStripMenuItem("遊戲：Ctrl + Num4 / Num1 (Num7 靜音)") { Enabled = false };
            var k2 = new ToolStripMenuItem("媒體：Ctrl + Num5 / Num2 (Num8 靜音)") { Enabled = false };
            var k3 = new ToolStripMenuItem("聊天：Ctrl + Num6 / Num3 (Num9 靜音)") { Enabled = false };

            var stepMenu = new ToolStripMenuItem("每次調整幅度");
            foreach (int val in new[] { 2, 5, 10 })
            {
                int v = val;
                var sub = new ToolStripMenuItem(v + "%") { Checked = (_cfg.Step == v) };
                sub.Click += (s, e) =>
                {
                    _cfg.Step = v;
                    _cfg.Save();
                    foreach (ToolStripMenuItem item in stepMenu.DropDownItems) item.Checked = (item.Text == v + "%");
                };
                stepMenu.DropDownItems.Add(sub);
            }

            var startupItem = new ToolStripMenuItem("開機自動啟動") { CheckOnClick = true, Checked = IsStartupEnabled() };
            startupItem.CheckedChanged += (s, e) => SetStartup(startupItem.Checked);

            var exitItem = new ToolStripMenuItem("結束");
            exitItem.Click += (s, e) =>
            {
                _hkWorkerRunning = false;
                _hkWorkerSignal.Set();
                _tray.Visible = false;
                _tray.Dispose();
                _hotkeys.Dispose();
                _osd.Dispose();
                _mixer.Dispose();
                Application.Exit();
            };

            menu.Items.Add(openItem);
            menu.Items.Add(showcaseItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(k0);
            menu.Items.Add(k1);
            menu.Items.Add(k2);
            menu.Items.Add(k3);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(stepMenu);
            menu.Items.Add(startupItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);
            return menu;
        }

        private void HandleHotkey(int id)
        {
            switch (id)
            {
                case 1: HandleHotkeyFast(AudioGroup.Game, +_cfg.Step, false); break;
                case 2: HandleHotkeyFast(AudioGroup.Game, -_cfg.Step, false); break;
                case 3: HandleHotkeyFast(AudioGroup.Game, 0, true); break;
                case 4: HandleHotkeyFast(AudioGroup.Media, +_cfg.Step, false); break;
                case 5: HandleHotkeyFast(AudioGroup.Media, -_cfg.Step, false); break;
                case 6: HandleHotkeyFast(AudioGroup.Media, 0, true); break;
                case 7: HandleHotkeyFast(AudioGroup.Chat, +_cfg.Step, false); break;
                case 8: HandleHotkeyFast(AudioGroup.Chat, -_cfg.Step, false); break;
                case 9: HandleHotkeyFast(AudioGroup.Chat, 0, true); break;
                case 10: HandleMasterHotkeyFast(+_cfg.Step, false); break;
                case 11: HandleMasterHotkeyFast(-_cfg.Step, false); break;
                case 12: HandleMasterHotkeyFast(0, true); break;
            }
        }

        private void HandleMasterHotkeyFast(int delta, bool toggleMute)
        {
            if ((DateTime.UtcNow - _masterCache.LastSynced).TotalSeconds > 2.0)
            {
                var snap = AudioSessionEngine.GetMasterVolume();
                _masterCache.HasApps = snap.Available;
                _masterCache.VolumePercent = snap.VolumePercent;
                _masterCache.IsMuted = snap.IsMuted;
                _masterCache.AppNamesText = snap.DeviceName;
            }
            _masterCache.LastSynced = DateTime.UtcNow;
            if (!_masterCache.HasApps) return;

            bool wasMuted = _masterCache.IsMuted;
            bool hitCap = false;
            if (toggleMute)
            {
                _masterCache.IsMuted = !_masterCache.IsMuted;
            }
            else
            {
                int nextVol = Math.Max(0, Math.Min(100, _masterCache.VolumePercent + delta));
                if (_cfg.SafeProtectEnabled && nextVol > _cfg.MasterCapPercent)
                {
                    nextVol = _cfg.MasterCapPercent;
                    hitCap = true;
                }
                _masterCache.VolumePercent = nextVol;
                if (delta > 0 && _masterCache.IsMuted) _masterCache.IsMuted = false;
            }

            if (_cfg.SafeProtectEnabled && !_masterCache.IsMuted && _masterCache.VolumePercent > _cfg.MasterCapPercent)
                _masterCache.VolumePercent = _cfg.MasterCapPercent;

            lock (_limiterLock)
            {
                _isLimiting = false;
                _preLimitMasterVol = -1;
                _lastUserMasterChange = DateTime.UtcNow;
            }

            string sub = hitCap ? ("已達防爆音安全上限 (" + _cfg.MasterCapPercent + "%)") : _masterCache.AppNamesText;
            _osd.ShowGroupVolume("全域音量", sub, _masterCache.VolumePercent, _masterCache.IsMuted, MasterColor);
            if (_mixer.Visible) _mixer.SyncMasterAnimated(_masterCache.VolumePercent, _masterCache.IsMuted);

            lock (_hkWorkerLock)
            {
                _hkHasMasterWrite = true;
                _hkMasterVol = _masterCache.VolumePercent;
                _hkMasterMute = _masterCache.IsMuted;
                _hkMasterFade = (wasMuted && !_masterCache.IsMuted && _cfg.SafeProtectEnabled);
            }
            _hkWorkerSignal.Set();
        }

        private void HandleHotkeyFast(AudioGroup group, int delta, bool toggleMute)
        {
            string label = group == AudioGroup.Game ? "遊戲" : (group == AudioGroup.Media ? "媒體" : "聊天");
            Color color = group == AudioGroup.Game ? GameColor : (group == AudioGroup.Media ? MediaColor : ChatColor);
            var cache = _groupCache[group];

            // Refresh baseline from Windows only if stale (> 2 seconds since last hotkey)
            if ((DateTime.UtcNow - cache.LastSynced).TotalSeconds > 2.0)
            {
                var snap = AudioSessionEngine.AdjustGroup(_cfg, group, 0, false, null);
                cache.HasApps = snap.HasApps;
                cache.VolumePercent = snap.VolumePercent;
                cache.IsMuted = snap.IsMuted;
                cache.AppNamesText = string.Join(", ", snap.AppNames);
            }
            cache.LastSynced = DateTime.UtcNow;

            if (!cache.HasApps)
            {
                _osd.ShowEmpty(label, color);
                return;
            }

            if (toggleMute)
            {
                cache.IsMuted = !cache.IsMuted;
            }
            else
            {
                cache.VolumePercent = Math.Max(0, Math.Min(100, cache.VolumePercent + delta));
                if (delta > 0 && cache.IsMuted) cache.IsMuted = false;
            }
            _cfg.GroupVolumes[group] = cache.VolumePercent;
            _cfg.GroupMutes[group] = cache.IsMuted;
            _cfg.Save();

            // 1. Instant 0ms UI + 60fps smooth animations (never blocks WM_PAINT!)
            _osd.ShowGroupVolume(label, cache.AppNamesText, cache.VolumePercent, cache.IsMuted, color);
            if (_mixer.Visible) _mixer.SyncGroupAnimated(group, cache.VolumePercent, cache.IsMuted);

            // 2. Enqueue actual Core Audio write on dedicated MTA background thread
            lock (_hkWorkerLock)
            {
                _hkPendingWrites[group] = Tuple.Create(cache.VolumePercent, cache.IsMuted);
            }
            _hkWorkerSignal.Set();
        }

        private void ControlGroup(AudioGroup group, int delta, bool toggleMute, int? absPct)
        {
            var res = AudioSessionEngine.AdjustGroup(_cfg, group, delta, toggleMute, absPct);
            if (absPct.HasValue)
            {
                _cfg.GroupVolumes[group] = absPct.Value;
                _cfg.Save();
            }
            if (res.HasApps)
            {
                var cache = _groupCache[group];
                cache.HasApps = true;
                cache.VolumePercent = res.VolumePercent;
                cache.IsMuted = res.IsMuted;
                cache.AppNamesText = string.Join(", ", res.AppNames);
                cache.LastSynced = DateTime.UtcNow;
                _cfg.GroupVolumes[group] = res.VolumePercent;
                _cfg.GroupMutes[group] = res.IsMuted;
            }
        }

        private bool IsStartupEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(StartupRegKey, false))
                    return key != null && key.GetValue(AppName) != null;
            }
            catch { return false; }
        }

        private void SetStartup(bool enable)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(StartupRegKey, true))
                {
                    if (key == null) return;
                    if (enable) key.SetValue(AppName, "\"" + Application.ExecutablePath + "\"");
                    else key.DeleteValue(AppName, false);
                }
            }
            catch { }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool showOnStart = args.Any(a => a.Equals("--show", StringComparison.OrdinalIgnoreCase));
            bool createdNew;
            using (var mutex = new Mutex(true, "AppVolumeHotkeys_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew) return;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayApp(showOnStart));
            }
        }
    }
}
