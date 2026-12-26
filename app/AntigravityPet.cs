using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace AibaiIIUPet
{
    public enum PetState
    {
        Idle = 0,       // 佛系泡茶摸鱼
        Coding = 1,     // 戴黑框眼镜 + 环绕全息屏狂敲代码
        GeekLab = 2,    // 戴黄色工程帽 + 示波器波形 + 光学透镜调光路
        Ready = 3,      // 撒星星 + 举奖杯与香槟庆祝
        Blocked = 4,    // 冒黑烟 + 全息灵魂出窍 + 掀翻键盘抓狂（亦作为茶力耗尽罢工形态）
        Nap = 5,        // 趴在休眠舱软垫上呼呼打盹 Zzz
        Thinking = 6    // 托腮沉思 + 冒像素思考云朵泡泡与灵感小灯泡
    }

    public class PetConfig
    {
        public const int MAX_TEA_POWER = 200;
        public const int TEA_PER_CUP = 10;

        public string PetName { get; set; }
        public double Left { get; set; }
        public double Top { get; set; }
        public double Scale { get; set; }
        public bool Topmost { get; set; }
        public bool HideOnFullscreen { get; set; }
        public string BubbleMode { get; set; }           // always | off
        public int BubbleStaySeconds { get; set; }       // 对话与吐槽气泡停留秒数 (默认 50s，0=常驻直到点击)
        public string RoastEngine { get; set; }          // agy_local | local_fast | custom_api
        public string AgyModelTier { get; set; }         // 兼容旧字段
        public string VisionModel { get; set; }          // 👀 看屏识图锐评使用的模型 ID
        public string ChatModel { get; set; }            // 💬 桌面聊天问答使用的模型 ID
        public string ExploreModel { get; set; }         // 🧭 自主探索资料圈 & /compact 压缩使用的模型 ID
        public int AutoRoastIntervalMin { get; set; }    // 0=off, 5, 10, 15, 30, 60
        public int CompactThreshold { get; set; }        // 自动运行 /compact 的轮数阈值 (默认 6)
        public List<string> KnowledgeRoots { get; set; } // 资料圈根目录列表
        public string CustomApiUrl { get; set; }
        public string CustomApiKey { get; set; }
        public string CustomApiModel { get; set; }
        public int PomodoroMinutes { get; set; }
        public int TeaFedCount { get; set; }             // 历史累计投喂热茶总杯数
        public int TeaPower { get; set; }                // 当前剩余茶力值 (0 ~ 200，归零直接罢工！)
        public bool TeaPowerInitialized { get; set; }    // 标记是否已完成旧存档茶力值折算迁移
        public int CompletedTasksCount { get; set; }
        public int ToolCallsCount { get; set; }
        public string ManualModeLock { get; set; }       // auto | idle | thinking | coding | geek | nap | blocked | ready
        public string SeasonOutfit { get; set; }         // auto | winter | summer | none
        public bool AutoRoam { get; set; }               // 待机时是否在屏幕上自由漫游溜达
        public string EphemeralCleanupMode { get; set; } // archive | keep | delete
        public string ActiveSkin { get; set; }           // antigravity | classic_dango | custom:<file.png>
        public string Language { get; set; }             // zh | en
        public string CustomPersona { get; set; }        // 自定义 AI 人设提示词（留空则使用当前皮肤内置人设）
        public bool MonitorAlertOnError { get; set; }    // 监控到模型不可用/异常报错时自动弹窗告警
        public bool AutoOpenMonitorOnMultiProject { get; set; } // 多个项目同时运行时自动展开进程监控屏
        public int MonitorAutoHideIdleMin { get; set; }  // 已完成/待命项目自动从监控屏移除的分钟数 (0=手动, 默认 5 分钟)

        public PetConfig()
        {
            PetName = "antigravity_pet";
            CustomPersona = "";
            MonitorAlertOnError = true;
            AutoOpenMonitorOnMultiProject = true;
            MonitorAutoHideIdleMin = 5;
            Left = -1;
            Top = -1;
            Scale = 1.0;
            Topmost = true;
            HideOnFullscreen = true;
            BubbleMode = "always";
            BubbleStaySeconds = 50;
            RoastEngine = "agy_local";
            AgyModelTier = "gemini-4-hydrogen-low";
            VisionModel = "gemini-4-hydrogen-low";
            ChatModel = "gemini-helium-low";
            ExploreModel = "gemini-helium-low";
            AutoRoastIntervalMin = 15;
            CompactThreshold = 6;
            KnowledgeRoots = new List<string>
            {
                Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", ".."))
            };
            CustomApiUrl = "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions";
            CustomApiKey = "";
            CustomApiModel = "gemini-2.5-flash";
            PomodoroMinutes = 25;
            TeaFedCount = 0;
            TeaPower = 60;
            TeaPowerInitialized = false;
            CompletedTasksCount = 0;
            ToolCallsCount = 0;
            ManualModeLock = "auto";
            SeasonOutfit = "winter";
            AutoRoam = true;
            EphemeralCleanupMode = "archive";
            ActiveSkin = "antigravity";
            Language = "zh";
        }
    }

    public static class I18n
    {
        public static bool IsEn(string lang)
        {
            return string.Equals((lang ?? "").Trim(), "en", StringComparison.OrdinalIgnoreCase);
        }

        public static string T(string lang, string zh, string en)
        {
            return IsEn(lang) ? en : zh;
        }
    }

    public static class AuroraTheme
    {
        public static readonly System.Windows.Media.FontFamily AgyFont =
            new System.Windows.Media.FontFamily("Segoe UI Variable Text, Segoe UI, Microsoft YaHei UI");
        public static readonly System.Windows.Media.FontFamily TeaFont =
            new System.Windows.Media.FontFamily("Microsoft YaHei UI");

        public static System.Windows.Media.LinearGradientBrush Grad(
            double x0, double y0, double x1, double y1,
            params System.Windows.Media.GradientStop[] stops)
        {
            var b = new System.Windows.Media.LinearGradientBrush
            {
                StartPoint = new System.Windows.Point(x0, y0),
                EndPoint = new System.Windows.Point(x1, y1)
            };
            foreach (var st in stops) b.GradientStops.Add(st);
            return b;
        }

        public static System.Windows.Media.GradientStop Stop(double offset, byte a, byte r, byte g, byte b)
        {
            return new System.Windows.Media.GradientStop(System.Windows.Media.Color.FromArgb(a, r, g, b), offset);
        }

        public static System.Windows.Media.GradientStop Stop(double offset, byte r, byte g, byte b)
        {
            return new System.Windows.Media.GradientStop(System.Windows.Media.Color.FromRgb(r, g, b), offset);
        }

        public static System.Windows.Media.Brush PrismBorderBrush()
        {
            return Grad(0, 0, 1, 1,
                Stop(0.0, 56, 189, 248),
                Stop(0.38, 99, 102, 241),
                Stop(0.72, 168, 85, 247),
                Stop(1.0, 52, 211, 153));
        }

        public static System.Windows.Media.Effects.DropShadowEffect CardShadow(double blur, double depth, double opacity)
        {
            return new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = System.Windows.Media.Color.FromRgb(79, 98, 148),
                BlurRadius = blur,
                ShadowDepth = depth,
                Opacity = opacity
            };
        }
    }

    public static class EnvPaths
    {
        public static string GetPluginRoot()
        {
            return System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."));
        }

        public static string GetEnvRoot()
        {
            string root = GetPluginRoot();
            string dirName = System.IO.Path.GetFileName(root.TrimEnd('\\', '/'));
            if (string.IsNullOrWhiteSpace(dirName)) dirName = "Antigravity_DesktopPet";
            return System.IO.Path.GetFullPath(System.IO.Path.Combine(root, "..", dirName + "_Env"));
        }

        public static string GetAppDataDir()
        {
            string dir = System.IO.Path.Combine(GetEnvRoot(), "appdata");
            Directory.CreateDirectory(dir);
            return dir;
        }

        public static string GetMemoryDir()
        {
            string dir = System.IO.Path.Combine(GetAppDataDir(), "memory");
            Directory.CreateDirectory(dir);
            return dir;
        }

        public static string GetSkinsDir()
        {
            string dir = System.IO.Path.Combine(GetAppDataDir(), "skins");
            Directory.CreateDirectory(dir);
            return dir;
        }

        public static string GetBundledSkinsDir()
        {
            return System.IO.Path.Combine(GetPluginRoot(), "assets", "skins");
        }

        public static string GetBridgeDir()
        {
            string dir = System.IO.Path.Combine(GetAppDataDir(), "bridge");
            Directory.CreateDirectory(dir);
            return dir;
        }

        public static string GetTempDir()
        {
            string dir = System.IO.Path.Combine(GetEnvRoot(), "tmp");
            Directory.CreateDirectory(dir);
            return dir;
        }

        public static string GetNodeExe()
        {
            string p = System.IO.Path.Combine(GetEnvRoot(), "nodejs", "node.exe");
            if (File.Exists(p)) return p;

            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string dir in pathEnv.Split(';'))
            {
                string trimmed = (dir ?? "").Trim();
                if (!string.IsNullOrEmpty(trimmed))
                {
                    string cand = System.IO.Path.Combine(trimmed, "node.exe");
                    if (File.Exists(cand)) return cand;
                }
            }
            string pfNode = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "nodejs", "node.exe");
            if (File.Exists(pfNode)) return pfNode;
            string localNode = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "nodejs", "node.exe");
            if (File.Exists(localNode)) return localNode;
            return "node.exe";
        }
    }

    // =========================================================================
    // 80x76 高精度复古像素休眠舱画布（悬浮位移已解耦至 GPU TranslateTransform 实现丝滑帧率）
    // =========================================================================
    public class PixelCanvas
    {
        public const int W = 80;
        public const int H = 76;
        public readonly uint[] Buf = new uint[W * H];

        public void Clear()
        {
            Array.Clear(Buf, 0, Buf.Length);
        }

        public static uint Rgba(byte r, byte g, byte b, byte a = 255)
        {
            uint pr = (uint)(r * a / 255);
            uint pg = (uint)(g * a / 255);
            uint pb = (uint)(b * a / 255);
            return ((uint)a << 24) | (pr << 16) | (pg << 8) | pb;
        }

        public void SetPx(int x, int y, uint col)
        {
            if ((uint)x >= W || (uint)y >= H) return;
            byte a = (byte)(col >> 24);
            if (a == 0) return;
            int idx = y * W + x;
            if (a == 255)
            {
                Buf[idx] = col;
                return;
            }
            uint dst = Buf[idx];
            byte da = (byte)(dst >> 24);
            if (da == 0)
            {
                Buf[idx] = col;
                return;
            }
            int invA = 255 - a;
            byte sr = (byte)((col >> 16) & 0xFF);
            byte sg = (byte)((col >> 8) & 0xFF);
            byte sb = (byte)(col & 0xFF);
            byte dr = (byte)((dst >> 16) & 0xFF);
            byte dg = (byte)((dst >> 8) & 0xFF);
            byte db = (byte)(dst & 0xFF);

            byte or = (byte)Math.Min(255, sr + (dr * invA) / 255);
            byte og = (byte)Math.Min(255, sg + (dg * invA) / 255);
            byte ob = (byte)Math.Min(255, sb + (db * invA) / 255);
            byte oa = (byte)Math.Min(255, a + (da * invA) / 255);
            Buf[idx] = ((uint)oa << 24) | ((uint)or << 16) | ((uint)og << 8) | ob;
        }

        public void FillRect(int x0, int y0, int w, int h, uint col)
        {
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                    SetPx(x, y, col);
        }

        public void DrawRectBorder(int x0, int y0, int w, int h, uint col)
        {
            for (int x = x0; x < x0 + w; x++) { SetPx(x, y0, col); SetPx(x, y0 + h - 1, col); }
            for (int y = y0; y < y0 + h; y++) { SetPx(x0, y, col); SetPx(x0 + w - 1, y, col); }
        }

        public void FillEllipse(int cx, int cy, int rx, int ry, uint col)
        {
            double invRx2 = 1.0 / Math.Max(1, rx * rx);
            double invRy2 = 1.0 / Math.Max(1, ry * ry);
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                double dy2 = (y - cy) * (y - cy) * invRy2;
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    if ((x - cx) * (x - cx) * invRx2 + dy2 <= 1.0) SetPx(x, y, col);
                }
            }
        }
    }

    public static class CustomSkinManager
    {
        public const long MaxFileBytes = 5L * 1024L * 1024L;
        public const int MinDim = 32;
        public const int MaxDim = 2048;

        private class CachedSkin
        {
            public string Key;
            public bool IsSpritesheet;
            public int Cols;
            public int Rows;
            public int FrameW;
            public int FrameH;
            public BitmapSource FullImage;
            public BitmapSource[] Frames;
            public byte[][] AlphaMasks;
            public int MaskW;
            public int MaskH;
            public bool PreferNearest;
        }

        private static readonly object _sync = new object();
        private static readonly Dictionary<string, CachedSkin> _cache = new Dictionary<string, CachedSkin>(StringComparer.OrdinalIgnoreCase);

        public static List<string> ListCustomSkinFiles()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var list = new List<string>();
            foreach (string dir in new[] { EnvPaths.GetSkinsDir(), EnvPaths.GetBundledSkinsDir() })
            {
                try
                {
                    if (!Directory.Exists(dir)) continue;
                    foreach (string f in Directory.GetFiles(dir, "*.png"))
                    {
                        string name = System.IO.Path.GetFileName(f);
                        if (!string.IsNullOrEmpty(name) && seen.Add(name))
                            list.Add(name);
                    }
                }
                catch { }
            }
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        public static string ResolveSkinFilePath(string skinId)
        {
            if (string.IsNullOrWhiteSpace(skinId) || !skinId.StartsWith("custom:", StringComparison.OrdinalIgnoreCase))
                return null;
            string fname = System.IO.Path.GetFileName(skinId.Substring(7).Trim());
            if (string.IsNullOrEmpty(fname)) return null;

            string p1 = System.IO.Path.Combine(EnvPaths.GetSkinsDir(), fname);
            if (File.Exists(p1)) return p1;
            string p2 = System.IO.Path.Combine(EnvPaths.GetBundledSkinsDir(), fname);
            if (File.Exists(p2)) return p2;
            return null;
        }

        public static bool ValidateAndInstallSkin(string sourcePath, string lang, out string outSkinId, out string outMsg)
        {
            outSkinId = "";
            outMsg = "";
            try
            {
                if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
                {
                    outMsg = I18n.T(lang, "找不到所选文件。", "Selected file does not exist.");
                    return false;
                }
                string ext = (System.IO.Path.GetExtension(sourcePath) ?? "").ToLowerInvariant();
                if (ext != ".png")
                {
                    outMsg = I18n.T(lang,
                        "格式不支持：仅允许透明背景的 .png 图片文件（为避免出现不透明黑框并保留鼠标穿透，暂不支持 JPG/BMP）。",
                        "Unsupported format: only .png images (32-bit RGBA with transparent background) are accepted.");
                    return false;
                }
                var fi = new FileInfo(sourcePath);
                if (fi.Length <= 0 || fi.Length > MaxFileBytes)
                {
                    outMsg = I18n.T(lang,
                        string.Format("文件体积超出限制：当前 {0:0.0} KB，最大允许 5 MB。", fi.Length / 1024.0),
                        string.Format("File size out of bounds ({0:0.0} KB). Maximum allowed is 5 MB.", fi.Length / 1024.0));
                    return false;
                }

                byte[] bytes = File.ReadAllBytes(sourcePath);
                int w = 0, h = 0;
                using (var ms = new MemoryStream(bytes))
                {
                    var decoder = new PngBitmapDecoder(ms, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                    if (decoder.Frames == null || decoder.Frames.Count == 0)
                    {
                        outMsg = I18n.T(lang, "无法解析该 PNG 图像数据。", "Invalid or corrupted PNG image.");
                        return false;
                    }
                    var frame0 = decoder.Frames[0];
                    w = frame0.PixelWidth;
                    h = frame0.PixelHeight;
                }

                if (w < MinDim || h < MinDim || w > MaxDim || h > MaxDim)
                {
                    outMsg = I18n.T(lang,
                        string.Format("图片尺寸不合规范：当前 {0}×{1} px，要求宽高均在 {2} ~ {3} px 之间。", w, h, MinDim, MaxDim),
                        string.Format("Invalid dimensions ({0}x{1} px). Width and height must both be between {2} and {3} px.", w, h, MinDim, MaxDim));
                    return false;
                }

                string rawName = System.IO.Path.GetFileName(sourcePath);
                string lowerName = rawName.ToLowerInvariant();
                bool expectsSheet = lowerName.EndsWith("_sheet.png") || lowerName.EndsWith("_spritesheet.png");
                if (expectsSheet && (w < 128 || h < 224 || (w % 4) != 0 || (h % 7) != 0))
                {
                    outMsg = I18n.T(lang,
                        string.Format("检测到多状态序列帧命名 (*_sheet.png)，但尺寸 {0}×{1} 不符合 4列×7行 网格要求（宽需为4的倍数且>=128，高需为7的倍数且>=224，例如 320×532）。", w, h),
                        string.Format("Spritesheet filename (*_sheet.png) must be a 4-column x 7-row grid: width divisible by 4 (>=128), height divisible by 7 (>=224), got {0}x{1}.", w, h));
                    return false;
                }

                string safeName = SanitizeFileName(rawName);
                string destPath = System.IO.Path.Combine(EnvPaths.GetSkinsDir(), safeName);
                File.WriteAllBytes(destPath, bytes);
                lock (_sync) { _cache.Clear(); }

                outSkinId = "custom:" + safeName;
                outMsg = I18n.T(lang,
                    string.Format("形象导入成功！已保存为 {0} ({1}×{2} px，{3})。", safeName, w, h, expectsSheet ? "4×7 多状态精灵图" : "单张悬浮形象"),
                    string.Format("Skin imported! Saved {0} ({1}x{2} px, {3}).", safeName, w, h, expectsSheet ? "4x7 Multi-State Spritesheet" : "Single Floating Avatar"));
                return true;
            }
            catch (Exception ex)
            {
                outMsg = I18n.T(lang, "导入失败：" + ex.Message, "Import failed: " + ex.Message);
                return false;
            }
        }

        private static string SanitizeFileName(string name)
        {
            char[] invalid = System.IO.Path.GetInvalidFileNameChars();
            var sb = new StringBuilder();
            foreach (char ch in name)
            {
                if (Array.IndexOf(invalid, ch) >= 0) sb.Append('_');
                else sb.Append(ch);
            }
            string res = sb.ToString().Trim();
            if (string.IsNullOrEmpty(res)) res = "custom_skin.png";
            if (!res.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) res += ".png";
            return res;
        }

        private static int StateToSheetRow(PetState state)
        {
            switch (state)
            {
                case PetState.Idle: return 0;
                case PetState.Thinking: return 1;
                case PetState.Coding: return 2;
                case PetState.GeekLab: return 3;
                case PetState.Ready: return 4;
                case PetState.Blocked: return 5;
                case PetState.Nap: return 6;
                default: return 0;
            }
        }

        public static bool TryGetFrame(string skinId, PetState state, int tick, out BitmapSource frameOut, out byte[] alphaMaskOut, out int maskWOut, out int maskHOut, out bool preferNearestOut)
        {
            frameOut = null;
            alphaMaskOut = null;
            maskWOut = 0;
            maskHOut = 0;
            preferNearestOut = false;

            string path = ResolveSkinFilePath(skinId);
            if (string.IsNullOrEmpty(path)) return false;

            try
            {
                long mtime = File.GetLastWriteTimeUtc(path).Ticks;
                string cacheKey = path + "|" + mtime.ToString();
                CachedSkin skin;
                lock (_sync)
                {
                    if (!_cache.TryGetValue(cacheKey, out skin))
                    {
                        skin = LoadAndPrepareSkin(path, cacheKey);
                        if (skin != null)
                        {
                            if (_cache.Count > 12) _cache.Clear();
                            _cache[cacheKey] = skin;
                        }
                    }
                }
                if (skin == null || skin.Frames == null || skin.Frames.Length == 0) return false;

                int idx = 0;
                if (skin.IsSpritesheet)
                {
                    int row = StateToSheetRow(state) % skin.Rows;
                    int col = Math.Abs(tick) % skin.Cols;
                    idx = row * skin.Cols + col;
                }
                if (idx < 0 || idx >= skin.Frames.Length) idx = 0;

                frameOut = skin.Frames[idx];
                alphaMaskOut = skin.AlphaMasks[idx];
                maskWOut = skin.MaskW;
                maskHOut = skin.MaskH;
                preferNearestOut = skin.PreferNearest;
                return frameOut != null;
            }
            catch
            {
                return false;
            }
        }

        private static CachedSkin LoadAndPrepareSkin(string path, string cacheKey)
        {
            byte[] bytes = File.ReadAllBytes(path);
            BitmapSource src;
            using (var ms = new MemoryStream(bytes))
            {
                var decoder = new PngBitmapDecoder(ms, BitmapCreateOptions.IgnoreImageCache, BitmapCacheOption.OnLoad);
                if (decoder.Frames == null || decoder.Frames.Count == 0) return null;
                var conv = new FormatConvertedBitmap(decoder.Frames[0], PixelFormats.Pbgra32, null, 0);
                int pw = conv.PixelWidth;
                int ph = conv.PixelHeight;
                int stride = pw * 4;
                byte[] buf = new byte[ph * stride];
                conv.CopyPixels(buf, stride, 0);
                // 清除极微弱透明边缘噪点 (alpha <= 10)，保证自定义图片周围透明区彻底穿透鼠标点击
                for (int i = 0; i < buf.Length; i += 4)
                {
                    if (buf[i + 3] <= 10)
                    {
                        buf[i] = 0; buf[i + 1] = 0; buf[i + 2] = 0; buf[i + 3] = 0;
                    }
                }
                src = BitmapSource.Create(pw, ph, 96, 96, PixelFormats.Pbgra32, null, buf, stride);
                src.Freeze();
            }

            string lower = System.IO.Path.GetFileName(path).ToLowerInvariant();
            bool isSheet = (lower.EndsWith("_sheet.png") || lower.EndsWith("_spritesheet.png"))
                           && src.PixelWidth >= 128 && src.PixelHeight >= 224
                           && (src.PixelWidth % 4) == 0 && (src.PixelHeight % 7) == 0;

            var skin = new CachedSkin { Key = cacheKey, FullImage = src, IsSpritesheet = isSheet };
            if (isSheet)
            {
                skin.Cols = 4;
                skin.Rows = 7;
                skin.FrameW = src.PixelWidth / 4;
                skin.FrameH = src.PixelHeight / 7;
                skin.Frames = new BitmapSource[28];
                skin.AlphaMasks = new byte[28][];
                for (int r = 0; r < 7; r++)
                {
                    for (int c = 0; c < 4; c++)
                    {
                        var crop = new CroppedBitmap(src, new Int32Rect(c * skin.FrameW, r * skin.FrameH, skin.FrameW, skin.FrameH));
                        crop.Freeze();
                        int i = r * 4 + c;
                        skin.Frames[i] = crop;
                        int mw, mh;
                        skin.AlphaMasks[i] = BuildDownsampledAlphaMask(crop, out mw, out mh);
                        skin.MaskW = mw;
                        skin.MaskH = mh;
                    }
                }
            }
            else
            {
                skin.Cols = 1;
                skin.Rows = 1;
                skin.FrameW = src.PixelWidth;
                skin.FrameH = src.PixelHeight;
                skin.Frames = new[] { src };
                int mw, mh;
                skin.AlphaMasks = new[] { BuildDownsampledAlphaMask(src, out mw, out mh) };
                skin.MaskW = mw;
                skin.MaskH = mh;
            }
            skin.PreferNearest = (skin.FrameW <= 160 && skin.FrameH <= 160);
            return skin;
        }

        private static byte[] BuildDownsampledAlphaMask(BitmapSource bmp, out int mw, out int mh)
        {
            int pw = bmp.PixelWidth;
            int ph = bmp.PixelHeight;
            int stride = pw * 4;
            byte[] pixels = new byte[ph * stride];
            bmp.CopyPixels(pixels, stride, 0);

            int step = Math.Max(1, Math.Max(pw, ph) / 96);
            mw = Math.Max(1, (pw + step - 1) / step);
            mh = Math.Max(1, (ph + step - 1) / step);
            byte[] mask = new byte[mw * mh];

            for (int y = 0; y < ph; y++)
            {
                int my = Math.Min(mh - 1, y / step);
                int rowOff = y * stride;
                for (int x = 0; x < pw; x++)
                {
                    byte a = pixels[rowOff + x * 4 + 3];
                    int mx = Math.Min(mw - 1, x / step);
                    int idx = my * mw + mx;
                    if (a > mask[idx]) mask[idx] = a;
                }
            }
            return mask;
        }
    }

    public static class AibaiSpriteRenderer
    {
        static readonly uint ColOutline     = PixelCanvas.Rgba(62, 41, 28);
        static readonly uint ColTeaDark     = PixelCanvas.Rgba(124, 90, 63);
        static readonly uint ColTeaMid      = PixelCanvas.Rgba(181, 142, 107);
        static readonly uint ColTeaLight    = PixelCanvas.Rgba(218, 188, 154);
        static readonly uint ColTeaCream    = PixelCanvas.Rgba(243, 226, 204);
        static readonly uint ColBrass       = PixelCanvas.Rgba(217, 119, 6);
        static readonly uint ColAmberGlow   = PixelCanvas.Rgba(245, 158, 11, 180);
        static readonly uint ColAmberBright = PixelCanvas.Rgba(253, 224, 71);
        static readonly uint ColGlassBg     = PixelCanvas.Rgba(44, 33, 26, 215);
        static readonly uint ColGlassTint   = PixelCanvas.Rgba(251, 191, 36, 38);
        static readonly uint ColGlassShine  = PixelCanvas.Rgba(254, 243, 199, 95);
        static readonly uint ColHoloCyan    = PixelCanvas.Rgba(56, 189, 248, 220);
        static readonly uint ColDangoOuter  = PixelCanvas.Rgba(245, 158, 11, 200);
        static readonly uint ColDangoCore   = PixelCanvas.Rgba(253, 224, 71, 235);
        static readonly uint ColDangoHi     = PixelCanvas.Rgba(254, 249, 195, 245);
        static readonly uint ColEyeDark     = PixelCanvas.Rgba(41, 27, 20);
        static readonly uint ColWhite       = PixelCanvas.Rgba(255, 255, 255);
        static readonly uint ColBlush       = PixelCanvas.Rgba(251, 113, 133, 170);
        static readonly uint ColAlertRed    = PixelCanvas.Rgba(239, 68, 68);
        static readonly uint ColEmerald     = PixelCanvas.Rgba(16, 185, 129);
        static readonly uint ColSmokeDark   = PixelCanvas.Rgba(71, 85, 105, 210);
        static readonly uint ColSmokeLight  = PixelCanvas.Rgba(148, 163, 184, 175);

        // Antigravity 珠光极光白主题悬浮舱 & CLI 四色悬浮拱门 Logo 色板
        static readonly uint ColAgyOutline    = PixelCanvas.Rgba(20, 26, 40);
        static readonly uint ColAgyBlue       = PixelCanvas.Rgba(66, 133, 244);
        static readonly uint ColAgyRed        = PixelCanvas.Rgba(234, 67, 53);
        static readonly uint ColAgyYellow     = PixelCanvas.Rgba(251, 188, 5);
        static readonly uint ColAgyGreen      = PixelCanvas.Rgba(52, 168, 83);
        static readonly uint ColAgyCoreFace   = PixelCanvas.Rgba(240, 249, 255, 165);
        static readonly uint ColPodWhiteEdge  = PixelCanvas.Rgba(58, 74, 108);
        static readonly uint ColPodWhiteDark  = PixelCanvas.Rgba(158, 178, 214);
        static readonly uint ColPodWhiteMid   = PixelCanvas.Rgba(219, 230, 246);
        static readonly uint ColPodWhiteLight = PixelCanvas.Rgba(242, 247, 255);
        static readonly uint ColPodWhiteCream = PixelCanvas.Rgba(255, 255, 255);
        static readonly uint ColPodWhiteGlass = PixelCanvas.Rgba(216, 234, 254, 218);
        static readonly uint ColPodWhiteTint  = PixelCanvas.Rgba(236, 233, 254, 78);
        static readonly uint ColPodWhiteShine = PixelCanvas.Rgba(255, 255, 255, 195);

        private static uint AuroraTrimPixel(int idx, int span)
        {
            double t = span <= 1 ? 0.0 : (double)idx / (span - 1);
            byte r, g, b;
            if (t < 0.34)
            {
                double u = t / 0.34;
                r = (byte)(125 + (165 - 125) * u);
                g = (byte)(211 + (180 - 211) * u);
                b = 252;
            }
            else if (t < 0.68)
            {
                double u = (t - 0.34) / 0.34;
                r = (byte)(165 + (216 - 165) * u);
                g = 180;
                b = (byte)(252 + (254 - 252) * u);
            }
            else
            {
                double u = (t - 0.68) / 0.32;
                r = (byte)(216 + (110 - 216) * u);
                g = (byte)(180 + (231 - 180) * u);
                b = (byte)(254 + (183 - 254) * u);
            }
            return PixelCanvas.Rgba(r, g, b, 225);
        }

        public static void RenderFrame(PixelCanvas c, PetState state, int tick, bool isDragging, double pomodoroRatio, double teaRatio = 0.65, string outfit = "winter", int idleActivity = 0, string skinId = "antigravity")
        {
            c.Clear();

            bool isAgyLogo = !string.Equals(skinId ?? "antigravity", "classic_dango", StringComparison.OrdinalIgnoreCase);
            uint podOutline = isAgyLogo ? ColPodWhiteEdge : ColOutline;
            uint podDark    = isAgyLogo ? ColPodWhiteDark : ColTeaDark;
            uint podMid     = isAgyLogo ? ColPodWhiteMid : ColTeaMid;
            uint podLight   = isAgyLogo ? ColPodWhiteLight : ColTeaLight;
            uint podCream   = isAgyLogo ? ColPodWhiteCream : ColTeaCream;
            uint glassBg    = isAgyLogo ? ColPodWhiteGlass : ColGlassBg;
            uint glassTint  = isAgyLogo ? ColPodWhiteTint : ColGlassTint;
            uint glassShine = isAgyLogo ? ColPodWhiteShine : ColGlassShine;

            int cx = 40;
            int podTop = 14;

            // 1. 底部反重力悬浮光环与推进粒子（Antigravity 呈现四色零重力青蓝光环）
            int thrusterRx = (state == PetState.Ready || state == PetState.Coding) ? 16 : 13;
            if (tick % 4 < 2) thrusterRx += 1;
            if (teaRatio <= 0.001 && state == PetState.Blocked)
            {
                c.FillEllipse(cx, 66, 11, 2, PixelCanvas.Rgba(239, 68, 68, 85));
            }
            else if (isAgyLogo)
            {
                c.FillEllipse(cx, 66, thrusterRx, 3, PixelCanvas.Rgba(56, 189, 248, 85));
                c.FillEllipse(cx, 65, thrusterRx - 4, 2, PixelCanvas.Rgba(66, 133, 244, 195));
                uint[] agySparks = new[] { ColAgyBlue, ColAgyRed, ColAgyYellow, ColAgyGreen };
                for (int i = 0; i < 4; i++)
                {
                    int px = cx - 9 + i * 6 + ((tick + i) % 3) - 1;
                    int py = 62 + ((tick + i * 2) % 5);
                    c.SetPx(px, py, agySparks[(i + tick / 3) % 4]);
                }
            }
            else
            {
                c.FillEllipse(cx, 66, thrusterRx, 3, PixelCanvas.Rgba(245, 158, 11, 75));
                c.FillEllipse(cx, 65, thrusterRx - 4, 2, ColAmberGlow);
                for (int i = 0; i < 3; i++)
                {
                    int px = cx - 8 + i * 8 + ((tick + i * 3) % 3) - 1;
                    int py = 62 + ((tick + i * 2) % 6);
                    c.SetPx(px, py, ColAmberBright);
                }
            }

            // 2. 休眠舱顶盖与天线（Antigravity 主题使用纯白/银灰科技舱，团子使用暖茶棕舱）
            int antY = podTop - 6 + ((tick / 4) % 2);
            c.FillRect(cx - 1, antY + 2, 2, podTop - antY, podDark);
            uint ledCol = isAgyLogo ? ColAgyBlue : ColAmberBright;
            if (state == PetState.Coding) ledCol = ColHoloCyan;
            else if (state == PetState.Thinking) ledCol = (tick % 4 < 2) ? PixelCanvas.Rgba(129, 140, 248) : ColAmberBright;
            else if (state == PetState.GeekLab) ledCol = ColAgyGreen;
            else if (state == PetState.Ready) ledCol = ColEmerald;
            else if (state == PetState.Blocked) ledCol = (tick % 2 == 0) ? ColAlertRed : podDark;
            c.FillEllipse(cx, antY, 2, 2, ledCol);

            c.FillRect(24, podTop, 32, 9, podMid);
            c.FillRect(26, podTop + 1, 28, 3, podLight);
            c.FillRect(28, podTop + 1, 12, 2, podCream);
            c.FillRect(23, podTop + 6, 34, 3, podDark);
            if (isAgyLogo)
            {
                for (int ax = 24; ax <= 55; ax++)
                {
                    if (ax >= cx - 5 && ax <= cx + 4) continue;
                    c.SetPx(ax, podTop + 5, AuroraTrimPixel(ax - 24, 32));
                }
            }
            c.DrawRectBorder(23, podTop, 34, 9, podOutline);
            c.SetPx(26, podTop + 4, podOutline);
            c.SetPx(53, podTop + 4, podOutline);
            c.FillRect(cx - 5, podTop + 4, 10, 2, ledCol);

            // 3. 休眠舱透明观察玻璃舱室
            int glassY = podTop + 9;
            int glassH = 28;
            c.FillRect(25, glassY, 30, glassH, glassBg);
            c.FillRect(26, glassY + 1, 28, glassH - 2, glassTint);
            int scanY = glassY + 2 + (tick % (glassH - 4));
            c.FillRect(26, scanY, 28, 1, PixelCanvas.Rgba(56, 189, 248, isAgyLogo ? (byte)55 : (byte)38));

            // 4. 舱内角色（轻微下移至 glassY+16，为帽子和头部饰品留出充足空间，彻底杜绝帽子穿模顶盖！）
            int dangoBob = (state == PetState.Nap) ? 3 : ((tick / 3) % 2 == 0 ? 0 : 1);
            if (state == PetState.Ready) dangoBob = Math.Max(-2, -Math.Abs((int)(Math.Sin(tick * 0.8) * 2)));
            int dangoCx = cx;
            int dangoCy = glassY + 16 + dangoBob;

            if (isAgyLogo)
            {
                DrawAntigravityMascotBody(c, state, tick, dangoCx, dangoCy);
            }
            else
            {
                int dangoRx = (state == PetState.Nap) ? 11 : 10;
                int dangoRy = (state == PetState.Nap) ? 7 : 8;
                c.FillEllipse(dangoCx, dangoCy, dangoRx + 2, dangoRy + 1, PixelCanvas.Rgba(56, 189, 248, 55));
                c.FillEllipse(dangoCx, dangoCy, dangoRx, dangoRy, ColDangoOuter);
                c.FillEllipse(dangoCx, dangoCy, dangoRx - 2, dangoRy - 2, ColDangoCore);
                c.FillEllipse(dangoCx - 3, dangoCy - 3, 3, 2, ColDangoHi);
            }

            c.FillRect(dangoCx - 7, dangoCy + 1, 2, 1, ColBlush);
            c.FillRect(dangoCx + 6, dangoCy + 1, 2, 1, ColBlush);

            DrawDangoExpressionAndGear(c, state, tick, isDragging, dangoCx, dangoCy, glassY, outfit, idleActivity, isAgyLogo);
            DrawSeasonalOutfit(c, state, tick, dangoCx, dangoCy, podTop, glassY, outfit, isAgyLogo);
            DrawForegroundHeldProps(c, state, tick, isDragging, dangoCx, dangoCy, idleActivity, isAgyLogo);

            c.FillRect(27, glassY + 2, 2, glassH - 4, glassShine);
            c.FillRect(30, glassY + 4, 1, glassH - 8, PixelCanvas.Rgba(255, 255, 255, isAgyLogo ? (byte)95 : (byte)45));
            c.DrawRectBorder(24, glassY, 32, glassH, podOutline);

            // 5. 休眠舱底座与能量槽（Antigravity 为额度值蓝条，团子为茶力值琥珀条）
            int baseY = glassY + glassH;
            c.FillRect(22, baseY, 36, 9, podMid);
            c.FillRect(23, baseY + 1, 34, 2, podLight);
            if (isAgyLogo)
            {
                for (int ax = 23; ax <= 56; ax++)
                {
                    c.SetPx(ax, baseY + 2, AuroraTrimPixel(ax - 23, 34));
                }
            }
            c.FillRect(22, baseY + 6, 36, 3, podDark);
            c.DrawRectBorder(21, baseY, 38, 9, podOutline);

            c.FillRect(27, baseY + 3, 26, 3, podOutline);
            if (pomodoroRatio > 0.0)
            {
                int fillW = Math.Max(1, (int)Math.Round(24 * Math.Min(1.0, pomodoroRatio)));
                c.FillRect(28, baseY + 4, fillW, 1, ColEmerald);
            }
            else if (teaRatio > 0.001)
            {
                int teaW = Math.Max(1, (int)Math.Round(24 * Math.Min(1.0, teaRatio)));
                uint barCol = (teaRatio <= 0.15)
                    ? ((tick % 2 == 0) ? ColAlertRed : ColBrass)
                    : (isAgyLogo ? ColAgyBlue : ColBrass);
                c.FillRect(28, baseY + 4, teaW, 1, barCol);
                if (teaW >= 4)
                {
                    int pulseX = 28 + (tick % Math.Max(1, teaW - 2));
                    c.FillRect(pulseX, baseY + 4, 2, 1, isAgyLogo ? ColWhite : ColAmberBright);
                }
            }
            else
            {
                if (tick % 2 == 0) c.SetPx(28, baseY + 4, ColAlertRed);
            }

            // 6. 舱外环绕道具与粒子特效
            DrawExternalPropsAndEffects(c, state, tick, cx, podTop, glassY, baseY, outfit, idleActivity, isAgyLogo);
        }

        private static void DrawAntigravityMascotBody(PixelCanvas c, PetState state, int tick, int cx, int cy)
        {
            // 还原 Antigravity 真实悬浮拱门 Logo 轮廓：顶部绿->黄->红渐变拱顶，下沿宽阔湛蓝抛物线双翼 + 深拱底镂空！
            bool nap = (state == PetState.Nap);
            int[] outerHalfW = nap
                ? new[] { 2, 3, 4, 5, 6, 7, 8, 9, 10, 10, 11, 10, 9 }
                : new[] { 2, 3, 4, 5, 6, 7, 8, 9, 9, 10, 10, 11, 11, 11, 10, 10, 9 };
            // 对应每一行底部抛物线镂空的半宽 (<=0 表示实心)
            int[] cutoutHalfW = nap
                ? new[] { 0, 0, 0, 0, 0, 0, 1, 2,  4,  5,  6,  6, 6 }
                : new[] { 0, 0, 0, 0, 0, 0, 0, 0, 0,  1,  3,  4,  5,  6,  6,  7, 6 };
            int startDy = nap ? -5 : -9;

            c.FillEllipse(cx, cy, 12, 10, PixelCanvas.Rgba(56, 189, 248, 56));

            // 第一遍：外描边（仅围绕真实拱形外缘）
            for (int r = 0; r < outerHalfW.Length; r++)
            {
                int hw = outerHalfW[r];
                int cut = cutoutHalfW[r];
                int y = cy + startDy + r;
                for (int dx = -hw; dx < hw; dx++)
                {
                    if (cut > 0 && dx >= -cut && dx < cut) continue;
                    c.SetPx(cx + dx - 1, y, ColAgyOutline);
                    c.SetPx(cx + dx + 1, y, ColAgyOutline);
                    c.SetPx(cx + dx, y - 1, ColAgyOutline);
                    c.SetPx(cx + dx, y + 1, ColAgyOutline);
                }
            }

            // 第二遍：真实 Antigravity 四色渐变填色（左上绿->黄，顶右红->橙，中下湛蓝双翼）
            for (int r = 0; r < outerHalfW.Length; r++)
            {
                int hw = outerHalfW[r];
                int cut = cutoutHalfW[r];
                int dy = startDy + r;
                int y = cy + dy;

                for (int dx = -hw; dx < hw; dx++)
                {
                    if (cut > 0 && dx >= -cut && dx < cut) continue;
                    uint col;
                    if (dy <= -6)
                    {
                        if (dx < -1) col = ColAgyYellow;
                        else col = ColAgyRed;
                    }
                    else if (dy <= -3)
                    {
                        if (dx <= -4) col = ColAgyGreen;
                        else if (dx < 0) col = PixelCanvas.Rgba(163, 210, 90);
                        else if (dx <= 3) col = ColAgyRed;
                        else col = ColAgyRed;
                    }
                    else if (dy <= -1)
                    {
                        if (dx <= -5) col = ColAgyGreen;
                        else if (dx >= 4) col = ColAgyRed;
                        else col = PixelCanvas.Rgba(74, 158, 255); // 清亮中心湛蓝高光带
                    }
                    else
                    {
                        col = ColAgyBlue;
                    }
                    c.SetPx(cx + dx, y, col);
                }
            }

            // 拱门胸口柔和冰蓝半透明高光面罩（让黑豆眼、黑框眼镜、墨镜清晰锐利）
            c.FillRect(cx - 5, cy - 3, 10, 4, ColAgyCoreFace);

            // 抛物线拱底中央悬浮反重力能量小光点
            int orbY = cy + 6 + ((tick / 3) % 2);
            c.FillRect(cx - 2, orbY, 4, 1, ColHoloCyan);
            c.SetPx(cx - 1, orbY, ColWhite);
            c.SetPx(cx, orbY, ColWhite);
        }

        private static void DrawSeasonalOutfit(PixelCanvas c, PetState state, int tick, int cx, int cy, int podTop, int glassY, string outfit, bool isAgyLogo = false)
        {
            string eff = (outfit ?? "winter").ToLowerInvariant();
            if (eff == "auto")
            {
                int m = DateTime.Now.Month;
                eff = (m == 11 || m == 12 || m == 1 || m == 2) ? "winter" : ((m >= 5 && m <= 9) ? "summer" : "none");
            }

            if (eff == "winter")
            {
                uint scarfRed = PixelCanvas.Rgba(220, 38, 38);
                uint scarfDark = PixelCanvas.Rgba(153, 27, 27);
                uint woolWhite = PixelCanvas.Rgba(248, 250, 252);

                if (isAgyLogo)
                {
                    // Antigravity 拱门形象：围脖系在两侧蓝色双翼肩颈处，完整露出中间标志性的抛物线拱底！
                    c.FillRect(cx - 10, cy + 1, 6, 2, scarfRed);
                    c.FillRect(cx + 4, cy + 1, 6, 2, scarfRed);
                    c.SetPx(cx - 8, cy + 1, woolWhite);
                    c.SetPx(cx + 6, cy + 1, woolWhite);
                    c.FillRect(cx - 10, cy + 3, 5, 1, scarfDark);
                    c.FillRect(cx + 5, cy + 3, 5, 1, scarfDark);
                    int tailSwing = (tick / 4) % 2;
                    c.FillRect(cx + 6 + tailSwing, cy + 2, 3, 4, scarfRed);
                    c.FillRect(cx + 6 + tailSwing, cy + 5, 3, 1, woolWhite);

                    if (state != PetState.GeekLab)
                    {
                        // 严格限制帽子与顶部绒球在玻璃舱内部 (y >= glassY + 2)，彻底杜绝穿模顶盖！
                        int brimY = Math.Max(glassY + 6, cy - 8);
                        c.FillRect(cx - 6, brimY, 12, 2, woolWhite);
                        c.FillRect(cx - 5, brimY - 2, 10, 2, scarfRed);
                        c.FillRect(cx - 3, brimY - 3, 6, 1, scarfRed);
                        c.SetPx(cx - 2, brimY - 1, woolWhite);
                        c.SetPx(cx + 2, brimY - 1, woolWhite);
                        int pomX = cx + (((tick / 5) % 2 == 0) ? 0 : 1);
                        int pomY = Math.Max(glassY + 2, brimY - 5);
                        c.FillRect(pomX - 1, pomY, 3, 2, ColPodWhiteEdge);
                        c.FillRect(pomX, pomY, 2, 1, woolWhite);
                    }
                }
                else
                {
                    // 经典团子暖红针织像素围脖与冬日毛线帽（同步限制绝不穿模顶盖）
                    c.FillRect(cx - 8, cy + 5, 16, 3, scarfRed);
                    for (int sx = cx - 7; sx < cx + 7; sx += 3)
                    {
                        c.SetPx(sx, cy + 6, woolWhite);
                    }
                    c.FillRect(cx - 8, cy + 7, 16, 1, scarfDark);
                    int tailSwing = (tick / 4) % 2;
                    c.FillRect(cx + 4 + tailSwing, cy + 7, 3, 4, scarfRed);
                    c.FillRect(cx + 4 + tailSwing, cy + 10, 3, 1, woolWhite);

                    if (state != PetState.GeekLab)
                    {
                        int brimY = Math.Max(glassY + 6, cy - 8);
                        c.FillRect(cx - 8, brimY, 16, 2, woolWhite);
                        c.FillRect(cx - 7, brimY - 2, 14, 2, scarfRed);
                        c.FillRect(cx - 5, brimY - 3, 10, 1, scarfRed);
                        c.SetPx(cx - 4, brimY - 1, woolWhite);
                        c.SetPx(cx, brimY - 1, woolWhite);
                        c.SetPx(cx + 4, brimY - 1, woolWhite);
                        int pomX = cx + (((tick / 5) % 2 == 0) ? 0 : 1);
                        int pomY = Math.Max(glassY + 2, brimY - 4);
                        c.FillRect(pomX - 1, pomY, 2, 2, woolWhite);
                    }
                }
            }
            else if (eff == "summer")
            {
                // 夏日酷爽反光黑超墨镜 (在不戴黑框代码眼镜与工程护目镜且未抓狂时佩戴)
                if (state != PetState.Coding && state != PetState.GeekLab && state != PetState.Blocked && state != PetState.Nap)
                {
                    uint shadeFrame = PixelCanvas.Rgba(15, 23, 42);
                    uint shadeLens  = PixelCanvas.Rgba(30, 41, 59, 240);
                    uint shadeGlint = PixelCanvas.Rgba(56, 189, 248);

                    // 左墨镜片 + 右墨镜片 + 鼻梁横杆
                    c.FillRect(cx - 8, cy - 4, 7, 4, shadeLens);
                    c.DrawRectBorder(cx - 8, cy - 4, 7, 4, shadeFrame);
                    c.FillRect(cx + 1, cy - 4, 7, 4, shadeLens);
                    c.DrawRectBorder(cx + 1, cy - 4, 7, 4, shadeFrame);
                    c.FillRect(cx - 1, cy - 3, 2, 1, shadeFrame);
                    c.SetPx(cx - 9, cy - 3, shadeFrame);
                    c.SetPx(cx + 8, cy - 3, shadeFrame);

                    // 动态扫过的墨镜高光斜纹
                    int glintOffset = (tick / 3) % 4;
                    c.SetPx(cx - 7 + glintOffset, cy - 3, ColWhite);
                    c.SetPx(cx - 6 + glintOffset, cy - 2, shadeGlint);
                    c.SetPx(cx + 2 + glintOffset, cy - 3, ColWhite);
                    c.SetPx(cx + 3 + glintOffset, cy - 2, shadeGlint);
                }
            }
        }

        private static void DrawDangoExpressionAndGear(PixelCanvas c, PetState state, int tick, bool isDragging, int cx, int cy, int glassY, string outfit = "winter", int idleActivity = 0, bool isAgyLogo = true)
        {
            if (isDragging)
            {
                c.DrawRectBorder(cx - 6, cy - 2, 3, 4, ColEyeDark);
                c.DrawRectBorder(cx + 3, cy - 2, 3, 4, ColEyeDark);
                c.DrawRectBorder(cx - 1, cy + 2, 3, 3, ColEyeDark);
                c.FillEllipse(cx - 10, cy, 2, 2, ColDangoCore);
                c.FillEllipse(cx + 10, cy, 2, 2, ColDangoCore);
                return;
            }
            if (state == PetState.Nap)
            {
                c.FillRect(cx - 6, cy, 3, 1, ColEyeDark);
                c.FillRect(cx + 3, cy, 3, 1, ColEyeDark);
                return;
            }
            if (state == PetState.Blocked)
            {
                c.SetPx(cx - 6, cy - 2, ColEyeDark); c.SetPx(cx - 4, cy, ColEyeDark);
                c.SetPx(cx - 4, cy - 2, ColEyeDark); c.SetPx(cx - 6, cy, ColEyeDark);
                c.SetPx(cx - 5, cy - 1, ColEyeDark);
                c.SetPx(cx + 3, cy - 2, ColEyeDark); c.SetPx(cx + 5, cy, ColEyeDark);
                c.SetPx(cx + 5, cy - 2, ColEyeDark); c.SetPx(cx + 3, cy, ColEyeDark);
                c.SetPx(cx + 4, cy - 1, ColEyeDark);
                c.FillRect(cx - 2, cy + 2, 4, 2, ColAlertRed);
                return;
            }
            if (state == PetState.Ready)
            {
                c.SetPx(cx - 6, cy - 1, ColEyeDark); c.SetPx(cx - 5, cy - 2, ColEyeDark); c.SetPx(cx - 4, cy - 1, ColEyeDark);
                c.SetPx(cx + 3, cy - 1, ColEyeDark); c.SetPx(cx + 4, cy - 2, ColEyeDark); c.SetPx(cx + 5, cy - 1, ColEyeDark);
                c.FillRect(cx - 1, cy + 1, 2, 1, ColEyeDark);
                return;
            }

            if (state == PetState.Thinking)
            {
                // 思考形态（参考 🤔）：挑眉不对称眉形 + 微抬眼眸 + 撇嘴思考（反差色多指托腮手势在衣物前景层绘制）
                int lookShift = ((tick / 6) % 2 == 0) ? 1 : 0;
                // 左眉挑高，右眉平压
                c.FillRect(cx - 6, cy - 5, 3, 1, ColEyeDark);
                c.FillRect(cx + 3, cy - 4, 3, 1, ColEyeDark);

                // 白底大眼眶 + 深色瞳孔微微朝右上方看
                c.FillRect(cx - 6, cy - 3, 3, 3, ColWhite);
                c.FillRect(cx + 3, cy - 3, 3, 3, ColWhite);
                c.FillRect(cx - 5 + lookShift, cy - 2, 2, 2, ColEyeDark);
                c.FillRect(cx + 4 + lookShift, cy - 2, 2, 2, ColEyeDark);

                // 小撇嘴 (⌒)
                c.SetPx(cx - 1, cy + 2, ColEyeDark);
                c.FillRect(cx, cy + 1, 2, 1, ColEyeDark);
                c.SetPx(cx + 2, cy + 2, ColEyeDark);
                return;
            }

            bool blink = (tick % 22 == 0);
            if (blink)
            {
                c.FillRect(cx - 6, cy - 1, 3, 1, ColEyeDark);
                c.FillRect(cx + 3, cy - 1, 3, 1, ColEyeDark);
            }
            else
            {
                c.FillRect(cx - 5, cy - 2, 2, 3, ColEyeDark);
                c.FillRect(cx + 4, cy - 2, 2, 3, ColEyeDark);
                c.SetPx(cx - 5, cy - 2, ColWhite);
                c.SetPx(cx + 4, cy - 2, ColWhite);
            }

            if (state == PetState.Coding)
            {
                c.DrawRectBorder(cx - 7, cy - 3, 5, 5, ColEyeDark);
                c.DrawRectBorder(cx + 2, cy - 3, 5, 5, ColEyeDark);
                c.FillRect(cx - 2, cy - 1, 4, 1, ColEyeDark);
                c.SetPx(cx - 6, cy - 2, ColHoloCyan);
                c.SetPx(cx + 3, cy - 2, ColHoloCyan);
            }
            else if (state == PetState.GeekLab)
            {
                // 工程安全帽严格限位在玻璃舱内部（不穿模顶盖）
                int hatBrim = Math.Max(glassY + 6, cy - 7);
                c.FillRect(cx - 7, hatBrim - 2, 14, 2, ColAmberBright);
                c.FillRect(cx - 5, hatBrim - 4, 10, 2, ColAmberBright);
                c.FillRect(cx - 8, hatBrim, 16, 1, ColBrass);
                c.FillRect(cx - 1, hatBrim - 3, 2, 2, ColWhite);
                c.DrawRectBorder(cx - 7, cy - 3, 14, 4, ColHoloCyan);
            }
        }

        private static void DrawForegroundHeldProps(PixelCanvas c, PetState state, int tick, bool isDragging, int cx, int cy, int idleActivity, bool isAgyLogo)
        {
            if (isDragging) return;

            if (state == PetState.Ready)
            {
                // 奖杯放在冬夏饰品前景层并右移至 cx + 9（彻底避开墨镜右镜腿且不遮挡杯身）
                int tx = cx + 9;
                int ty = cy - 4;
                c.FillRect(tx, ty, 4, 3, ColAmberBright);
                c.FillRect(tx + 1, ty + 3, 2, 2, ColBrass);
                c.FillRect(tx, ty + 5, 4, 1, ColBrass);
                return;
            }

            if (state == PetState.Thinking)
            {
                // 与本体反差撞色的托腮多指小手（前景绘制，不被冬日围脖遮挡）
                uint handEdge = isAgyLogo ? ColAgyOutline : ColOutline;
                uint handFill = isAgyLogo ? PixelCanvas.Rgba(251, 191, 36) : ColHoloCyan;
                uint handHi   = isAgyLogo ? PixelCanvas.Rgba(254, 243, 199) : ColWhite;
                int hb = (tick / 5) % 2;

                c.FillRect(cx - 7, cy + 1 + hb, 3, 7, handEdge);
                c.FillRect(cx - 5, cy + 3 + hb, 7, 3, handEdge);
                c.FillRect(cx - 6, cy + 5 + hb, 5, 4, handEdge);

                c.FillRect(cx - 6, cy + 1 + hb, 2, 6, handFill);
                c.SetPx(cx - 6, cy + 1 + hb, handHi);
                c.FillRect(cx - 4, cy + 3 + hb, 5, 2, handFill);
                c.SetPx(cx + 1, cy + 3 + hb, handHi);
                c.FillRect(cx - 5, cy + 6 + hb, 3, 2, handFill);
                c.SetPx(cx - 3, cy + 5 + hb, handEdge);
                return;
            }

            if (state == PetState.Idle)
            {
                // 5 套待机自娱自乐活动：前景层绘制，确保咖啡/茶杯、热气与道具永不被夏季墨镜或围脖遮挡
                int act = Math.Abs(idleActivity) % 5;
                if (act == 0)
                {
                    int cupX = cx + 5;
                    int cupY = cy + 1;
                    c.FillRect(cupX, cupY, 5, 4, ColWhite);
                    c.DrawRectBorder(cupX, cupY, 5, 4, isAgyLogo ? ColPodWhiteEdge : ColTeaDark);
                    if (isAgyLogo)
                    {
                        c.FillRect(cupX + 1, cupY + 1, 3, 1, PixelCanvas.Rgba(92, 51, 23));
                        c.SetPx(cupX + 2, cupY + 1, PixelCanvas.Rgba(217, 155, 92));
                    }
                    else
                    {
                        c.FillRect(cupX + 1, cupY + 1, 3, 1, ColBrass);
                    }
                    c.SetPx(cupX + 5, cupY + 1, ColWhite);
                    c.SetPx(cupX + 5, cupY + 2, ColWhite);
                    int steamY = cupY - 2 - (tick % 3);
                    uint steamCol = isAgyLogo ? PixelCanvas.Rgba(148, 163, 184, 175) : PixelCanvas.Rgba(255, 255, 255, 160);
                    c.SetPx(cupX + 1 + (tick % 2), steamY, steamCol);
                    c.SetPx(cupX + 3, steamY - 1, steamCol);
                }
                else if (act == 1)
                {
                    int rx = cx - 3;
                    int ry = cy + 1 + (tick % 2);
                    c.DrawRectBorder(rx - 1, ry - 1, 7, 7, ColOutline);
                    uint[] cubeCols = new[] { ColAlertRed, ColAmberBright, ColHoloCyan, ColEmerald, ColWhite };
                    for (int gx = 0; gx < 5; gx += 2)
                    {
                        for (int gy = 0; gy < 5; gy += 2)
                        {
                            uint cc = cubeCols[(gx + gy + tick) % cubeCols.Length];
                            c.FillRect(rx + gx, ry + gy, 2, 2, cc);
                        }
                    }
                    c.FillEllipse(rx - 2, ry + 2 + (tick % 2), 1, 1, ColDangoHi);
                    c.FillEllipse(rx + 6, ry + 3 - (tick % 2), 1, 1, ColDangoHi);
                }
                else if (act == 2)
                {
                    int px = cx - 5;
                    int py = cy + 3;
                    c.FillRect(px, py + 1, 10, 4, ColBrass);
                    c.DrawRectBorder(px, py + 1, 10, 4, ColOutline);
                    c.FillRect(px + 1, py + 1, 8, 2, ColAlertRed);
                    c.SetPx(px + 2 + (tick % 5), py + 1, ColAmberBright);
                    c.SetPx(px + 3, py - 1 - (tick % 3), PixelCanvas.Rgba(255, 255, 255, 175));
                    c.SetPx(px + 6, py - 2 - ((tick + 1) % 3), PixelCanvas.Rgba(255, 255, 255, 145));
                    int chopY = py - 2 + (tick % 2);
                    c.FillRect(cx + 3, chopY - 2, 4, 1, ColTeaDark);
                    c.FillEllipse(cx + 2, chopY, 1, 1, PixelCanvas.Rgba(251, 146, 60));
                }
                else if (act == 3)
                {
                    uint hpCol = PixelCanvas.Rgba(14, 165, 233);
                    c.FillRect(cx - 10, cy - 3, 3, 5, hpCol);
                    c.FillRect(cx + 8, cy - 3, 3, 5, hpCol);
                    c.DrawRectBorder(cx - 10, cy - 3, 3, 5, ColOutline);
                    c.DrawRectBorder(cx + 8, cy - 3, 3, 5, ColOutline);
                }
                else if (act == 4)
                {
                    int gx = cx - 3;
                    int gy = cy + 1;
                    c.FillRect(gx, gy, 7, 6, PixelCanvas.Rgba(226, 232, 240));
                    c.DrawRectBorder(gx, gy, 7, 6, ColOutline);
                    c.FillRect(gx + 1, gy + 1, 5, 2, (tick % 2 == 0) ? ColEmerald : ColHoloCyan);
                    c.SetPx(gx + 1, gy + 4, ColOutline);
                    c.SetPx(gx + 5, gy + 4, ColAlertRed);
                }
            }
        }

        private static void DrawExternalPropsAndEffects(PixelCanvas c, PetState state, int tick, int cx, int podTop, int glassY, int baseY, string outfit = "winter", int idleActivity = 0, bool isAgyLogo = true)
        {
            string effOutfit = (outfit ?? "winter").ToLowerInvariant();
            if (effOutfit == "auto")
            {
                int m = DateTime.Now.Month;
                effOutfit = (m == 11 || m == 12 || m == 1 || m == 2) ? "winter" : ((m >= 5 && m <= 9) ? "summer" : "none");
            }
            if (effOutfit == "winter" && state != PetState.Blocked)
            {
                // 舱外飘落晶莹的冬日像素小雪花 ❄️
                int sy1 = glassY + ((tick * 2) % 24);
                int sy2 = glassY + ((tick * 2 + 12) % 24);
                uint snowCol = isAgyLogo ? PixelCanvas.Rgba(125, 211, 252, 225) : PixelCanvas.Rgba(224, 242, 254, 190);
                c.SetPx(16 + (tick % 2), sy1, snowCol);
                c.SetPx(63 - (tick % 2), sy2, snowCol);
            }
            if (state == PetState.Idle && (Math.Abs(idleActivity) % 5) == 3)
            {
                // 🎧 听歌模式下舱外飘出彩色像素音符 ♪ ♫
                int ny = podTop + 6 - (tick % 6);
                uint noteCol = (tick % 2 == 0) ? ColHoloCyan : ColAmberBright;
                c.FillRect(60, ny, 2, 2, noteCol);
                c.FillRect(61, ny - 3, 1, 3, noteCol);
                c.SetPx(62, ny - 3, noteCol);
            }
            if (state == PetState.Nap)
            {
                int zStep = (tick / 4) % 4;
                DrawPixelZ(c, cx + 18 + zStep, podTop + 4 - zStep * 2, ColAmberBright);
                DrawPixelZ(c, cx + 23 + zStep, podTop - 1 - zStep * 2, ColHoloCyan);
                return;
            }
            if (state == PetState.Thinking)
            {
                // 1. 舱外左侧环绕两颗缓慢公转的灵感微粒
                int orbY = glassY + 10 + (int)Math.Round(Math.Sin(tick * 0.6) * 5.0);
                c.FillEllipse(15, orbY, 2, 2, ColHoloCyan);
                c.SetPx(15, orbY, ColWhite);
                c.FillEllipse(12, glassY + 18 - (tick % 5), 1, 1, ColAmberBright);

                // 2. 休眠舱右上方飘出递进式高对比度像素思考云朵泡泡 (o -> O -> 💭)
                c.FillEllipse(53, podTop + 10, 2, 2, ColOutline);
                c.FillEllipse(53, podTop + 10, 1, 1, ColWhite);

                c.FillEllipse(56, podTop + 6, 3, 3, ColOutline);
                c.FillEllipse(56, podTop + 6, 2, 2, ColWhite);

                int bx = 56;
                int by = Math.Max(4, podTop - 5);
                uint cloudFill = PixelCanvas.Rgba(255, 255, 255, 248);
                uint cloudRim  = PixelCanvas.Rgba(56, 189, 248, 245);

                c.FillRect(bx + 1, by - 1, 17, 12, ColOutline);
                c.FillRect(bx - 1, by + 1, 21, 8, ColOutline);
                c.FillRect(bx + 2, by, 15, 10, cloudFill);
                c.FillRect(bx, by + 2, 19, 6, cloudFill);
                c.DrawRectBorder(bx + 1, by, 17, 10, cloudRim);

                if ((tick / 5) % 2 == 0)
                {
                    int qx = bx + 7;
                    int qy = by + 2;
                    c.FillRect(qx, qy, 5, 1, ColOutline);
                    c.FillRect(qx + 3, qy + 1, 2, 2, ColOutline);
                    c.FillRect(qx + 1, qy + 2, 3, 1, ColOutline);
                    c.FillRect(qx + 1, qy + 3, 2, 1, ColOutline);
                    c.FillRect(qx + 1, qy + 5, 2, 2, ColAlertRed);
                }
                else
                {
                    int lx = bx + 9;
                    int ly = by + 4;
                    c.FillEllipse(lx, ly - 1, 3, 3, ColOutline);
                    c.FillEllipse(lx, ly - 1, 2, 2, ColAmberBright);
                    c.SetPx(lx, ly - 1, ColWhite);
                    c.FillRect(lx - 1, ly + 2, 3, 2, ColTeaDark);
                }
                return;
            }
            if (state == PetState.Coding)
            {
                int leftX = 4;
                int scrY = glassY + 2;
                c.FillRect(leftX, scrY, 17, 20, PixelCanvas.Rgba(14, 116, 144, 125));
                c.DrawRectBorder(leftX, scrY, 17, 20, ColHoloCyan);
                for (int row = 0; row < 5; row++)
                {
                    int len = 4 + ((tick + row * 3) % 9);
                    c.FillRect(leftX + 3, scrY + 3 + row * 3, len, 1, (row % 2 == 0) ? ColHoloCyan : ColEmerald);
                }

                int rightX = 59;
                c.FillRect(rightX, scrY, 17, 20, PixelCanvas.Rgba(14, 116, 144, 125));
                c.DrawRectBorder(rightX, scrY, 17, 20, ColHoloCyan);
                for (int row = 0; row < 5; row++)
                {
                    int len = 5 + ((tick * 2 + row * 5) % 8);
                    c.FillRect(rightX + 3, scrY + 3 + row * 3, len, 1, ColAmberBright);
                }

                int kbY = baseY - 2;
                c.FillRect(cx - 12, kbY, 24, 5, PixelCanvas.Rgba(8, 145, 178, 170));
                c.DrawRectBorder(cx - 12, kbY, 24, 5, ColHoloCyan);
                for (int kx = cx - 10; kx < cx + 10; kx += 3)
                    c.SetPx(kx, kbY + 2, ((kx + tick) % 2 == 0) ? ColWhite : ColHoloCyan);

                c.FillEllipse(cx - 5, kbY - 1 + (tick % 2), 2, 2, ColAmberBright);
                c.FillEllipse(cx + 5, kbY - 1 + ((tick + 1) % 2), 2, 2, ColAmberBright);
                return;
            }
            if (state == PetState.GeekLab)
            {
                if (isAgyLogo)
                {
                    // Antigravity Logo 专属工程动作：左侧彩色像素积木城堡 + 右侧墨绿黑板粉笔公式分析
                    int castleX = 2;
                    int floorY = glassY + 25; // y = 48
                    c.FillRect(castleX, floorY, 19, 2, ColAgyOutline);
                    c.FillRect(castleX + 1, floorY, 17, 1, PixelCanvas.Rgba(148, 163, 184));

                    // 左城楼积木（蓝底 + 红尖顶）
                    c.FillRect(castleX + 1, floorY - 11, 6, 11, ColAgyBlue);
                    c.DrawRectBorder(castleX + 1, floorY - 11, 6, 11, ColAgyOutline);
                    c.FillRect(castleX + 3, floorY - 8, 2, 3, ColAmberBright);
                    c.FillRect(castleX + 1, floorY - 15, 6, 4, ColAgyRed);
                    c.DrawRectBorder(castleX + 1, floorY - 15, 6, 4, ColAgyOutline);
                    c.FillRect(castleX + 3, floorY - 17, 2, 2, ColAgyYellow);

                    // 右城楼积木（绿底 + 黄垛口）
                    c.FillRect(castleX + 12, floorY - 11, 6, 11, ColAgyGreen);
                    c.DrawRectBorder(castleX + 12, floorY - 11, 6, 11, ColAgyOutline);
                    c.FillRect(castleX + 14, floorY - 8, 2, 3, ColWhite);
                    c.FillRect(castleX + 12, floorY - 14, 6, 3, ColAgyYellow);
                    c.DrawRectBorder(castleX + 12, floorY - 14, 6, 3, ColAgyOutline);

                    // 中央连廊主堡与拱形城堡大门
                    c.FillRect(castleX + 6, floorY - 8, 7, 8, ColAgyYellow);
                    c.DrawRectBorder(castleX + 6, floorY - 8, 7, 8, ColAgyOutline);
                    c.FillRect(castleX + 8, floorY - 4, 3, 4, ColAgyOutline);
                    c.SetPx(castleX + 9, floorY - 5, ColAgyOutline);

                    // 顶部悬浮下落组装的小红方块积木 + 零重力闪烁光点
                    int dropStep = tick % 4;
                    int blkY = floorY - 15 + dropStep;
                    c.FillRect(castleX + 7, blkY - 4, 5, 4, ColAgyRed);
                    c.DrawRectBorder(castleX + 7, blkY - 4, 5, 4, ColAgyOutline);
                    c.SetPx(castleX + 8, blkY - 3, ColAmberBright);
                    c.SetPx(castleX + 9, blkY - 6, ColHoloCyan);

                    // 右侧：经典教室墨绿黑板 + 白色/黄色粉笔数学公式与曲线分析
                    int bbX = 58;
                    int bbY = glassY + 1; // y = 24
                    int bbW = 20;
                    int bbH = 21;
                    c.FillRect(bbX, bbY, bbW, bbH, PixelCanvas.Rgba(18, 62, 46, 245));
                    c.DrawRectBorder(bbX, bbY, bbW, bbH, ColTeaMid);
                    c.DrawRectBorder(bbX - 1, bbY - 1, bbW + 2, bbH + 2, ColOutline);
                    c.FillRect(bbX + 1, bbY + bbH - 1, bbW - 2, 2, ColTeaDark);
                    c.FillRect(bbX + 3, bbY + bbH - 2, 3, 1, ColWhite);
                    c.FillRect(bbX + 8, bbY + bbH - 2, 2, 1, ColAmberBright);

                    uint chalkW = ColWhite;
                    uint chalkY = ColAmberBright;
                    uint chalkC = ColHoloCyan;

                    c.FillRect(bbX + 3, bbY + 3, 3, 5, chalkY);
                    c.SetPx(bbX + 4, bbY + 4, PixelCanvas.Rgba(18, 62, 46));
                    c.SetPx(bbX + 5, bbY + 4, PixelCanvas.Rgba(18, 62, 46));
                    c.SetPx(bbX + 4, bbY + 6, PixelCanvas.Rgba(18, 62, 46));
                    c.SetPx(bbX + 5, bbY + 6, PixelCanvas.Rgba(18, 62, 46));
                    c.FillRect(bbX + 7, bbY + 4, 2, 1, chalkW);
                    c.FillRect(bbX + 7, bbY + 6, 2, 1, chalkW);

                    int progress = tick % 6;
                    if (progress >= 0) { c.FillRect(bbX + 11, bbY + 3, 4, 1, chalkW); c.SetPx(bbX + 12, bbY + 4, chalkW); }
                    if (progress >= 1) { c.SetPx(bbX + 13, bbY + 5, chalkW); c.SetPx(bbX + 12, bbY + 6, chalkW); }
                    if (progress >= 2) { c.FillRect(bbX + 11, bbY + 7, 4, 1, chalkW); }

                    c.FillRect(bbX + 3, bbY + 10, 14, 1, chalkC);

                    c.FillRect(bbX + 3, bbY + 12, 1, 6, chalkW);
                    c.FillRect(bbX + 3, bbY + 17, 13, 1, chalkW);
                    for (int px = 0; px < 9; px++)
                    {
                        if (px > (tick % 9) + 1) break;
                        int cyPlot = bbY + 16 - (px * px) / 14;
                        c.SetPx(bbX + 5 + px, cyPlot, chalkY);
                    }
                    int penX = bbX + 5 + Math.Min(8, (tick % 9) + 1);
                    c.SetPx(penX, bbY + 13, ColWhite);
                }
                else
                {
                    // 经典小团子保留原有专属工程动作：左侧实时正弦示波器 + 右侧 Zemax 双凸透镜光路聚焦
                    int oscX = 3;
                    int oscY = glassY + 3;
                    c.FillRect(oscX, oscY, 18, 18, PixelCanvas.Rgba(20, 35, 28, 230));
                    c.DrawRectBorder(oscX, oscY, 18, 18, ColTeaLight);
                    c.FillRect(oscX + 2, oscY + 9, 14, 1, PixelCanvas.Rgba(16, 185, 129, 70));
                    for (int wx = 0; wx < 14; wx++)
                    {
                        double phase = (wx + tick * 1.4) * 0.55;
                        int wy = oscY + 9 + (int)Math.Round(Math.Sin(phase) * 5.0);
                        c.SetPx(oscX + 2 + wx, wy, ColEmerald);
                        c.SetPx(oscX + 2 + wx, wy - 1, PixelCanvas.Rgba(110, 231, 183, 140));
                    }

                    int lensX = 61;
                    int lensY = glassY + 3;
                    c.FillEllipse(lensX + 3, lensY + 9, 2, 7, ColHoloCyan);
                    c.FillEllipse(lensX + 10, lensY + 9, 2, 5, ColHoloCyan);
                    int focusX = lensX + 16;
                    int focusY = lensY + 9;
                    c.FillRect(lensX - 3, lensY + 5, 6, 1, ColAmberBright);
                    c.FillRect(lensX - 3, lensY + 9, 6, 1, ColAmberBright);
                    c.FillRect(lensX - 3, lensY + 13, 6, 1, ColAmberBright);
                    for (int dx = 0; dx < 7; dx++)
                    {
                        c.SetPx(lensX + 3 + dx, lensY + 5 + dx / 2, ColHoloCyan);
                        c.SetPx(lensX + 3 + dx, lensY + 9, ColAmberBright);
                        c.SetPx(lensX + 3 + dx, lensY + 13 - dx / 2, ColHoloCyan);
                    }
                    for (int dx = 0; dx < 6; dx++)
                    {
                        c.SetPx(lensX + 10 + dx, lensY + 7 + dx / 3, ColHoloCyan);
                        c.SetPx(lensX + 10 + dx, lensY + 9, ColWhite);
                        c.SetPx(lensX + 10 + dx, lensY + 11 - dx / 3, ColHoloCyan);
                    }
                    c.FillEllipse(focusX, focusY, 2, 2, (tick % 2 == 0) ? ColWhite : ColAmberBright);
                }
                return;
            }
            if (state == PetState.Ready)
            {
                int[,] starCoords = new int[,] {
                    { 10, glassY + 2 }, { 68, glassY + 4 }, { 14, glassY + 22 }, { 65, glassY + 20 },
                    { 18, podTop - 3 }, { 60, podTop - 2 }
                };
                for (int i = 0; i < 6; i++)
                {
                    if ((tick + i) % 3 == 0) continue;
                    int sx = starCoords[i, 0];
                    int sy = starCoords[i, 1] - ((tick + i * 2) % 4);
                    DrawPixelStar(c, sx, sy, (i % 2 == 0) ? ColAmberBright : ColHoloCyan);
                }
                return;
            }
            if (state == PetState.Blocked)
            {
                for (int i = 0; i < 3; i++)
                {
                    int smokeAge = (tick + i * 3) % 9;
                    int sx = cx - 6 + i * 6 + ((smokeAge % 2 == 0) ? 1 : -1);
                    int sy = podTop - 3 - smokeAge;
                    int sr = 2 + smokeAge / 4;
                    c.FillEllipse(sx, sy, sr, sr, (i % 2 == 0) ? ColSmokeDark : ColSmokeLight);
                }

                int ghostBob = (tick % 6);
                int gx = cx + 18;
                int gy = podTop + 4 - ghostBob;
                c.FillEllipse(gx, gy, 5, 5, PixelCanvas.Rgba(224, 242, 254, 195));
                c.FillRect(gx - 5, gy, 11, 5, PixelCanvas.Rgba(224, 242, 254, 195));
                c.SetPx(gx - 2, gy - 1, ColEyeDark);
                c.SetPx(gx + 2, gy - 1, ColEyeDark);
                c.SetPx(gx, gy + 1, ColEyeDark);

                int kbY = baseY + 1;
                c.FillRect(cx - 14, kbY, 12, 3, ColAlertRed);
                c.FillRect(cx + 2, kbY - 3, 12, 3, ColAlertRed);
                c.DrawRectBorder(cx - 14, kbY, 12, 3, ColOutline);
                c.DrawRectBorder(cx + 2, kbY - 3, 12, 3, ColOutline);
            }
        }

        private static void DrawPixelStar(PixelCanvas c, int x, int y, uint col)
        {
            c.SetPx(x, y, ColWhite);
            c.SetPx(x - 1, y, col); c.SetPx(x + 1, y, col);
            c.SetPx(x, y - 1, col); c.SetPx(x, y + 1, col);
        }

        private static void DrawPixelZ(PixelCanvas c, int x, int y, uint col)
        {
            c.FillRect(x, y, 4, 1, col);
            c.SetPx(x + 2, y + 1, col);
            c.SetPx(x + 1, y + 2, col);
            c.FillRect(x, y + 3, 4, 1, col);
        }

        public static void ExportSpritesheetPng(string outPath, string skinId = "antigravity")
        {
            try
            {
                PetState[] states = new[] { PetState.Idle, PetState.Thinking, PetState.Coding, PetState.GeekLab, PetState.Ready, PetState.Blocked, PetState.Nap };
                int cols = 4;
                int rows = states.Length;
                using (var bmp = new Bitmap(cols * PixelCanvas.W, rows * PixelCanvas.H, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    var canvas = new PixelCanvas();
                    for (int r = 0; r < rows; r++)
                    {
                        for (int col = 0; col < cols; col++)
                        {
                            RenderFrame(canvas, states[r], col * 3, false, (r == 2) ? 0.65 : 0.0, 0.65, "winter", 0, skinId);
                            int ox = col * PixelCanvas.W;
                            int oy = r * PixelCanvas.H;
                            for (int y = 0; y < PixelCanvas.H; y++)
                            {
                                for (int x = 0; x < PixelCanvas.W; x++)
                                {
                                    uint px = canvas.Buf[y * PixelCanvas.W + x];
                                    byte a = (byte)(px >> 24);
                                    if (a == 0) continue;
                                    int ur = (int)Math.Min(255u, ((px >> 16) & 0xFFu) * 255u / a);
                                    int ug = (int)Math.Min(255u, ((px >> 8) & 0xFFu) * 255u / a);
                                    int ub = (int)Math.Min(255u, (px & 0xFFu) * 255u / a);
                                    bmp.SetPixel(ox + x, oy + y, System.Drawing.Color.FromArgb((int)a, (int)ur, (int)ug, (int)ub));
                                }
                            }
                        }
                    }
                    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outPath));
                    bmp.Save(outPath, ImageFormat.Png);
                }
            }
            catch { }
        }
    }

    // =========================================================================
    // 原生控制台（居中置顶防遮挡 · 支持双语切换 · Antigravity Logo & 本地形象上传）
    // =========================================================================
    public class RetroSettingsWindow : Window
    {
        private readonly MainPetWindow _owner;
        private readonly PetConfig _cfg;
        private string _uiLang;
        private bool _isRebuilding = false;
        private bool _isAgyTheme = true;

        private ComboBox _langBox;
        private ComboBox _skinBox;
        private ComboBox _roastEngineBox;
        private ComboBox _visionModelBox;
        private ComboBox _visionEffortBox;
        private ComboBox _chatModelBox;
        private ComboBox _chatEffortBox;
        private ComboBox _exploreModelBox;
        private ComboBox _exploreEffortBox;
        private ComboBox _autoRoastBox;
        private ComboBox _compactThresholdBox;
        private ComboBox _bubbleStayBox;
        private ComboBox _modeLockBox;
        private ComboBox _outfitBox;
        private ComboBox _cleanupModeBox;
        private TextBox _petNameBox;
        private TextBox _personaBox;
        private TextBlock _personaStatusTxt;
        private CheckBox _autoRoamChk;
        private TextBox _rootsBox;
        private TextBox _apiUrlBox;
        private PasswordBox _apiKeyBox;
        private TextBox _apiModelBox;
        private Slider _scaleSlider;
        private CheckBox _topmostChk;
        private CheckBox _fullscreenChk;

        public RetroSettingsWindow(MainPetWindow owner, PetConfig cfg)
        {
            _owner = owner;
            _cfg = cfg;
            _uiLang = string.IsNullOrWhiteSpace(_cfg.Language) ? "zh" : _cfg.Language;

            Width = 530;
            Height = 710;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Topmost = true;
            ShowInTaskbar = true;
            ShowActivated = true;
            ResizeMode = ResizeMode.NoResize;
            Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(42, 31, 24));
            Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(243, 226, 204));
            FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");
            LoadWindowIcon();

            Loaded += (s, e) =>
            {
                try
                {
                    var wa = SystemParameters.WorkArea;
                    Left = wa.Left + Math.Max(0, (wa.Width - ActualWidth) / 2.0);
                    Top = wa.Top + Math.Max(0, (wa.Height - ActualHeight) / 2.0);
                    Topmost = true;
                    Activate();
                    Focus();
                }
                catch { }
            };

            BuildSettingsUi(_cfg.ActiveSkin ?? "antigravity");
        }

        private void LoadWindowIcon()
        {
            try
            {
                string assetsDir = System.IO.Path.Combine(EnvPaths.GetPluginRoot(), "assets");
                string icoPath = System.IO.Path.Combine(assetsDir, "antigravity.ico");
                if (!File.Exists(icoPath)) icoPath = System.IO.Path.Combine(assetsDir, "aibai.ico");
                if (File.Exists(icoPath)) Icon = BitmapFrame.Create(new Uri(icoPath, UriKind.Absolute));
            }
            catch { }
        }

        private void BuildSettingsUi(string selectedSkinId)
        {
            _isRebuilding = true;
            string L = _uiLang;
            bool isAgyTheme = !string.Equals(selectedSkinId ?? "antigravity", "classic_dango", StringComparison.OrdinalIgnoreCase);
            _isAgyTheme = isAgyTheme;

            Background = isAgyTheme
                ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 1, 1,
                    AuroraTheme.Stop(0.0, 249, 251, 255),
                    AuroraTheme.Stop(0.5, 240, 245, 254),
                    AuroraTheme.Stop(1.0, 244, 240, 254))
                : new SolidColorBrush(System.Windows.Media.Color.FromRgb(42, 31, 24));
            Foreground = new SolidColorBrush(isAgyTheme
                ? System.Windows.Media.Color.FromRgb(30, 41, 59)
                : System.Windows.Media.Color.FromRgb(243, 226, 204));
            FontFamily = isAgyTheme ? AuroraTheme.AgyFont : AuroraTheme.TeaFont;

            var mutedTipBrush = new SolidColorBrush(isAgyTheme
                ? System.Windows.Media.Color.FromRgb(71, 85, 105)
                : System.Windows.Media.Color.FromRgb(218, 188, 154));
            var subLabelBrush = new SolidColorBrush(isAgyTheme
                ? System.Windows.Media.Color.FromRgb(51, 65, 85)
                : System.Windows.Media.Color.FromRgb(181, 142, 107));
            var skinTipBrush = new SolidColorBrush(isAgyTheme
                ? System.Windows.Media.Color.FromRgb(71, 85, 105)
                : System.Windows.Media.Color.FromRgb(181, 142, 107));

            Title = I18n.T(L,
                isAgyTheme ? "antigravity_pet · 珠光极光休眠舱控制台" : "antigravity_pet · 暖茶休眠舱控制台",
                isAgyTheme ? "antigravity_pet · Pearlescent Pod Panel" : "antigravity_pet · Tea Pod Control Panel");

            var root = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(18) };
            var stack = new StackPanel();

            var headerBorder = new Border
            {
                Background = isAgyTheme
                    ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 1, 1,
                        AuroraTheme.Stop(0.0, 255, 255, 255),
                        AuroraTheme.Stop(0.55, 238, 245, 255),
                        AuroraTheme.Stop(1.0, 243, 236, 255))
                    : new SolidColorBrush(System.Windows.Media.Color.FromRgb(62, 45, 34)),
                BorderBrush = isAgyTheme
                    ? AuroraTheme.PrismBorderBrush()
                    : new SolidColorBrush(System.Windows.Media.Color.FromRgb(56, 189, 248)),
                BorderThickness = new Thickness(isAgyTheme ? 1.8 : 1.5),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 0, 0, 14),
                Effect = isAgyTheme ? AuroraTheme.CardShadow(10, 2, 0.12) : null
            };
            var headerStack = new StackPanel();
            headerStack.Children.Add(new TextBlock
            {
                Text = I18n.T(L,
                    isAgyTheme ? "🚀 Antigravity 桌面宠物 v1.0.8 · 珠光极光舱控制台" : "🍵 经典琥珀小团子 · 暖茶休眠舱控制台",
                    isAgyTheme ? "🚀 Antigravity Desktop Pet v1.0.8 · Pearlescent Pod" : "🍵 Classic Dango · Warm Tea Stasis Pod"),
                FontSize = 15.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(isAgyTheme
                    ? System.Windows.Media.Color.FromRgb(37, 99, 235)
                    : System.Windows.Media.Color.FromRgb(253, 224, 71))
            });
            headerStack.Children.Add(new TextBlock
            {
                Text = isAgyTheme
                    ? I18n.T(L,
                        string.Format("当前额度值: {0}/{1} 点 ({2:0.0}杯咖啡)  |  累计投喂: {3} 杯咖啡  |  完成任务: {4} 次",
                            _cfg.TeaPower, PetConfig.MAX_TEA_POWER, _cfg.TeaPower / 10.0, _cfg.TeaFedCount, _cfg.CompletedTasksCount),
                        string.Format("Quota Energy: {0}/{1} pts ({2:0.0} coffees)  |  Total Fed: {3} cups  |  Tasks Done: {4}",
                            _cfg.TeaPower, PetConfig.MAX_TEA_POWER, _cfg.TeaPower / 10.0, _cfg.TeaFedCount, _cfg.CompletedTasksCount))
                    : I18n.T(L,
                        string.Format("当前茶力值: {0}/{1} 点 ({2:0.0}杯热茶)  |  累计投喂: {3} 杯热茶  |  完成任务: {4} 次",
                            _cfg.TeaPower, PetConfig.MAX_TEA_POWER, _cfg.TeaPower / 10.0, _cfg.TeaFedCount, _cfg.CompletedTasksCount),
                        string.Format("Tea Energy: {0}/{1} pts ({2:0.0} teas)  |  Total Fed: {3} cups  |  Tasks Done: {4}",
                            _cfg.TeaPower, PetConfig.MAX_TEA_POWER, _cfg.TeaPower / 10.0, _cfg.TeaFedCount, _cfg.CompletedTasksCount)),
                FontSize = 11.5,
                Margin = new Thickness(0, 4, 0, 0),
                Foreground = new SolidColorBrush(_cfg.TeaPower > 0
                    ? (isAgyTheme ? System.Windows.Media.Color.FromRgb(71, 85, 105) : System.Windows.Media.Color.FromRgb(218, 188, 154))
                    : (isAgyTheme ? System.Windows.Media.Color.FromRgb(220, 38, 38) : System.Windows.Media.Color.FromRgb(248, 113, 113)))
            });
            headerBorder.Child = headerStack;
            stack.Children.Add(headerBorder);

            // 快捷记忆与资料圈操作栏
            var memBtnRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
            memBtnRow.Children.Add(MakeActionBtn(I18n.T(L, "🧭 探索整理资料圈", "🧭 Explore Workspace"), (s, e) => { _owner.TriggerMemoryAction("explore"); Close(); }));
            memBtnRow.Children.Add(MakeActionBtn(I18n.T(L, "🗜️ 执行 /compact 压缩", "🗜️ Run /compact"), (s, e) => { _owner.TriggerMemoryAction("compact"); Close(); }));
            memBtnRow.Children.Add(MakeActionBtn(I18n.T(L, "🧠 查看记忆状态", "🧠 Memory Status"), (s, e) => { _owner.TriggerMemoryAction("memory_status"); Close(); }));
            memBtnRow.Children.Add(MakeActionBtn(I18n.T(L, "📡 多项目进程屏", "📡 Project Monitor"), (s, e) => { _owner.ToggleMonitorWindow(); Close(); }));
            memBtnRow.Children.Add(MakeActionBtn(I18n.T(L, "🧹 清空短期会话", "🧹 Clear Session"), (s, e) => { _owner.TriggerMemoryAction("clear_memory"); Close(); }));
            stack.Children.Add(memBtnRow);

            // 0. 界面与 AI 回复语言切换
            stack.Children.Add(MakeLabel(I18n.T(L, "0. 界面与 AI 气泡语言 (Interface & AI Language)", "0. Interface & AI Language")));
            _langBox = new ComboBox { Margin = new Thickness(0, 4, 0, 10), Padding = new Thickness(5) };
            _langBox.Items.Add(new ComboBoxItem { Content = "🇨🇳 简体中文 (Chinese)", Tag = "zh" });
            _langBox.Items.Add(new ComboBoxItem { Content = "🇺🇸 English", Tag = "en" });
            SelectComboByTag(_langBox, L);
            _langBox.SelectionChanged += (s, e) =>
            {
                if (_isRebuilding) return;
                var sel = _langBox.SelectedItem as ComboBoxItem;
                string newLang = sel != null ? Convert.ToString(sel.Tag) : "zh";
                if (!string.Equals(newLang, _uiLang, StringComparison.OrdinalIgnoreCase))
                {
                    _uiLang = newLang;
                    var skSel = _skinBox != null ? _skinBox.SelectedItem as ComboBoxItem : null;
                    string curSkin = skSel != null ? Convert.ToString(skSel.Tag) : selectedSkinId;
                    BuildSettingsUi(curSkin);
                }
            };
            stack.Children.Add(_langBox);

            // 1. 角色形象与本地上传（Antigravity 为白色科技舱+咖啡额度；团子为暖茶棕舱+热茶茶力）
            stack.Children.Add(MakeLabel(I18n.T(L, "1. 角色形象选择 & 本地自定义形象上传", "1. Character Skin & Local Custom Upload")));
            var skinRow = new DockPanel { Margin = new Thickness(0, 4, 0, 4) };
            var specBtn = MakeActionBtn(I18n.T(L, "📖 规格", "📖 Spec"), (s, e) => ShowSkinSpecDialog());
            specBtn.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(specBtn, Dock.Right);

            var dirBtn = MakeActionBtn(I18n.T(L, "📂 目录", "📂 Folder"), (s, e) =>
            {
                try { Process.Start("explorer.exe", "\"" + EnvPaths.GetSkinsDir() + "\""); } catch { }
            });
            dirBtn.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(dirBtn, Dock.Right);

            var uploadBtn = MakeActionBtn(I18n.T(L, "📤 上传 PNG", "📤 Upload PNG"), (s, e) => OnUploadSkinClick());
            uploadBtn.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(uploadBtn, Dock.Right);

            _skinBox = new ComboBox { Padding = new Thickness(5) };
            PopulateSkinComboBox(_skinBox, L, selectedSkinId);
            _skinBox.SelectionChanged += (s, e) =>
            {
                if (_isRebuilding) return;
                var skSel = _skinBox.SelectedItem as ComboBoxItem;
                string newSkin = skSel != null ? Convert.ToString(skSel.Tag) : "antigravity";
                if (!string.Equals(newSkin, selectedSkinId, StringComparison.OrdinalIgnoreCase))
                {
                    BuildSettingsUi(newSkin);
                }
            };

            skinRow.Children.Add(specBtn);
            skinRow.Children.Add(dirBtn);
            skinRow.Children.Add(uploadBtn);
            skinRow.Children.Add(_skinBox);
            stack.Children.Add(skinRow);

            stack.Children.Add(new TextBlock
            {
                Text = I18n.T(L,
                    "💡 Antigravity 默认使用纯白悬浮舱（喝咖啡攒额度值）；经典团子使用暖茶棕舱（喝热茶攒茶力值）。本地传图支持透明 .png（<=5MB，*_sheet.png 支持 4×7 多状态）！⚠️ 上传形象功能目前处于测试阶段 (Beta)，可能存在兼容性 Bug；🌐 在线形象商店将于 v1.1.0 上线。",
                    "💡 Antigravity uses the pure-white pod (Coffee + Quota Energy); Classic Dango uses warm-tea pod (Tea Energy). Supports transparent .png (<=5MB, *_sheet.png 4x7). ⚠️ Local skin upload is currently in Beta testing and may have bugs. 🌐 Online Skin Hub in v1.1.0!"),
                FontSize = 10.8,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10),
                Foreground = skinTipBrush
            });

            // 1.1 动作姿态
            stack.Children.Add(MakeLabel(I18n.T(L, "1.1 休眠舱动作模式", "1.1 Pod Pose Mode")));
            _modeLockBox = new ComboBox { Margin = new Thickness(0, 4, 0, 10), Padding = new Thickness(5) };
            _modeLockBox.Items.Add(new ComboBoxItem { Content = I18n.T(L,
                isAgyTheme ? "⚡ 自动随状态实时联动 (推荐 · 额度耗尽自动罢工)" : "⚡ 自动随状态实时联动 (推荐 · 茶力耗尽自动罢工)",
                isAgyTheme ? "⚡ Auto-sync with AI & Quota Energy (Recommended)" : "⚡ Auto-sync with AI & Tea Energy (Recommended)"), Tag = "auto" });
            _modeLockBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, isAgyTheme ? "☕ 喝咖啡摸鱼待机 (Idle)" : "🍵 佛系泡茶待机 (Idle)", "☕ Chill Coffee / Tea Idle (Idle)"), Tag = "idle" });
            _modeLockBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "🤔 托腮多指思考形态 (Thinking)", "🤔 Chin-Stroking Thinking Pose (Thinking)"), Tag = "thinking" });
            _modeLockBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "👓 全息屏狂敲代码 (Coding)", "👓 Holo-Screens Coding (Coding)"), Tag = "coding" });
            _modeLockBox.Items.Add(new ComboBoxItem { Content = I18n.T(L,
                isAgyTheme ? "🧱 戴工程帽搭积木城堡 & 黑板公式分析 (GeekLab)" : "🔬 戴工程帽调光路 & 示波器 (GeekLab)",
                isAgyTheme ? "🧱 Building Castle Blocks & Chalkboard Formula (GeekLab)" : "🔬 Geek Lab Oscilloscope & Optics (GeekLab)"), Tag = "geek" });
            _modeLockBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "🏆 撒星星举奖杯庆祝 (Ready)", "🏆 Victory Trophy & Stars (Ready)"), Tag = "ready" });
            _modeLockBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "👻 冒黑烟灵魂出窍掀键盘 (Blocked)", "👻 Smoke & Table Flip Strike (Blocked)"), Tag = "blocked" });
            _modeLockBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "💤 趴舱呼呼打盹 (Nap)", "💤 Cozy Pod Nap (Nap)"), Tag = "nap" });
            SelectComboByTag(_modeLockBox, _cfg.ManualModeLock ?? "auto");
            stack.Children.Add(_modeLockBox);

            // 1.2 季节穿搭装扮
            stack.Children.Add(MakeLabel(I18n.T(L, "1.2 休眠舱四季穿搭装扮 (内置像素角色生效)", "1.2 Seasonal Pod Outfit (Built-in Pixel Skins)")));
            _outfitBox = new ComboBox { Margin = new Thickness(0, 4, 0, 10), Padding = new Thickness(5) };
            _outfitBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "🧣 冬日暖绒毛线帽 + 红白格纹围脖 + 飘雪 (Winter)", "🧣 Winter Knit Beanie + Scarf + Snowflakes"), Tag = "winter" });
            _outfitBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "🕶️ 夏日酷炫反光黑超墨镜 (Summer)", "🕶️ Summer Cool Reflective Shades"), Tag = "summer" });
            _outfitBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "🍂 按现实月份自动换装 (11~2月冬装 / 5~9月夏装)", "🍂 Auto by Calendar Month (Nov-Feb Winter / May-Sep Summer)"), Tag = "auto" });
            _outfitBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "✨ 原味裸装 (不穿戴季节饰品)", "✨ Clean Original (No Seasonal Accessories)"), Tag = "none" });
            SelectComboByTag(_outfitBox, _cfg.SeasonOutfit ?? "winter");
            stack.Children.Add(_outfitBox);

            // 1.3 自定义宠物名字 & 自定义 AI 人设（支持一键复制初始模板）
            stack.Children.Add(MakeLabel(I18n.T(L, "1.3 宠物名字 & 自定义 AI 人设", "1.3 Custom Pet Name & AI Persona")));
            _petNameBox = new TextBox
            {
                Text = string.IsNullOrWhiteSpace(_cfg.PetName) ? "antigravity_pet" : _cfg.PetName.Trim(),
                Margin = new Thickness(0, 4, 0, 8),
                Padding = new Thickness(5),
                ToolTip = I18n.T(L, "桌宠显示名字与 AI 自称（例如 antigravity_pet / 小团子 / 小助手）", "Pet display name & AI self-name (e.g. antigravity_pet)")
            };
            stack.Children.Add(_petNameBox);

            var personaBtnRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 2) };
            personaBtnRow.Children.Add(MakeActionBtn(I18n.T(L, "📋 一键复制人设模板", "📋 Copy Persona Template"), (s, e) =>
            {
                string tpl = BuildPersonaTemplate(L, isAgyTheme, _petNameBox != null ? _petNameBox.Text : _cfg.PetName);
                try
                {
                    System.Windows.Clipboard.SetText(tpl);
                    if (_personaStatusTxt != null)
                        _personaStatusTxt.Text = I18n.T(L, "✅ 初始人设模板已复制到剪贴板！可直接 Ctrl+V 粘贴到下方框内或其它工具里修改。", "✅ Persona template copied to clipboard! Paste with Ctrl+V to customize.");
                }
                catch
                {
                    if (_personaStatusTxt != null)
                        _personaStatusTxt.Text = I18n.T(L, "⚠️ 剪贴板正被占用，请点右侧「📝 填入初始模板」直接使用。", "⚠️ Clipboard busy — click '📝 Fill Template' instead.");
                }
            }));
            personaBtnRow.Children.Add(MakeActionBtn(I18n.T(L, "📝 填入初始模板", "📝 Fill Template"), (s, e) =>
            {
                string tpl = BuildPersonaTemplate(L, isAgyTheme, _petNameBox != null ? _petNameBox.Text : _cfg.PetName);
                if (_personaBox != null)
                {
                    _personaBox.Text = tpl;
                    _personaBox.Focus();
                }
                if (_personaStatusTxt != null)
                    _personaStatusTxt.Text = I18n.T(L, "📝 已将初始模板填入下方人设框，自由修改后点底部的「💾 保存并应用」即可生效。", "📝 Template loaded below — edit freely and click '💾 Save & Apply'.");
            }));
            personaBtnRow.Children.Add(MakeActionBtn(I18n.T(L, "🧹 恢复默认人设", "🧹 Reset Default"), (s, e) =>
            {
                if (_personaBox != null) _personaBox.Text = "";
                if (_personaStatusTxt != null)
                    _personaStatusTxt.Text = I18n.T(L, "🔄 已清空自定义人设，保存后将恢复当前形象默认人设。", "🔄 Cleared custom persona — built-in skin persona will apply after saving.");
            }));
            stack.Children.Add(personaBtnRow);

            _personaStatusTxt = new TextBlock
            {
                Text = I18n.T(L,
                    "💡 可点击上方「📋 一键复制人设模板」快速参考格式；下方人设框留空则自动沿用当前形象自带人设。",
                    "💡 Click '📋 Copy Persona Template' to grab the starter format; leave blank to keep the built-in skin persona."),
                FontSize = 10.8,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 4),
                Foreground = skinTipBrush
            };
            stack.Children.Add(_personaStatusTxt);

            _personaBox = new TextBox
            {
                Text = _cfg.CustomPersona ?? "",
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Height = 92,
                Margin = new Thickness(0, 2, 0, 10),
                Padding = new Thickness(5)
            };
            stack.Children.Add(_personaBox);

            // 2. 引擎与分场景独立模型选择器
            stack.Children.Add(MakeLabel(I18n.T(L, "2. 看屏锐评 & 对话 AI 额度通道选择", "2. AI Backend & Quota Channel")));
            _roastEngineBox = new ComboBox { Margin = new Thickness(0, 4, 0, 8), Padding = new Thickness(5) };
            _roastEngineBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "🌟 复用本地 Antigravity 模型额度 (免 Key · 下方分场景自由选模型)", "🌟 Reuse Local Antigravity Quota (Keyless · Pick Models Below)"), Tag = "agy_local" });
            _roastEngineBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "💎 使用 Google Gemini 官方免费额度 / 外部 API [测试中 Beta] (0 消耗 Antigravity)", "💎 Custom / Google Gemini Free API Key [Beta Testing] (0 Antigravity Usage)"), Tag = "custom_api" });
            _roastEngineBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "⚡ 纯本地零延迟窗口感知吐槽 (完全离线 · 0 额度消耗)", "⚡ Local Offline Window Aware Quips (0 Quota Used)"), Tag = "local_fast" });
            SelectComboByTag(_roastEngineBox, _cfg.RoastEngine ?? "agy_local");
            stack.Children.Add(_roastEngineBox);

            stack.Children.Add(MakeLabel(I18n.T(L, "2.1 👀 看屏识图锐评 Antigravity 模型 & 思考程度（默认 Low 足够日常识图）", "2.1 👀 Screen Vision Antigravity Model & Thinking Effort")));
            stack.Children.Add(BuildAgyModelRow(_cfg.VisionModel, "gemini-4-hydrogen-low", L, out _visionModelBox, out _visionEffortBox));

            stack.Children.Add(MakeLabel(I18n.T(L, "2.2 💬 桌面聊天问答 Antigravity 模型 & 思考程度（默认 Helium Low 快速省额）", "2.2 💬 Desktop Chat Antigravity Model & Thinking Effort")));
            stack.Children.Add(BuildAgyModelRow(_cfg.ChatModel, "gemini-helium-low", L, out _chatModelBox, out _chatEffortBox));

            stack.Children.Add(MakeLabel(I18n.T(L, "2.3 🧭 探索资料圈 & /compact 压缩 Antigravity 模型 & 思考程度", "2.3 🧭 Explore & /compact Antigravity Model & Thinking Effort")));
            stack.Children.Add(BuildAgyModelRow(_cfg.ExploreModel, "gemini-helium-low", L, out _exploreModelBox, out _exploreEffortBox));

            stack.Children.Add(MakeLabel(I18n.T(L, "2.4 后台临时会话清理方式（归档可消除 unavailable 弹窗）", "2.4 Ephemeral Session Cleanup Mode")));
            _cleanupModeBox = new ComboBox { Margin = new Thickness(0, 4, 0, 10), Padding = new Thickness(5) };
            _cleanupModeBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "📦 自动归档隐藏 (Archived · 默认推荐)", "📦 Auto-Archive (Recommended · Clean Sidebar)"), Tag = "archive" });
            _cleanupModeBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "📌 保留在侧边栏历史中 (Keep)", "📌 Keep in Antigravity History (Keep)"), Tag = "keep" });
            _cleanupModeBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "🗑️ 延迟 15 秒永久删除 (Delete)", "🗑️ Delayed Permanent Delete (Delete)"), Tag = "delete" });
            SelectComboByTag(_cleanupModeBox, string.IsNullOrWhiteSpace(_cfg.EphemeralCleanupMode) ? "archive" : _cfg.EphemeralCleanupMode);
            stack.Children.Add(_cleanupModeBox);

            // 3. 自动看屏频率 & 自动 /compact 阈值 & 气泡时长
            stack.Children.Add(MakeLabel(I18n.T(L, "3. 自动看屏频率、/compact 压缩阈值与气泡停留时间", "3. Auto-Roast Interval, /compact Threshold & Bubble Timer")));
            _autoRoastBox = new ComboBox { Margin = new Thickness(0, 4, 0, 6), Padding = new Thickness(5) };
            _autoRoastBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "⏱️ 每 15 分钟自动截屏 AI 锐评一次 (默认)", "⏱️ Auto AI Screen Roast every 15 min (Default)"), Tag = "15" });
            _autoRoastBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "⏱️ 每 5 分钟自动截屏 AI 锐评一次", "⏱️ Auto AI Screen Roast every 5 min"), Tag = "5" });
            _autoRoastBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "⏱️ 每 10 分钟自动截屏 AI 锐评一次", "⏱️ Auto AI Screen Roast every 10 min"), Tag = "10" });
            _autoRoastBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "⏱️ 每 30 分钟自动截屏 AI 锐评一次", "⏱️ Auto AI Screen Roast every 30 min"), Tag = "30" });
            _autoRoastBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "⏱️ 每 60 分钟自动截屏 AI 锐评一次", "⏱️ Auto AI Screen Roast every 60 min"), Tag = "60" });
            _autoRoastBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "🔕 关闭定时 AI 截屏 (仅手动 👀看屏 时触发)", "🔕 Disable Timed Auto-Roast (Manual Only)"), Tag = "0" });
            SelectComboByTag(_autoRoastBox, (_cfg.AutoRoastIntervalMin >= 0 ? _cfg.AutoRoastIntervalMin : 15).ToString());
            stack.Children.Add(_autoRoastBox);

            _compactThresholdBox = new ComboBox { Margin = new Thickness(0, 0, 0, 6), Padding = new Thickness(5) };
            _compactThresholdBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "🗜️ 累计 6 轮后自动运行 /compact 压缩 (默认)", "🗜️ Auto /compact every 6 turns (Default)"), Tag = "6" });
            _compactThresholdBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "🗜️ 累计 4 轮后自动运行 /compact 压缩 (省额度)", "🗜️ Auto /compact every 4 turns (Compact)"), Tag = "4" });
            _compactThresholdBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "🗜️ 累计 8 轮后自动运行 /compact 压缩", "🗜️ Auto /compact every 8 turns"), Tag = "8" });
            _compactThresholdBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "🗜️ 累计 12 轮后自动运行 /compact 压缩", "🗜️ Auto /compact every 12 turns"), Tag = "12" });
            SelectComboByTag(_compactThresholdBox, (_cfg.CompactThreshold > 0 ? _cfg.CompactThreshold : 6).ToString());
            stack.Children.Add(_compactThresholdBox);

            _bubbleStayBox = new ComboBox { Margin = new Thickness(0, 0, 0, 10), Padding = new Thickness(5) };
            _bubbleStayBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "💬 气泡停留 50 秒 (默认 · 悬停阅读不消失)", "💬 Bubble Stay 50s (Default · Pause on Hover)"), Tag = "50" });
            _bubbleStayBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "💬 气泡停留 30 秒", "💬 Bubble Stay 30s"), Tag = "30" });
            _bubbleStayBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "💬 气泡停留 90 秒", "💬 Bubble Stay 90s"), Tag = "90" });
            _bubbleStayBox.Items.Add(new ComboBoxItem { Content = I18n.T(L, "📌 常驻不消失 (左键点击收起)", "📌 Sticky Until Clicked"), Tag = "0" });
            SelectComboByTag(_bubbleStayBox, _cfg.BubbleStaySeconds.ToString());
            stack.Children.Add(_bubbleStayBox);

            // 4. 资料圈根目录
            stack.Children.Add(MakeLabel(I18n.T(L, "4. 允许自主翻阅整理手账的资料圈目录（每行一个路径）", "4. Knowledge Circle Directories (One path per line)")));
            _rootsBox = new TextBox
            {
                Text = (_cfg.KnowledgeRoots != null && _cfg.KnowledgeRoots.Count > 0)
                    ? string.Join("\r\n", _cfg.KnowledgeRoots.ToArray())
                    : (Environment.GetFolderPath(Environment.SpecialFolder.Desktop) + "\r\n" + System.IO.Path.GetFullPath(System.IO.Path.Combine(EnvPaths.GetPluginRoot(), ".."))),
                AcceptsReturn = true,
                Height = 56,
                Margin = new Thickness(0, 4, 0, 10),
                Padding = new Thickness(5)
            };
            stack.Children.Add(_rootsBox);

            // 5. 缩放与置顶
            stack.Children.Add(MakeLabel(I18n.T(L,
                string.Format("5. 休眠舱与上方气泡同步尺寸缩放 ({0:0.00}x)", _cfg.Scale),
                string.Format("5. Pod & Speech Bubble Scale ({0:0.00}x)", _cfg.Scale))));
            _scaleSlider = new Slider
            {
                Minimum = 0.6,
                Maximum = 2.2,
                Value = _cfg.Scale,
                TickFrequency = 0.1,
                IsSnapToTickEnabled = true,
                Margin = new Thickness(0, 4, 0, 10)
            };
            stack.Children.Add(_scaleSlider);

            _topmostChk = new CheckBox { Content = I18n.T(L, "始终置顶于桌面 (Topmost)", "Always on Top (Topmost)"), IsChecked = _cfg.Topmost, Foreground = Foreground, Margin = new Thickness(0, 0, 0, 6) };
            _autoRoamChk = new CheckBox { Content = I18n.T(L, "待机时在屏幕上自由漫游 & 轮换娱乐项目 (魔方/火锅/听歌/掌机)", "Idle Free Roaming & Mini-Activities (Cube/Hotpot/Music/Handheld)"), IsChecked = _cfg.AutoRoam, Foreground = Foreground, Margin = new Thickness(0, 0, 0, 6) };
            _fullscreenChk = new CheckBox { Content = I18n.T(L, "全屏看视频或打游戏时自动隐身避让", "Auto-Hide During Fullscreen Apps / Games"), IsChecked = _cfg.HideOnFullscreen, Foreground = Foreground, Margin = new Thickness(0, 0, 0, 12) };
            stack.Children.Add(_topmostChk);
            stack.Children.Add(_autoRoamChk);
            stack.Children.Add(_fullscreenChk);

            // 6. 独立 Gemini 免费额度 / 第三方 OpenAI 兼容 API
            stack.Children.Add(MakeLabel(I18n.T(L, "6. Google Gemini 免费 Key / 第三方 OpenAI 兼容 API 设置 (测试阶段 / Beta)", "6. Google Gemini Free API / Custom OpenAI-Compatible API (Beta Testing)")));
            stack.Children.Add(new TextBlock
            {
                Text = I18n.T(L,
                    "💡 可在 Google AI Studio (aistudio.google.com) 免费申请 Gemini API Key（0 消耗 Antigravity 额度），也支持 DeepSeek / OpenRouter / 硅基流动等 OpenAI 兼容接口。\n⚠️ 外接 API 功能目前处于测试阶段，可能存在偶发兼容或调用 Bug，欢迎反馈：",
                    "💡 Supports free Google AI Studio Gemini API Key (0 Antigravity quota consumed), DeepSeek, OpenRouter, or any OpenAI-compatible endpoint.\n⚠️ External API integration is currently in Beta testing and may have bugs:"),
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 6),
                Foreground = mutedTipBrush
            });
            _apiUrlBox = new TextBox
            {
                Text = string.IsNullOrWhiteSpace(_cfg.CustomApiUrl) ? "https://generativelanguage.googleapis.com/v1beta/openai/chat/completions" : _cfg.CustomApiUrl,
                Margin = new Thickness(0, 2, 0, 6),
                Padding = new Thickness(5)
            };
            _apiKeyBox = new PasswordBox
            {
                Password = _cfg.CustomApiKey ?? "",
                Margin = new Thickness(0, 2, 0, 6),
                Padding = new Thickness(5)
            };
            _apiModelBox = new TextBox
            {
                Text = string.IsNullOrWhiteSpace(_cfg.CustomApiModel) ? "gemini-2.5-flash" : _cfg.CustomApiModel,
                Margin = new Thickness(0, 2, 0, 14),
                Padding = new Thickness(5)
            };
            if (isAgyTheme)
            {
                var inputBg = System.Windows.Media.Brushes.White;
                var inputFg = new SolidColorBrush(System.Windows.Media.Color.FromRgb(30, 41, 59));
                var inputBorder = new SolidColorBrush(System.Windows.Media.Color.FromRgb(199, 214, 242));
                var caretBlue = new SolidColorBrush(System.Windows.Media.Color.FromRgb(59, 130, 246));
                foreach (var tb in new TextBox[] { _petNameBox, _personaBox, _rootsBox, _apiUrlBox, _apiModelBox })
                {
                    tb.Background = inputBg;
                    tb.Foreground = inputFg;
                    tb.BorderBrush = inputBorder;
                    tb.CaretBrush = caretBlue;
                }
                _apiKeyBox.Background = inputBg;
                _apiKeyBox.Foreground = inputFg;
                _apiKeyBox.BorderBrush = inputBorder;
                _apiKeyBox.CaretBrush = caretBlue;
                foreach (var cb in new ComboBox[] { _langBox, _skinBox, _modeLockBox, _outfitBox, _roastEngineBox, _visionModelBox, _visionEffortBox, _chatModelBox, _chatEffortBox, _exploreModelBox, _exploreEffortBox, _cleanupModeBox, _autoRoastBox, _compactThresholdBox, _bubbleStayBox })
                {
                    if (cb != null)
                    {
                        cb.Foreground = inputFg;
                        cb.BorderBrush = inputBorder;
                    }
                }
            }
            stack.Children.Add(new TextBlock { Text = I18n.T(L, "接口地址 (Endpoint):", "Endpoint URL:"), FontSize = 11, Foreground = subLabelBrush });
            stack.Children.Add(_apiUrlBox);
            stack.Children.Add(new TextBlock { Text = "API Key:", FontSize = 11, Foreground = subLabelBrush });
            stack.Children.Add(_apiKeyBox);
            stack.Children.Add(new TextBlock { Text = I18n.T(L, "模型名称 (如 gemini-2.5-flash / deepseek-chat):", "Model Name (e.g. gemini-2.5-flash / deepseek-chat):"), FontSize = 11, Foreground = subLabelBrush });
            stack.Children.Add(_apiModelBox);

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var saveBtn = new Button
            {
                Content = I18n.T(L, "💾 保存并应用", "💾 Save & Apply"),
                Width = 132,
                Height = 34,
                Background = isAgyTheme
                    ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 1, 1,
                        AuroraTheme.Stop(0.0, 37, 99, 235),
                        AuroraTheme.Stop(1.0, 99, 102, 241))
                    : new SolidColorBrush(System.Windows.Media.Color.FromRgb(217, 119, 6)),
                BorderBrush = new SolidColorBrush(isAgyTheme
                    ? System.Windows.Media.Color.FromRgb(79, 70, 229)
                    : System.Windows.Media.Color.FromRgb(180, 83, 9)),
                Foreground = System.Windows.Media.Brushes.White,
                FontWeight = FontWeights.Bold,
                Cursor = Cursors.Hand,
                Margin = new Thickness(0, 0, 8, 0)
            };
            saveBtn.Click += OnSaveClick;
            var closeBtn = new Button { Content = I18n.T(L, "关闭", "Close"), Width = 80, Height = 34, Cursor = Cursors.Hand };
            if (isAgyTheme)
            {
                closeBtn.Background = AuroraTheme.Grad(0, 0, 0, 1,
                    AuroraTheme.Stop(0.0, 255, 255, 255),
                    AuroraTheme.Stop(1.0, 239, 243, 250));
                closeBtn.Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 65, 85));
                closeBtn.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(199, 214, 242));
            }
            closeBtn.Click += (s, e) => Close();
            btnPanel.Children.Add(saveBtn);
            btnPanel.Children.Add(closeBtn);
            stack.Children.Add(btnPanel);

            root.Content = stack;
            Content = root;
            _isRebuilding = false;
        }

        private static void PopulateSkinComboBox(ComboBox box, string lang, string selectedSkinId)
        {
            box.Items.Clear();
            box.Items.Add(new ComboBoxItem
            {
                Content = I18n.T(lang, "🚀 Antigravity 悬浮拱门 Logo (默认主形象)", "🚀 Antigravity Levitating Logo (Default)"),
                Tag = "antigravity"
            });
            box.Items.Add(new ComboBoxItem
            {
                Content = I18n.T(lang, "🍵 经典琥珀小团子 (Classic Dango)", "🍵 Classic Amber Dango"),
                Tag = "classic_dango"
            });
            foreach (string file in CustomSkinManager.ListCustomSkinFiles())
            {
                string lower = file.ToLowerInvariant();
                bool isSheet = lower.EndsWith("_sheet.png") || lower.EndsWith("_spritesheet.png");
                box.Items.Add(new ComboBoxItem
                {
                    Content = (isSheet ? "🎞️ " : "🖼️ ") + file + (isSheet ? " (4×7)" : ""),
                    Tag = "custom:" + file
                });
            }
            SelectComboByTag(box, string.IsNullOrWhiteSpace(selectedSkinId) ? "antigravity" : selectedSkinId);
        }

        private void OnUploadSkinClick()
        {
            string L = _uiLang;
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = I18n.T(L, "选择自定义桌宠形象 PNG 文件", "Select Custom Pet Skin PNG"),
                Filter = "PNG Image (*.png)|*.png",
                Multiselect = false
            };
            if (dlg.ShowDialog(this) == true)
            {
                string newSkinId, msg;
                bool ok = CustomSkinManager.ValidateAndInstallSkin(dlg.FileName, L, out newSkinId, out msg);
                if (ok)
                {
                    PopulateSkinComboBox(_skinBox, L, newSkinId);
                    MessageBox.Show(this, msg, I18n.T(L, "形象上传成功", "Upload Successful"), MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(this, msg, I18n.T(L, "形象未通过校验", "Validation Failed"), MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
        }

        private void ShowSkinSpecDialog()
        {
            string L = _uiLang;
            string specText = I18n.T(L,
                "【本地自定义形象上传规格说明】\n\n" +
                "1. 文件格式：仅支持透明背景 PNG (.png)，强烈建议开启 Alpha 透明通道，透明区将自动穿透鼠标点击。\n" +
                "2. 体积与尺寸：文件 <= 5 MB；分辨率 32×32 px ~ 2048×2048 px。\n" +
                "3. 两种模式自动识别：\n" +
                "   • 模式 A（单张静态图）：任意普通 *.png（建议 160×152 ~ 512×512），自动获赠悬停飘浮、拖拽摇摆与果冻 Q 弹动效。\n" +
                "   • 模式 B（多状态精灵图）：文件名以 *_sheet.png 或 *_spritesheet.png 结尾，必须为 4列 × 7行 网格（宽>=128 且能被 4 整除，高>=224 且能被 7 整除，如 320×532）：\n" +
                "     第1行 Idle | 第2行 Thinking | 第3行 Coding | 第4行 GeekLab\n" +
                "     第5行 Ready | 第6行 Blocked | 第7行 Nap\n\n" +
                "4. 存放目录：" + EnvPaths.GetSkinsDir() + "\n" +
                "5. 未来计划 (v1.1.0)：即将推出线上社区形象分享与一键下载商店！",
                "[Custom Pet Skin Upload Specification]\n\n" +
                "1. Format: Transparent PNG (.png) only (RGBA alpha supported; transparent areas are click-through).\n" +
                "2. Limits: File size <= 5 MB; resolution 32x32 px to 2048x2048 px.\n" +
                "3. Two Auto-Detected Modes:\n" +
                "   • Mode A (Single Image): Any *.png (recommended 160x152 ~ 512x512). Inherits smooth floating, drag tilt, and bounce physics.\n" +
                "   • Mode B (Spritesheet): Name ending with *_sheet.png or *_spritesheet.png. Must be a 4-column x 7-row grid (width divisible by 4 >= 128, height divisible by 7 >= 224, e.g. 320x532):\n" +
                "     Row 1 Idle | Row 2 Thinking | Row 3 Coding | Row 4 GeekLab\n" +
                "     Row 5 Ready | Row 6 Blocked | Row 7 Nap\n\n" +
                "4. Storage Folder: " + EnvPaths.GetSkinsDir() + "\n" +
                "5. Roadmap (v1.1.0): Online Community Skin Sharing & Download Hub!");
            MessageBox.Show(this, specText, I18n.T(L, "自定义形象规格与说明", "Custom Skin Specification"), MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private Button MakeActionBtn(string text, RoutedEventHandler onClick)
        {
            var b = new Button
            {
                Content = text,
                Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(0, 0, 6, 6),
                Background = _isAgyTheme
                    ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 0, 1,
                        AuroraTheme.Stop(0.0, 255, 255, 255),
                        AuroraTheme.Stop(1.0, 236, 243, 255))
                    : new SolidColorBrush(System.Windows.Media.Color.FromRgb(68, 49, 37)),
                Foreground = new SolidColorBrush(_isAgyTheme
                    ? System.Windows.Media.Color.FromRgb(37, 99, 235)
                    : System.Windows.Media.Color.FromRgb(253, 224, 71)),
                BorderBrush = _isAgyTheme
                    ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 1, 1,
                        AuroraTheme.Stop(0.0, 147, 197, 253),
                        AuroraTheme.Stop(1.0, 165, 180, 252))
                    : new SolidColorBrush(System.Windows.Media.Color.FromRgb(181, 142, 107)),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            b.Click += onClick;
            return b;
        }

        private TextBlock MakeLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 12.2,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(_isAgyTheme
                    ? System.Windows.Media.Color.FromRgb(37, 99, 235)
                    : System.Windows.Media.Color.FromRgb(253, 224, 71))
            };
        }

        private static void SelectComboByTag(ComboBox box, string tag)
        {
            foreach (ComboBoxItem item in box.Items)
            {
                if (string.Equals(Convert.ToString(item.Tag), tag, StringComparison.OrdinalIgnoreCase))
                {
                    box.SelectedItem = item;
                    return;
                }
            }
            if (box.Items.Count > 0) box.SelectedIndex = 0;
        }

        private static bool SupportsThinkingEffort(string baseId)
        {
            string l = (baseId ?? "").Trim().ToLowerInvariant();
            return l == "gemini-helium" || l == "gemini-4-hydrogen" || l == "gemini-4-neon" || l == "gemini-4-carbon" || l == "claude-sonnet-5-5" || l == "claude-opus-5-5";
        }

        private static bool SupportsXHighEffort(string baseId)
        {
            string l = (baseId ?? "").Trim().ToLowerInvariant();
            return l == "gemini-helium" || l == "gemini-4-hydrogen" || l == "gemini-4-neon";
        }

        private static string NormalizeModelId(string raw, string fallback)
        {
            string val = (raw ?? "").Trim();
            if (string.IsNullOrEmpty(val)) return fallback;
            if (string.Equals(val, "flash", StringComparison.OrdinalIgnoreCase)
                || string.Equals(val, "gemini-4-hydrogen-tiered-high", StringComparison.OrdinalIgnoreCase))
                return "gemini-4-hydrogen-low";
            if (string.Equals(val, "flash_lite", StringComparison.OrdinalIgnoreCase))
                return "gemini-4-neon-low";
            if (string.Equals(val, "pro", StringComparison.OrdinalIgnoreCase)
                || string.Equals(val, "gemini-4-argon-high", StringComparison.OrdinalIgnoreCase))
                return "gemini-4-neon-low";
            if (val.StartsWith("gemini-4-hydrogen-tiered-", StringComparison.OrdinalIgnoreCase))
                return "gemini-4-hydrogen-" + val.Substring("gemini-4-hydrogen-tiered-".Length).ToLowerInvariant();
            return val;
        }

        private static void ParseAgyModelAndEffort(string raw, string defaultFullId, out string baseModel, out string effort)
        {
            string norm = NormalizeModelId(raw, defaultFullId);
            string lower = norm.ToLowerInvariant();
            if (lower.StartsWith("gemini-pro-orchestrator"))
            {
                baseModel = norm;
                effort = "low";
                return;
            }
            if (lower.EndsWith("-xhigh"))
            {
                baseModel = norm.Substring(0, norm.Length - 6);
                effort = "xhigh";
            }
            else if (lower.EndsWith("-high"))
            {
                baseModel = norm.Substring(0, norm.Length - 5);
                effort = "high";
            }
            else if (lower.EndsWith("-medium"))
            {
                baseModel = norm.Substring(0, norm.Length - 7);
                effort = "medium";
            }
            else if (lower.EndsWith("-low"))
            {
                baseModel = norm.Substring(0, norm.Length - 4);
                effort = "low";
            }
            else
            {
                baseModel = norm;
                effort = "low";
            }
        }

        private static ComboBox CreateAgyModelComboBox(string baseModel, string lang)
        {
            var box = new ComboBox { IsEditable = true, Padding = new Thickness(5) };
            box.Items.Add(new ComboBoxItem { Content = I18n.T(lang, "⚡ Gemini Helium (高速高效 · 全计划可用/新上线) [gemini-helium]", "⚡ Gemini Helium (Fast & Efficient · All Plans · New) [gemini-helium]"), Tag = "gemini-helium" });
            box.Items.Add(new ComboBoxItem { Content = I18n.T(lang, "🚀 Gemini 4 Hydrogen (高速多模态 · 全计划可用) [gemini-4-hydrogen]", "🚀 Gemini 4 Hydrogen (Fast Vision · All Plans) [gemini-4-hydrogen]"), Tag = "gemini-4-hydrogen" });
            box.Items.Add(new ComboBoxItem { Content = I18n.T(lang, "🌟 Gemini 4 Neon (Gemini 旗舰推理 · Pro/Ultra) [gemini-4-neon]", "🌟 Gemini 4 Neon (Flagship Reasoning · Pro/Ultra) [gemini-4-neon]"), Tag = "gemini-4-neon" });
            box.Items.Add(new ComboBoxItem { Content = I18n.T(lang, "💎 Gemini 4 Carbon (前沿深度推理 · Pro/Ultra) [gemini-4-carbon]", "💎 Gemini 4 Carbon (Frontier Reasoning · Pro/Ultra) [gemini-4-carbon]"), Tag = "gemini-4-carbon" });
            box.Items.Add(new ComboBoxItem { Content = I18n.T(lang, "✨ Claude Sonnet 5.5 (均衡主力模型) [claude-sonnet-5-5]", "✨ Claude Sonnet 5.5 (Balanced Flagship) [claude-sonnet-5-5]"), Tag = "claude-sonnet-5-5" });
            box.Items.Add(new ComboBoxItem { Content = I18n.T(lang, "🎭 Claude Opus 5.5 (Claude 旗舰模型) [claude-opus-5-5]", "🎭 Claude Opus 5.5 (Claude Flagship) [claude-opus-5-5]"), Tag = "claude-opus-5-5" });
            box.Items.Add(new ComboBoxItem { Content = I18n.T(lang, "🧭 Orchestrator (Neon) (规划+执行编排 · 固定档) [gemini-pro-orchestrator-neon]", "🧭 Orchestrator (Neon) (Planner+Executor · Fixed) [gemini-pro-orchestrator-neon]"), Tag = "gemini-pro-orchestrator-neon" });
            box.Items.Add(new ComboBoxItem { Content = I18n.T(lang, "🧭 Orchestrator (Carbon) (规划+执行编排 · 固定档) [gemini-pro-orchestrator]", "🧭 Orchestrator (Carbon) (Planner+Executor · Fixed) [gemini-pro-orchestrator]"), Tag = "gemini-pro-orchestrator" });

            SelectOrSetEditableCombo(box, string.IsNullOrWhiteSpace(baseModel) ? "gemini-helium" : baseModel);
            return box;
        }

        private static ComboBox CreateAgyEffortComboBox(string effort, string lang)
        {
            var box = new ComboBox
            {
                Width = 132,
                Padding = new Thickness(5),
                ToolTip = I18n.T(lang,
                    "Antigravity 模型思考程度（仅对 Antigravity 生效；Carbon 与 Claude 5.5 最高支持 High，Orchestrator 为固定档）",
                    "Thinking effort for Antigravity models only (Carbon/Claude 5.5 max at High; Orchestrator uses fixed tier)")
            };
            box.Items.Add(new ComboBoxItem { Content = I18n.T(lang, "🟢 Low (低思考)", "🟢 Low"), Tag = "low" });
            box.Items.Add(new ComboBoxItem { Content = I18n.T(lang, "🟡 Medium (中思考)", "🟡 Medium"), Tag = "medium" });
            box.Items.Add(new ComboBoxItem { Content = I18n.T(lang, "🟠 High (高思考)", "🟠 High"), Tag = "high" });
            box.Items.Add(new ComboBoxItem { Content = I18n.T(lang, "🔴 XHigh (极高)", "🔴 XHigh"), Tag = "xhigh" });
            SelectComboByTag(box, string.IsNullOrWhiteSpace(effort) ? "low" : effort);
            return box;
        }

        private static DockPanel BuildAgyModelRow(string currentVal, string defaultFullId, string lang, out ComboBox modelBox, out ComboBox effortBox)
        {
            string baseId;
            string effort;
            ParseAgyModelAndEffort(currentVal, defaultFullId, out baseId, out effort);
            if (!SupportsXHighEffort(baseId) && string.Equals(effort, "xhigh", StringComparison.OrdinalIgnoreCase))
            {
                effort = "high";
            }

            ComboBox mBox = CreateAgyModelComboBox(baseId, lang);
            ComboBox eBox = CreateAgyEffortComboBox(effort, lang);
            eBox.IsEnabled = SupportsThinkingEffort(baseId);
            eBox.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(eBox, Dock.Right);

            mBox.SelectionChanged += (s, ev) =>
            {
                var sel = mBox.SelectedItem as ComboBoxItem;
                string bId = sel != null ? Convert.ToString(sel.Tag) : GetEditableComboTagOrText(mBox, "");
                eBox.IsEnabled = SupportsThinkingEffort(bId);
                var effSel = eBox.SelectedItem as ComboBoxItem;
                if (eBox.IsEnabled && !SupportsXHighEffort(bId) && effSel != null && string.Equals(Convert.ToString(effSel.Tag), "xhigh", StringComparison.OrdinalIgnoreCase))
                {
                    SelectComboByTag(eBox, "high");
                }
            };

            var row = new DockPanel { Margin = new Thickness(0, 4, 0, 8) };
            row.Children.Add(eBox);
            row.Children.Add(mBox);
            modelBox = mBox;
            effortBox = eBox;
            return row;
        }

        private static void SelectOrSetEditableCombo(ComboBox box, string tagOrText)
        {
            foreach (ComboBoxItem item in box.Items)
            {
                if (string.Equals(Convert.ToString(item.Tag), tagOrText, StringComparison.OrdinalIgnoreCase))
                {
                    box.SelectedItem = item;
                    return;
                }
            }
            box.Text = tagOrText ?? "gemini-4-hydrogen";
        }

        private static string GetEditableComboTagOrText(ComboBox box, string fallback)
        {
            var item = box.SelectedItem as ComboBoxItem;
            if (item != null && item.Tag != null) return Convert.ToString(item.Tag).Trim();
            string txt = (box.Text ?? "").Trim();
            if (string.IsNullOrEmpty(txt)) return fallback;
            int lb = txt.LastIndexOf('[');
            int rb = txt.LastIndexOf(']');
            if (lb >= 0 && rb > lb + 1)
            {
                return txt.Substring(lb + 1, rb - lb - 1).Trim();
            }
            return NormalizeModelId(txt, fallback);
        }

        private static string ComposeAgyModelId(ComboBox modelBox, ComboBox effortBox, string defaultFullId)
        {
            string baseId = GetEditableComboTagOrText(modelBox, "");
            if (string.IsNullOrWhiteSpace(baseId)) return defaultFullId;
            if (!SupportsThinkingEffort(baseId)) return baseId;

            var effItem = effortBox != null ? effortBox.SelectedItem as ComboBoxItem : null;
            string effort = effItem != null ? Convert.ToString(effItem.Tag).Trim().ToLowerInvariant() : "low";
            if (string.IsNullOrEmpty(effort)) effort = "low";
            if (!SupportsXHighEffort(baseId) && effort == "xhigh") effort = "high";
            return baseId + "-" + effort;
        }

        private static string BuildPersonaTemplate(string lang, bool isAgyTheme, string petName)
        {
            string name = string.IsNullOrWhiteSpace(petName)
                ? "antigravity_pet"
                : petName.Trim();
            if (isAgyTheme)
            {
                return I18n.T(lang,
                    "【角色名称】" + name + "\r\n" +
                    "【外貌与所在】珠光极光白悬浮休眠舱内的四色全息 AI 桌宠\r\n" +
                    "【性格特征】机敏灵动、细心靠谱、毒舌中带着关心\r\n" +
                    "【说话风格】简短轻快、有梗但不啰嗦，会结合电脑屏幕和手账内容回应\r\n" +
                    "【专属口头禅/偏好】爱喝现磨咖啡攒额度，任务搞定爱举香槟庆祝",
                    "[Name] " + name + "\r\n" +
                    "[Appearance & Pod] 4-color levitating hologram inside a pearlescent aurora stasis pod\r\n" +
                    "[Personality] Sharp, witty, attentive, playfully teasing yet genuinely helpful\r\n" +
                    "[Speaking Style] Crisp and breezy; references screen context & notebook naturally\r\n" +
                    "[Catchphrases & Rules] Fueled by freshly brewed coffee (Quota Energy); celebrates wins with champagne");
            }
            return I18n.T(lang,
                "【角色名称】" + name + "\r\n" +
                "【外貌与所在】复古暖茶色悬浮休眠舱里的琥珀全息小团子\r\n" +
                "【性格特征】佛系慵懒、敏锐温柔、幽默有梗\r\n" +
                "【说话风格】语气温软带点吐槽，会结合桌面内容和资料圈手账聊天\r\n" +
                "【专属口头禅/偏好】爱喝暖茶攒茶力，工程模式爱看示波器与透镜光路，完成任务举香槟庆祝",
                "[Name] " + name + "\r\n" +
                "[Appearance & Pod] Translucent amber dango hologram inside a retro warm-tea stasis pod\r\n" +
                "[Personality] Cozy, laid-back, perceptive, warm with gentle humor\r\n" +
                "[Speaking Style] Relaxed and friendly; weaves in screen observations & notebook notes\r\n" +
                "[Catchphrases & Rules] Loves warm tea (Tea Energy); enjoys oscilloscope & optics lab; celebrates wins with champagne");
        }

        private void OnSaveClick(object sender, RoutedEventArgs e)
        {
            var langItem = _langBox.SelectedItem as ComboBoxItem;
            var skinItem = _skinBox.SelectedItem as ComboBoxItem;
            var modeItem = _modeLockBox.SelectedItem as ComboBoxItem;
            var engItem = _roastEngineBox.SelectedItem as ComboBoxItem;
            var cleanItem = _cleanupModeBox.SelectedItem as ComboBoxItem;
            var autoItem = _autoRoastBox.SelectedItem as ComboBoxItem;
            var compItem = _compactThresholdBox.SelectedItem as ComboBoxItem;

            _cfg.Language = langItem != null ? Convert.ToString(langItem.Tag) : "zh";
            _cfg.ActiveSkin = skinItem != null ? Convert.ToString(skinItem.Tag) : "antigravity";
            _cfg.PetName = (_petNameBox != null && !string.IsNullOrWhiteSpace(_petNameBox.Text)) ? _petNameBox.Text.Trim() : "antigravity_pet";
            _cfg.CustomPersona = _personaBox != null ? (_personaBox.Text ?? "").Trim() : "";
            _cfg.ManualModeLock = modeItem != null ? Convert.ToString(modeItem.Tag) : "auto";
            _cfg.RoastEngine = engItem != null ? Convert.ToString(engItem.Tag) : "agy_local";
            _cfg.VisionModel = ComposeAgyModelId(_visionModelBox, _visionEffortBox, "gemini-4-hydrogen-low");
            _cfg.ChatModel = ComposeAgyModelId(_chatModelBox, _chatEffortBox, "gemini-helium-low");
            _cfg.ExploreModel = ComposeAgyModelId(_exploreModelBox, _exploreEffortBox, "gemini-helium-low");
            _cfg.AgyModelTier = _cfg.VisionModel;
            _cfg.EphemeralCleanupMode = cleanItem != null ? Convert.ToString(cleanItem.Tag) : "archive";

            int autoMin = 15;
            if (autoItem != null) int.TryParse(Convert.ToString(autoItem.Tag), out autoMin);
            _cfg.AutoRoastIntervalMin = autoMin;

            int compTh = 6;
            if (compItem != null) int.TryParse(Convert.ToString(compItem.Tag), out compTh);
            _cfg.CompactThreshold = compTh;

            var stayItem = _bubbleStayBox.SelectedItem as ComboBoxItem;
            int staySec = 50;
            if (stayItem != null) int.TryParse(Convert.ToString(stayItem.Tag), out staySec);
            _cfg.BubbleStaySeconds = staySec;

            var roots = new List<string>();
            foreach (string line in (_rootsBox.Text ?? "").Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string trimmed = line.Trim();
                if (!string.IsNullOrEmpty(trimmed)) roots.Add(trimmed);
            }
            if (roots.Count > 0) _cfg.KnowledgeRoots = roots;

            _cfg.Scale = Math.Round(_scaleSlider.Value, 2);
            _cfg.Topmost = _topmostChk.IsChecked == true;
            _cfg.AutoRoam = _autoRoamChk.IsChecked == true;
            _cfg.HideOnFullscreen = _fullscreenChk.IsChecked == true;
            var outfitItem = _outfitBox.SelectedItem as ComboBoxItem;
            _cfg.SeasonOutfit = outfitItem != null ? Convert.ToString(outfitItem.Tag) : "winter";
            if (_apiUrlBox != null) _cfg.CustomApiUrl = _apiUrlBox.Text.Trim();
            if (_apiKeyBox != null) _cfg.CustomApiKey = _apiKeyBox.Password.Trim();
            if (_apiModelBox != null) _cfg.CustomApiModel = _apiModelBox.Text.Trim();

            _owner.ApplyConfigChanges();
            Close();
        }
    }

    // =========================================================================
    // 记忆与手账侧边大弹窗（智能探测桌宠左右余量、支持滚轮/滚动条长文阅读与划词复制）
    // =========================================================================
    internal class MemoryStatusWindow : Window
    {
        private readonly MainPetWindow _owner;
        private Border _outerBorder;
        private TextBlock _titleText;
        private Border _divider;
        private System.Windows.Controls.TextBox _bodyBox;
        private TextBlock _footerHint;
        private Button _refreshBtn;
        private Button _copyBtn;
        private Button _closeBtn;
        private DispatcherTimer _copyResetTimer;
        private bool _isClosing = false;

        public MemoryStatusWindow(MainPetWindow owner)
        {
            _owner = owner;
            Title = "Memory & Notebook";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = System.Windows.Media.Brushes.Transparent;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Width = 380;

            BuildUi();

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) Hide();
            };
            Closing += (s, e) => { _isClosing = true; };
        }

        public bool IsDisposedWindow { get { return _isClosing; } }

        private Button MakeHeaderBtn(string content, RoutedEventHandler onClick)
        {
            var btn = new Button
            {
                Content = content,
                FontSize = 11.5,
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(4, 0, 0, 0),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            btn.Click += onClick;
            return btn;
        }

        private void BuildUi()
        {
            _outerBorder = new Border
            {
                CornerRadius = new CornerRadius(12),
                BorderThickness = new Thickness(2.0),
                Padding = new Thickness(14, 11, 14, 11),
                Margin = new Thickness(8)
            };

            var root = new StackPanel();

            var headerDock = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 6) };
            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };

            _refreshBtn = MakeHeaderBtn("🔄", (s, e) =>
            {
                if (_owner != null) _owner.TriggerMemoryAction("memory_status");
            });
            _copyBtn = MakeHeaderBtn("📋", (s, e) => CopyBodyToClipboard());
            _closeBtn = MakeHeaderBtn("✕", (s, e) => Hide());

            btnPanel.Children.Add(_refreshBtn);
            btnPanel.Children.Add(_copyBtn);
            btnPanel.Children.Add(_closeBtn);
            DockPanel.SetDock(btnPanel, Dock.Right);
            headerDock.Children.Add(btnPanel);

            _titleText = new TextBlock
            {
                Text = "🧠 Memory Status",
                FontSize = 13.0,
                FontWeight = FontWeights.Bold,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            headerDock.Children.Add(_titleText);
            root.Children.Add(headerDock);

            _divider = new Border
            {
                Height = 1,
                Margin = new Thickness(0, 0, 0, 8)
            };
            root.Children.Add(_divider);

            _bodyBox = new System.Windows.Controls.TextBox
            {
                IsReadOnly = true,
                IsReadOnlyCaretVisible = false,
                BorderThickness = new Thickness(0),
                Background = System.Windows.Media.Brushes.Transparent,
                TextWrapping = TextWrapping.Wrap,
                AcceptsReturn = true,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                FontSize = 12.5,
                Padding = new Thickness(2, 2, 6, 4),
                MinHeight = 130,
                MaxHeight = 420
            };
            root.Children.Add(_bodyBox);

            _footerHint = new TextBlock
            {
                FontSize = 10.5,
                Margin = new Thickness(0, 6, 0, 0),
                Opacity = 0.78
            };
            root.Children.Add(_footerHint);

            _outerBorder.Child = root;
            Content = _outerBorder;

            _copyResetTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
            _copyResetTimer.Tick += (s, e) =>
            {
                _copyResetTimer.Stop();
                if (_copyBtn != null) _copyBtn.Content = "📋";
            };
        }

        private void CopyBodyToClipboard()
        {
            try
            {
                string full = (_titleText != null ? _titleText.Text + "\r\n\r\n" : "") + (_bodyBox != null ? (_bodyBox.Text ?? "") : "");
                System.Windows.Clipboard.SetText(full);
                if (_copyBtn != null) _copyBtn.Content = "✓";
                if (_copyResetTimer != null)
                {
                    _copyResetTimer.Stop();
                    _copyResetTimer.Start();
                }
            }
            catch { }
        }

        public void ApplyTheme(bool agy, string lang)
        {
            bool en = string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase);
            var font = agy ? AuroraTheme.AgyFont : AuroraTheme.TeaFont;
            this.FontFamily = font;

            _outerBorder.Background = agy
                ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 1, 1,
                    AuroraTheme.Stop(0.0, 250, 255, 255, 255),
                    AuroraTheme.Stop(0.55, 250, 242, 247, 255),
                    AuroraTheme.Stop(1.0, 250, 243, 238, 255))
                : new SolidColorBrush(System.Windows.Media.Color.FromArgb(248, 42, 31, 24));
            _outerBorder.BorderBrush = agy
                ? AuroraTheme.PrismBorderBrush()
                : new SolidColorBrush(System.Windows.Media.Color.FromRgb(218, 188, 154));
            _outerBorder.BorderThickness = new Thickness(agy ? 2.0 : 1.8);
            _outerBorder.Effect = agy ? AuroraTheme.CardShadow(12, 3, 0.22) : null;

            _titleText.Foreground = new SolidColorBrush(agy
                ? System.Windows.Media.Color.FromRgb(37, 99, 235)
                : System.Windows.Media.Color.FromRgb(253, 224, 71));
            _titleText.FontFamily = font;

            _divider.Background = new SolidColorBrush(agy
                ? System.Windows.Media.Color.FromArgb(140, 148, 163, 184)
                : System.Windows.Media.Color.FromArgb(120, 218, 188, 154));

            _bodyBox.Foreground = new SolidColorBrush(agy
                ? System.Windows.Media.Color.FromRgb(30, 41, 59)
                : System.Windows.Media.Color.FromRgb(243, 226, 204));
            _bodyBox.SelectionBrush = new SolidColorBrush(agy
                ? System.Windows.Media.Color.FromRgb(147, 197, 253)
                : System.Windows.Media.Color.FromRgb(180, 120, 60));
            _bodyBox.FontFamily = font;

            _footerHint.Foreground = new SolidColorBrush(agy
                ? System.Windows.Media.Color.FromRgb(100, 116, 139)
                : System.Windows.Media.Color.FromRgb(218, 188, 154));
            _footerHint.FontFamily = font;
            _footerHint.Text = en
                ? "Scroll to read full log · Select text to copy · Esc or ✕ to close"
                : "滚轮/滚动条查看全文 · 支持划词复制 · 按 Esc 或点 ✕ 关闭";

            System.Windows.Media.Brush btnBg = agy
                ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 0, 1,
                    AuroraTheme.Stop(0.0, 255, 255, 255),
                    AuroraTheme.Stop(1.0, 235, 242, 254))
                : new SolidColorBrush(System.Windows.Media.Color.FromRgb(68, 49, 37));
            var btnFg = new SolidColorBrush(agy
                ? System.Windows.Media.Color.FromRgb(30, 41, 59)
                : System.Windows.Media.Color.FromRgb(243, 226, 204));
            var btnBd = new SolidColorBrush(agy
                ? System.Windows.Media.Color.FromRgb(191, 210, 244)
                : System.Windows.Media.Color.FromRgb(140, 104, 73));
            foreach (var btn in new Button[] { _refreshBtn, _copyBtn, _closeBtn })
            {
                if (btn == null) continue;
                btn.Background = btnBg;
                btn.Foreground = btnFg;
                btn.BorderBrush = btnBd;
                btn.FontFamily = font;
            }
            _refreshBtn.ToolTip = en ? "Refresh memory status" : "刷新当前记忆与手账状态";
            _copyBtn.ToolTip = en ? "Copy full memory report" : "一键复制完整记忆报告";
            _closeBtn.ToolTip = en ? "Close panel (Esc)" : "关闭记忆面板 (Esc)";
        }

        public void UpdateContent(string title, string body)
        {
            if (_titleText != null) _titleText.Text = string.IsNullOrWhiteSpace(title) ? "🧠 Memory Status" : title;
            if (_bodyBox != null)
            {
                _bodyBox.Text = body ?? "";
                _bodyBox.ScrollToHome();
            }
        }

        public void RepositionNearPet(double podLeft, double podRight, double podCenterY)
        {
            var wa = SystemParameters.WorkArea;
            double spaceLeft = podLeft - wa.Left;
            double spaceRight = wa.Right - podRight;
            bool placeLeft = spaceLeft >= spaceRight;

            double availSide = placeLeft ? spaceLeft : spaceRight;
            double targetW = availSide >= 340
                ? Math.Min(440, availSide - 18)
                : Math.Min(400, wa.Width - 24);
            Width = Math.Max(310, targetW);

            if (_bodyBox != null)
            {
                _bodyBox.MaxHeight = Math.Min(450, Math.Max(220, wa.Height - 180));
            }
            UpdateLayout();

            double panelW = ActualWidth > 0 ? ActualWidth : Width;
            double panelH = ActualHeight > 0 ? ActualHeight : 340;
            double gap = 4;

            double rawLeft = placeLeft ? (podLeft - panelW - gap) : (podRight + gap);
            Left = Math.Max(wa.Left + 8, Math.Min(wa.Right - panelW - 8, rawLeft));
            Top = Math.Max(wa.Top + 10, Math.Min(wa.Bottom - panelH - 10, podCenterY - panelH / 2.0));
        }
    }

    // =========================================================================
    // 多项目实时进程采集服务（纯 C# 本地直连 ConversationService + transcript.jsonl，零子进程开销）
    // =========================================================================
    internal class ProjectSessionItem
    {
        public string ConvId;
        public string Title;
        public string RunState;
        public string ModelBadge;
        public string Severity;       // error_model | error_api | error_retry | stalled | running | idle
        public int Priority;          // 0=model_err, 1=api_err/retry, 2=stalled, 3=running, 4=idle
        public string StatusLabel;
        public string Detail;
        public string RawError;
        public string ErrorFingerprint;
        public DateTime LastUpdateUtc;
        public DateTime LatestActivityUtc;
    }

    internal class ProjectMonitorSnapshot
    {
        public bool Connected;
        public string StatusMessage;
        public DateTime FetchedAtUtc;
        public List<ProjectSessionItem> Items;
        public int RunningCount;
        public int ErrorCount;
        public int StalledCount;
        public int HiddenIdleCount;

        public ProjectMonitorSnapshot()
        {
            Items = new List<ProjectSessionItem>();
            FetchedAtUtc = DateTime.UtcNow;
        }
    }

    internal static class AntigravityMonitorService
    {
        private static string _cachedAddr = "";
        private static string _cachedCsrf = "";
        private static string _cachedAppData = "";

        public static DateTime ParseIsoUtc(string iso)
        {
            if (string.IsNullOrWhiteSpace(iso)) return DateTime.MinValue;
            string s = iso.Trim();
            try
            {
                // .NET Framework 4.x DateTime.TryParse 不支持 9 位纳秒小数（如 .157503400Z），先截断到最多 7 位！
                int dot = s.IndexOf('.');
                if (dot > 0)
                {
                    int endFrac = dot + 1;
                    while (endFrac < s.Length && char.IsDigit(s[endFrac])) endFrac++;
                    int fracLen = endFrac - (dot + 1);
                    if (fracLen > 7)
                    {
                        s = s.Substring(0, dot + 1 + 7) + s.Substring(endFrac);
                    }
                }
                DateTime dt;
                if (DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out dt))
                {
                    return dt.ToUniversalTime();
                }
            }
            catch { }
            return DateTime.MinValue;
        }

        private static bool CheckHealthz(int port)
        {
            if (port <= 0) return false;
            try
            {
                var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + port + "/healthz");
                req.Method = "GET";
                req.Proxy = null;
                req.Timeout = 650;
                req.ReadWriteTimeout = 650;
                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    return resp.StatusCode == HttpStatusCode.OK;
                }
            }
            catch { return false; }
        }

        private static string PostLsApi(string address, string csrf, string method, string jsonBody, out int statusCode)
        {
            statusCode = 0;
            try
            {
                string host = "127.0.0.1";
                int port = 5387;
                string[] sp = (address ?? "").Split(':');
                if (sp.Length >= 2)
                {
                    if (!string.IsNullOrWhiteSpace(sp[0]) && !string.Equals(sp[0], "localhost", StringComparison.OrdinalIgnoreCase))
                        host = sp[0];
                    int.TryParse(sp[1], out port);
                }
                var req = (HttpWebRequest)WebRequest.Create("http://" + host + ":" + port + "/product.v1.ConversationService/" + method);
                req.Method = "POST";
                req.Proxy = null;
                req.Timeout = 3000;
                req.ReadWriteTimeout = 3000;
                req.ContentType = "application/json";
                req.Headers.Add("Connect-Protocol-Version", "1");
                req.Headers.Add("x-antigravity-csrf-token", csrf ?? "");
                req.Headers.Add("x-codeium-csrf-token", csrf ?? "");
                byte[] buf = Encoding.UTF8.GetBytes(jsonBody ?? "{}");
                req.ContentLength = buf.Length;
                using (var st = req.GetRequestStream()) st.Write(buf, 0, buf.Length);
                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    statusCode = (int)resp.StatusCode;
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        return sr.ReadToEnd();
                }
            }
            catch (WebException wex)
            {
                try
                {
                    var hr = wex.Response as HttpWebResponse;
                    if (hr != null) statusCode = (int)hr.StatusCode;
                }
                catch { }
                return "";
            }
            catch { return ""; }
        }

        private static bool IsPidAlive(int pid)
        {
            if (pid <= 0) return false;
            try
            {
                using (var p = Process.GetProcessById(pid))
                {
                    return !p.HasExited;
                }
            }
            catch { return false; }
        }

        private static bool ResolveLiveLsAuth(out string address, out string csrfToken, out string appDataDir)
        {
            address = "";
            csrfToken = "";
            string defaultAppData = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gemini", "antigravity");
            appDataDir = defaultAppData;
            var ser = new JavaScriptSerializer();

            // 0. 优先复用内存缓存端口
            if (!string.IsNullOrEmpty(_cachedAddr) && !string.IsNullOrEmpty(_cachedCsrf))
            {
                int sc;
                PostLsApi(_cachedAddr, _cachedCsrf, "ListConversations", "{\"pageSize\":1}", out sc);
                if (sc == 200)
                {
                    address = _cachedAddr;
                    csrfToken = _cachedCsrf;
                    appDataDir = string.IsNullOrEmpty(_cachedAppData) ? defaultAppData : _cachedAppData;
                    return true;
                }
            }

            // 1. 检查 ls-auth.json 缓存
            string lsAuthPath = System.IO.Path.Combine(EnvPaths.GetBridgeDir(), "ls-auth.json");
            Dictionary<string, object> cached = null;
            if (File.Exists(lsAuthPath))
            {
                try
                {
                    string raw = File.ReadAllText(lsAuthPath, Encoding.UTF8).TrimStart('\uFEFF');
                    cached = ser.Deserialize<Dictionary<string, object>>(raw);
                }
                catch { }
            }
            if (cached != null)
            {
                string cApp = cached.ContainsKey("appDataDir") ? Convert.ToString(cached["appDataDir"]) : "";
                if (!string.IsNullOrWhiteSpace(cApp)) appDataDir = cApp.Replace('/', System.IO.Path.DirectorySeparatorChar);
                string cAddr = cached.ContainsKey("address") ? Convert.ToString(cached["address"]) : "";
                string cCsrf = cached.ContainsKey("csrfToken") ? Convert.ToString(cached["csrfToken"]) : "";
                if (!string.IsNullOrWhiteSpace(cAddr) && !string.IsNullOrWhiteSpace(cCsrf))
                {
                    int sc;
                    PostLsApi(cAddr, cCsrf, "ListConversations", "{\"pageSize\":1}", out sc);
                    if (sc == 200)
                    {
                        _cachedAddr = cAddr;
                        _cachedCsrf = cCsrf;
                        _cachedAppData = appDataDir;
                        address = cAddr;
                        csrfToken = cCsrf;
                        return true;
                    }
                }
            }

            // 2. 自动发现 <appDataDir>\daemon\hub_*.json 中最新存活实例
            string daemonDir = System.IO.Path.Combine(appDataDir, "daemon");
            if (Directory.Exists(daemonDir))
            {
                try
                {
                    var files = new List<FileInfo>(new DirectoryInfo(daemonDir).GetFiles("hub_*.json"));
                    files.Sort((a, b) => b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));
                    int limit = Math.Min(8, files.Count);
                    for (int i = 0; i < limit; i++)
                    {
                        try
                        {
                            string raw = File.ReadAllText(files[i].FullName, Encoding.UTF8).TrimStart('\uFEFF');
                            var hub = ser.Deserialize<Dictionary<string, object>>(raw);
                            if (hub == null) continue;
                            int httpPort = hub.ContainsKey("httpPort") ? Convert.ToInt32(hub["httpPort"]) : 0;
                            string tok = hub.ContainsKey("csrfToken") ? Convert.ToString(hub["csrfToken"]) : "";
                            int pid = hub.ContainsKey("pid") ? Convert.ToInt32(hub["pid"]) : 0;
                            if (httpPort <= 0 || string.IsNullOrWhiteSpace(tok)) continue;
                            if (pid > 0 && !IsPidAlive(pid)) continue;
                            if (!CheckHealthz(httpPort)) continue;

                            string freshAddr = "127.0.0.1:" + httpPort;
                            int sc;
                            PostLsApi(freshAddr, tok, "ListConversations", "{\"pageSize\":1}", out sc);
                            if (sc != 200) continue;

                            _cachedAddr = freshAddr;
                            _cachedCsrf = tok;
                            _cachedAppData = appDataDir;
                            address = freshAddr;
                            csrfToken = tok;

                            try
                            {
                                string projId = (cached != null && cached.ContainsKey("projectId")) ? Convert.ToString(cached["projectId"]) : "outside-of-project";
                                string authJson = ser.Serialize(new
                                {
                                    address = freshAddr,
                                    csrfToken = tok,
                                    projectId = projId,
                                    appDataDir = appDataDir.Replace('\\', '/'),
                                    updatedAt = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds
                                });
                                File.WriteAllText(lsAuthPath, authJson, new UTF8Encoding(false));
                            }
                            catch { }
                            return true;
                        }
                        catch { }
                    }
                }
                catch { }
            }

            _cachedAddr = "";
            _cachedCsrf = "";
            return false;
        }

        private static string FormatShortModel(string rawModel)
        {
            string m = (rawModel ?? "").Trim();
            if (string.IsNullOrEmpty(m)) return "";
            string low = m.ToLowerInvariant();
            if (low.Contains("orchestrator-neon")) return "Orch·Neon";
            if (low.Contains("orchestrator")) return "Orch·Carbon";

            string name = m;
            if (low.Contains("helium")) name = "Helium";
            else if (low.Contains("hydrogen")) name = "Hydrogen";
            else if (low.Contains("neon")) name = "Neon";
            else if (low.Contains("carbon")) name = "Carbon";
            else if (low.Contains("sonnet")) name = "Sonnet 5.5";
            else if (low.Contains("opus")) name = "Opus 5.5";
            else if (low.Contains("2.5-flash")) name = "2.5-Flash";
            else if (name.Length > 18) name = name.Substring(0, 18);

            if (low.EndsWith("-xhigh") || low.Contains("xhigh")) return name + "·XHigh";
            if (low.EndsWith("-high") || low.Contains("(high)")) return name + "·High";
            if (low.EndsWith("-medium") || low.Contains("(medium)")) return name + "·Med";
            if (low.EndsWith("-low") || low.Contains("(low)")) return name + "·Low";
            return name;
        }

        private static bool IsModelUnavailableError(string err)
        {
            string low = (err ?? "").ToLowerInvariant();
            string[] kws = new[]
            {
                "unavailable", "capacity", "overloaded", "rate limit", "rate_limit",
                "quota", "exhausted", "resource_exhausted", "429", "503",
                "model not found", "not available", "too many requests", "try again later",
                "no capacity", "model is currently", "model_not_found"
            };
            for (int i = 0; i < kws.Length; i++)
            {
                if (low.Contains(kws[i])) return true;
            }
            return false;
        }

        private static string TrimOneLine(string s, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            string clean = s.Replace("\r", " ").Replace("\n", " ").Trim();
            while (clean.Contains("  ")) clean = clean.Replace("  ", " ");
            if (clean.Length > maxLen) return clean.Substring(0, maxLen - 1) + "…";
            return clean;
        }

        private static string ReadTailText(string filePath, int maxBytes)
        {
            try
            {
                if (!File.Exists(filePath)) return "";
                using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    long len = fs.Length;
                    if (len <= 0) return "";
                    long start = Math.Max(0, len - maxBytes);
                    fs.Seek(start, SeekOrigin.Begin);
                    int toRead = (int)(len - start);
                    byte[] buf = new byte[toRead];
                    int read = fs.Read(buf, 0, toRead);
                    string text = Encoding.UTF8.GetString(buf, 0, read);
                    if (start > 0)
                    {
                        int nl = text.IndexOf('\n');
                        if (nl >= 0 && nl + 1 < text.Length) text = text.Substring(nl + 1);
                    }
                    return text;
                }
            }
            catch { return ""; }
        }

        private static string FormatToolHint(string toolName, bool en)
        {
            string n = (toolName ?? "").Trim();
            if (string.IsNullOrEmpty(n)) return en ? "Thinking & generating response..." : "正在思考与生成回复...";
            string low = n.ToLowerInvariant();
            if (low.Contains("run_command")) return en ? "Running terminal command (run_command)..." : "正在执行终端命令 (run_command)...";
            if (low.Contains("edit_file")) return en ? "Editing source file (edit_file)..." : "正在修改代码文件 (edit_file)...";
            if (low.Contains("write_file")) return en ? "Writing file (write_file)..." : "正在写入文件 (write_file)...";
            if (low.Contains("read_file")) return en ? "Reading file (read_file)..." : "正在读取文档/源码 (read_file)...";
            if (low.Contains("subagent") || low.Contains("swarm")) return en ? "Coordinating subagent (" + n + ")..." : "正在调度子代理协同 (" + n + ")...";
            if (low.Contains("search")) return en ? "Searching (" + n + ")..." : "正在检索分析 (" + n + ")...";
            return en ? ("Running tool: " + n + "...") : ("正在调用工具: " + n + "...");
        }

        public static ProjectMonitorSnapshot FetchLiveSnapshot(string lang)
        {
            bool en = I18n.IsEn(lang);
            var snap = new ProjectMonitorSnapshot();
            string addr, csrf, appDataDir;
            if (!ResolveLiveLsAuth(out addr, out csrf, out appDataDir))
            {
                snap.Connected = false;
                snap.StatusMessage = en
                    ? "Antigravity client not detected. Open Antigravity to monitor live projects."
                    : "暂未检测到运行中的 Antigravity 客户端，打开任意项目窗口后将自动同步。";
                return snap;
            }

            int statusCode;
            string rawList = PostLsApi(addr, csrf, "ListConversations", "{\"pageSize\":25,\"includeArchived\":false}", out statusCode);
            if (statusCode != 200 || string.IsNullOrWhiteSpace(rawList))
            {
                snap.Connected = false;
                snap.StatusMessage = en
                    ? ("Failed to query conversations (HTTP " + statusCode + ").")
                    : ("查询项目对话列表失败 (HTTP " + statusCode + ")。");
                return snap;
            }

            snap.Connected = true;
            var ser = new JavaScriptSerializer();
            ser.MaxJsonLength = 8 * 1024 * 1024;
            var root = ser.Deserialize<Dictionary<string, object>>(rawList);
            var convObjs = (root != null && root.ContainsKey("conversations")) ? (root["conversations"] as object[]) : null;
            if (convObjs == null)
            {
                var listObj = (root != null && root.ContainsKey("conversations")) ? (root["conversations"] as System.Collections.ArrayList) : null;
                if (listObj != null) convObjs = listObj.ToArray();
            }
            if (convObjs == null) return snap;

            DateTime nowUtc = DateTime.UtcNow;
            string brainRoot = System.IO.Path.Combine(appDataDir, "brain");

            for (int i = 0; i < convObjs.Length; i++)
            {
                var c = convObjs[i] as Dictionary<string, object>;
                if (c == null) continue;
                string cid = c.ContainsKey("id") ? Convert.ToString(c["id"]) : "";
                if (string.IsNullOrWhiteSpace(cid)) continue;

                var meta = c.ContainsKey("metadata") ? (c["metadata"] as Dictionary<string, object>) : null;
                var anno = c.ContainsKey("annotations") ? (c["annotations"] as Dictionary<string, object>) : null;
                var st = c.ContainsKey("state") ? (c["state"] as Dictionary<string, object>) : null;

                // 排除桌宠自己的临时会话
                if (HasPetEphemeralTag(meta) || HasPetEphemeralTag(anno)) continue;
                if (anno != null && anno.ContainsKey("archived") && Convert.ToBoolean(anno["archived"])) continue;

                string runState = (st != null && st.ContainsKey("runState")) ? Convert.ToString(st["runState"]) : "RUN_STATE_IDLE";
                string updStr = (st != null && st.ContainsKey("updateTime")) ? Convert.ToString(st["updateTime"]) : "";
                DateTime updUtc = ParseIsoUtc(updStr);
                bool isRunning = string.Equals(runState, "RUN_STATE_RUNNING", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(runState, "RUN_STATE_CANCELLING", StringComparison.OrdinalIgnoreCase);

                // 只保留正在运行中的项目 + 过去 12 小时内活跃的项目（最多 14 条）
                if (!isRunning && updUtc > DateTime.MinValue && (nowUtc - updUtc).TotalHours > 12.0) continue;

                string title = (anno != null && anno.ContainsKey("title")) ? Convert.ToString(anno["title"]) : "";
                string summary = (st != null && st.ContainsKey("summary")) ? Convert.ToString(st["summary"]) : "";
                if (string.IsNullOrWhiteSpace(title)) title = !string.IsNullOrWhiteSpace(summary) ? TrimOneLine(summary, 42) : ("Session " + (cid.Length > 8 ? cid.Substring(0, 8) : cid));
                title = TrimOneLine(title, 48);

                // 轻量读取该会话 transcript.jsonl 尾部 28KB 提取最新模型、工具调用与 ERROR_MESSAGE
                string tfPath = System.IO.Path.Combine(brainRoot, cid, ".system_generated", "logs", "transcript.jsonl");
                DateTime tfMtimeUtc = DateTime.MinValue;
                try { if (File.Exists(tfPath)) tfMtimeUtc = File.GetLastWriteTimeUtc(tfPath); } catch { }

                string lastModel = "";
                int lastErrorStep = -1;
                string lastErrorMsg = "";
                DateTime lastErrorUtc = DateTime.MinValue;
                int lastPlannerStep = -1;
                string lastPlannerTool = "";
                string lastPlannerContent = "";
                DateTime lastPlannerUtc = DateTime.MinValue;
                int lastUserStep = -1;

                string tail = ReadTailText(tfPath, 28 * 1024);
                if (!string.IsNullOrEmpty(tail))
                {
                    string[] lines = tail.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    for (int li = lines.Length - 1; li >= 0; li--)
                    {
                        string ln = lines[li].Trim();
                        if (!ln.StartsWith("{")) continue;
                        try
                        {
                            var row = ser.Deserialize<Dictionary<string, object>>(ln);
                            if (row == null) continue;
                            string rowType = row.ContainsKey("type") ? Convert.ToString(row["type"]) : "";
                            int stepIdx = row.ContainsKey("step_index") ? Convert.ToInt32(row["step_index"]) : li;
                            DateTime rowUtc = row.ContainsKey("created_at") ? ParseIsoUtc(Convert.ToString(row["created_at"])) : DateTime.MinValue;

                            if (string.Equals(rowType, "ERROR_MESSAGE", StringComparison.OrdinalIgnoreCase))
                            {
                                if (lastErrorStep < 0)
                                {
                                    lastErrorStep = stepIdx;
                                    lastErrorUtc = rowUtc;
                                    string eTxt = row.ContainsKey("error") ? Convert.ToString(row["error"]) : "";
                                    if (string.IsNullOrWhiteSpace(eTxt) && row.ContainsKey("content")) eTxt = Convert.ToString(row["content"]);
                                    string eCode = row.ContainsKey("error_code") ? Convert.ToString(row["error_code"]) : "";
                                    if (!string.IsNullOrWhiteSpace(eCode) && !eTxt.Contains(eCode)) eTxt = "[" + eCode + "] " + eTxt;
                                    lastErrorMsg = TrimOneLine(eTxt, 160);
                                }
                            }
                            else if (string.Equals(rowType, "PLANNER_RESPONSE", StringComparison.OrdinalIgnoreCase))
                            {
                                if (string.IsNullOrEmpty(lastModel) && row.ContainsKey("model"))
                                {
                                    lastModel = FormatShortModel(Convert.ToString(row["model"]));
                                }
                                if (lastPlannerStep < 0)
                                {
                                    lastPlannerStep = stepIdx;
                                    lastPlannerUtc = rowUtc;
                                    if (row.ContainsKey("content"))
                                        lastPlannerContent = TrimOneLine(Convert.ToString(row["content"]), 110);
                                    if (row.ContainsKey("tool_calls"))
                                    {
                                        var tcs = row["tool_calls"] as System.Collections.ArrayList;
                                        if (tcs != null && tcs.Count > 0)
                                        {
                                            var lastTc = tcs[tcs.Count - 1] as Dictionary<string, object>;
                                            if (lastTc != null && lastTc.ContainsKey("name"))
                                                lastPlannerTool = Convert.ToString(lastTc["name"]);
                                        }
                                    }
                                }
                            }
                            else if (string.Equals(rowType, "USER_INPUT", StringComparison.OrdinalIgnoreCase))
                            {
                                if (lastUserStep < 0) lastUserStep = stepIdx;
                            }

                            if (!string.IsNullOrEmpty(lastModel) && lastPlannerStep >= 0 && lastUserStep >= 0 && lastErrorStep >= 0)
                                break;
                        }
                        catch { }
                    }
                }

                DateTime latestAct = updUtc;
                if (tfMtimeUtc > latestAct) latestAct = tfMtimeUtc;
                if (lastPlannerUtc > latestAct) latestAct = lastPlannerUtc;
                if (lastErrorUtc > latestAct) latestAct = lastErrorUtc;

                var item = new ProjectSessionItem
                {
                    ConvId = cid,
                    Title = title,
                    RunState = runState,
                    ModelBadge = lastModel,
                    LastUpdateUtc = updUtc > DateTime.MinValue ? updUtc : latestAct,
                    LatestActivityUtc = latestAct
                };

                bool hasActiveError = lastErrorStep >= 0
                    && lastErrorStep >= lastPlannerStep
                    && lastErrorStep >= lastUserStep
                    && !string.IsNullOrWhiteSpace(lastErrorMsg);

                if (hasActiveError)
                {
                    bool modelErr = IsModelUnavailableError(lastErrorMsg);
                    item.RawError = lastErrorMsg;
                    item.ErrorFingerprint = cid + "|" + lastErrorStep + "|" + (lastErrorMsg.Length > 60 ? lastErrorMsg.Substring(0, 60) : lastErrorMsg);
                    if (modelErr)
                    {
                        item.Priority = 0;
                        item.Severity = "error_model";
                        item.StatusLabel = en ? "🔴 Model Unavailable" : "🔴 模型不可用/受限";
                    }
                    else if (isRunning)
                    {
                        item.Priority = 1;
                        item.Severity = "error_retry";
                        item.StatusLabel = en ? "🟠 Retrying / Error" : "🟠 报错重试中";
                    }
                    else
                    {
                        item.Priority = 1;
                        item.Severity = "error_api";
                        item.StatusLabel = en ? "🔴 Error Stopped" : "🔴 异常中断";
                    }
                    item.Detail = "⚠️ " + lastErrorMsg;
                    snap.ErrorCount++;
                    if (isRunning) snap.RunningCount++;
                }
                else if (isRunning)
                {
                    snap.RunningCount++;
                    double quietMin = latestAct > DateTime.MinValue ? (nowUtc - latestAct).TotalMinutes : 0.0;
                    if (quietMin >= 3.0)
                    {
                        item.Priority = 2;
                        item.Severity = "stalled";
                        item.StatusLabel = en ? "🟡 Quiet / Stalled" : "🟡 静默/疑似卡住";
                        int qm = (int)Math.Floor(quietMin);
                        item.Detail = en
                            ? ("No log updates for " + qm + "m · Last: " + FormatToolHint(lastPlannerTool, true))
                            : ("已静默 " + qm + " 分钟无日志更新 · 最近: " + FormatToolHint(lastPlannerTool, false));
                        snap.StalledCount++;
                    }
                    else
                    {
                        item.Priority = 3;
                        item.Severity = "running";
                        item.StatusLabel = en ? "🟢 Running" : "🟢 运行中";
                        item.Detail = !string.IsNullOrEmpty(lastPlannerTool)
                            ? FormatToolHint(lastPlannerTool, en)
                            : (!string.IsNullOrEmpty(lastPlannerContent) ? lastPlannerContent : (en ? "Thinking & executing steps..." : "正在思考并推进任务步骤..."));
                    }
                }
                else
                {
                    item.Priority = 4;
                    item.Severity = "idle";
                    item.StatusLabel = en ? "✅ Idle / Ready" : "✅ 已完成 / 待命";
                    item.Detail = !string.IsNullOrEmpty(lastPlannerContent)
                        ? lastPlannerContent
                        : (en ? "Turn completed cleanly." : "本轮任务已完成，等待新指令。");
                }

                snap.Items.Add(item);
            }

            snap.Items.Sort((a, b) =>
            {
                int cmp = a.Priority.CompareTo(b.Priority);
                if (cmp != 0) return cmp;
                return b.LastUpdateUtc.CompareTo(a.LastUpdateUtc);
            });
            if (snap.Items.Count > 14) snap.Items.RemoveRange(14, snap.Items.Count - 14);
            return snap;
        }

        private static bool HasPetEphemeralTag(Dictionary<string, object> dict)
        {
            if (dict == null || !dict.ContainsKey("tags")) return false;
            var arr = dict["tags"] as System.Collections.ArrayList;
            if (arr != null)
            {
                for (int i = 0; i < arr.Count; i++)
                {
                    string t = Convert.ToString(arr[i]);
                    if (string.Equals(t, "antigravity-pet-ephemeral", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(t, "aibai-pet-ephemeral", StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            return false;
        }

        public static string ReadLatestFullReport(string convId, bool preferError, out string reportKind)
        {
            reportKind = "empty";
            if (string.IsNullOrWhiteSpace(convId)) return "";
            string appDataDir = !string.IsNullOrWhiteSpace(_cachedAppData)
                ? _cachedAppData
                : System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gemini", "antigravity");
            string logDir = System.IO.Path.Combine(appDataDir, "brain", convId, ".system_generated", "logs");
            string[] candidates = new[]
            {
                System.IO.Path.Combine(logDir, "transcript_full.jsonl"),
                System.IO.Path.Combine(logDir, "transcript.jsonl")
            };

            var ser = new JavaScriptSerializer();
            ser.MaxJsonLength = 16 * 1024 * 1024;
            string fallbackError = "";
            string fallbackReport = "";

            for (int ci = 0; ci < candidates.Length; ci++)
            {
                string fpath = candidates[ci];
                if (!File.Exists(fpath)) continue;
                string tail = ReadTailText(fpath, 512 * 1024);
                if (string.IsNullOrEmpty(tail)) continue;
                string[] lines = tail.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                for (int li = lines.Length - 1; li >= 0; li--)
                {
                    string ln = lines[li].Trim();
                    if (!ln.StartsWith("{")) continue;
                    try
                    {
                        var row = ser.Deserialize<Dictionary<string, object>>(ln);
                        if (row == null) continue;
                        string rowType = row.ContainsKey("type") ? Convert.ToString(row["type"]) : "";
                        string rowSource = row.ContainsKey("source") ? Convert.ToString(row["source"]) : "";

                        if (string.Equals(rowType, "ERROR_MESSAGE", StringComparison.OrdinalIgnoreCase))
                        {
                            string eTxt = row.ContainsKey("error") ? Convert.ToString(row["error"]) : "";
                            if (string.IsNullOrWhiteSpace(eTxt) && row.ContainsKey("content")) eTxt = Convert.ToString(row["content"]);
                            string eCode = row.ContainsKey("error_code") ? Convert.ToString(row["error_code"]) : "";
                            string ts = row.ContainsKey("created_at") ? Convert.ToString(row["created_at"]) : "";
                            if (!string.IsNullOrWhiteSpace(eTxt))
                            {
                                string fullErr = (!string.IsNullOrWhiteSpace(eCode) && !eTxt.Contains(eCode) ? ("[" + eCode + "] ") : "") + eTxt.Trim();
                                if (!string.IsNullOrWhiteSpace(ts)) fullErr = "[" + ts + "]\r\n" + fullErr;
                                if (preferError)
                                {
                                    reportKind = "error";
                                    return fullErr;
                                }
                                if (string.IsNullOrEmpty(fallbackError)) fallbackError = fullErr;
                            }
                        }
                        else if (string.Equals(rowSource, "MODEL", StringComparison.OrdinalIgnoreCase)
                            && string.Equals(rowType, "PLANNER_RESPONSE", StringComparison.OrdinalIgnoreCase)
                            && row.ContainsKey("content"))
                        {
                            string content = (Convert.ToString(row["content"]) ?? "").Trim();
                            if (!string.IsNullOrEmpty(content))
                            {
                                if (!preferError)
                                {
                                    reportKind = "report";
                                    return content;
                                }
                                if (string.IsNullOrEmpty(fallbackReport)) fallbackReport = content;
                            }
                        }
                    }
                    catch { }
                }
            }

            if (!string.IsNullOrEmpty(fallbackReport))
            {
                reportKind = "report";
                return fallbackReport;
            }
            if (!string.IsNullOrEmpty(fallbackError))
            {
                reportKind = "error";
                return fallbackError;
            }
            return "";
        }

        public static string FormatRelativeTime(DateTime utc, bool en)
        {
            if (utc <= DateTime.MinValue) return "";
            double sec = Math.Max(0, (DateTime.UtcNow - utc).TotalSeconds);
            if (sec < 45) return en ? "just now" : "刚刚";
            if (sec < 3600)
            {
                int m = (int)Math.Floor(sec / 60.0);
                return en ? (m + "m ago") : (m + "分钟前");
            }
            int h = (int)Math.Floor(sec / 3600.0);
            return en ? (h + "h ago") : (h + "小时前");
        }
    }

    // =========================================================================
    // 多项目实时进程监控屏（悬浮状态大屏：高亮模型不可用/报错、支持拖拽固定或自动吸附桌宠旁）
    // =========================================================================
    internal class ProjectMonitorWindow : Window
    {
        private readonly MainPetWindow _owner;
        private Border _outerBorder;
        private DockPanel _headerDock;
        private TextBlock _titleText;
        private TextBlock _summaryPill;
        private Border _divider;
        private ScrollViewer _scrollViewer;
        private StackPanel _cardsPanel;
        private TextBlock _footerTime;
        private CheckBox _alertErrChk;
        private CheckBox _autoMultiChk;
        private TextBlock _autoHideLabel;
        private ComboBox _autoHideBox;
        private Button _restoreBtn;
        private Button _clearIdleBtn;
        private Button _dockBtn;
        private Button _refreshBtn;
        private Button _closeBtn;
        private int _currentAutoHideMin = 5;
        private bool _isClosing = false;
        private bool _isUserPinned = false;
        private bool _isAgyTheme = true;
        private string _lang = "zh";
        private ProjectMonitorSnapshot _lastSnapshot;
        private bool _updatingPrefs = false;

        public ProjectMonitorWindow(MainPetWindow owner)
        {
            _owner = owner;
            Title = "Live Project Monitor";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = System.Windows.Media.Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Height;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Width = 420;

            BuildUi();

            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape)
                {
                    if (_owner != null) _owner.OnMonitorManuallyDismissed();
                    Hide();
                }
            };
            Closing += (s, e) => { _isClosing = true; };
        }

        public bool IsDisposedWindow { get { return _isClosing; } }
        public bool IsUserPinned { get { return _isUserPinned; } set { _isUserPinned = value; } }

        private Button MakeHeaderBtn(string content, RoutedEventHandler onClick)
        {
            var btn = new Button
            {
                Content = content,
                FontSize = 11.5,
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(4, 0, 0, 0),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            btn.Click += onClick;
            return btn;
        }

        private void BuildUi()
        {
            _outerBorder = new Border
            {
                CornerRadius = new CornerRadius(12),
                BorderThickness = new Thickness(2.0),
                Padding = new Thickness(13, 10, 13, 10),
                Margin = new Thickness(8)
            };

            var root = new StackPanel();

            // 可拖拽标题栏
            _headerDock = new DockPanel
            {
                LastChildFill = true,
                Margin = new Thickness(0, 0, 0, 6),
                Background = System.Windows.Media.Brushes.Transparent,
                Cursor = Cursors.SizeAll
            };
            _headerDock.MouseLeftButtonDown += (s, e) =>
            {
                if (e.LeftButton == MouseButtonState.Pressed)
                {
                    try
                    {
                        _isUserPinned = true;
                        DragMove();
                    }
                    catch { }
                }
            };

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Top };
            _clearIdleBtn = MakeHeaderBtn("🧹", (s, e) =>
            {
                if (_owner != null) _owner.ClearAllCompletedMonitorItems();
            });
            _dockBtn = MakeHeaderBtn("🧲", (s, e) =>
            {
                _isUserPinned = false;
                if (_owner != null) _owner.RepositionMonitorWindow();
            });
            _refreshBtn = MakeHeaderBtn("🔄", (s, e) =>
            {
                if (_owner != null) _owner.TriggerMonitorRefreshNow();
            });
            _closeBtn = MakeHeaderBtn("✕", (s, e) =>
            {
                if (_owner != null) _owner.OnMonitorManuallyDismissed();
                Hide();
            });
            btnPanel.Children.Add(_clearIdleBtn);
            btnPanel.Children.Add(_dockBtn);
            btnPanel.Children.Add(_refreshBtn);
            btnPanel.Children.Add(_closeBtn);
            DockPanel.SetDock(btnPanel, Dock.Right);
            _headerDock.Children.Add(btnPanel);

            var titleStack = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
            _titleText = new TextBlock
            {
                Text = "📡 多项目实时进程屏",
                FontSize = 13.0,
                FontWeight = FontWeights.Bold
            };
            _summaryPill = new TextBlock
            {
                Text = "正在同步...",
                FontSize = 11.0,
                Margin = new Thickness(0, 2, 0, 0)
            };
            titleStack.Children.Add(_titleText);
            titleStack.Children.Add(_summaryPill);
            _headerDock.Children.Add(titleStack);
            root.Children.Add(_headerDock);

            _divider = new Border { Height = 1, Margin = new Thickness(0, 0, 0, 8) };
            root.Children.Add(_divider);

            _cardsPanel = new StackPanel();
            _scrollViewer = new ScrollViewer
            {
                Content = _cardsPanel,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                MaxHeight = 420
            };
            root.Children.Add(_scrollViewer);

            // 底部控制栏（勾选开关 + 已完成自动清理定时 + 恢复按钮 + 同步时间戳）
            var footerPanel = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
            var chkRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            _alertErrChk = new CheckBox { FontSize = 10.5, Margin = new Thickness(0, 0, 12, 0), VerticalContentAlignment = VerticalAlignment.Center };
            _autoMultiChk = new CheckBox { FontSize = 10.5, VerticalContentAlignment = VerticalAlignment.Center };
            RoutedEventHandler prefChanged = (s, e) =>
            {
                if (_updatingPrefs || _owner == null) return;
                _owner.UpdateMonitorPrefs(_alertErrChk.IsChecked == true, _autoMultiChk.IsChecked == true, GetSelectedAutoHideMin());
            };
            _alertErrChk.Checked += prefChanged;
            _alertErrChk.Unchecked += prefChanged;
            _autoMultiChk.Checked += prefChanged;
            _autoMultiChk.Unchecked += prefChanged;
            chkRow.Children.Add(_alertErrChk);
            chkRow.Children.Add(_autoMultiChk);
            footerPanel.Children.Add(chkRow);

            var cleanRow = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            _autoHideLabel = new TextBlock { FontSize = 10.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) };
            _autoHideBox = new ComboBox { Width = 108, FontSize = 10.5, Padding = new Thickness(4, 1, 4, 1), VerticalAlignment = VerticalAlignment.Center };
            _autoHideBox.SelectionChanged += (s, e) =>
            {
                if (_updatingPrefs || _owner == null) return;
                _currentAutoHideMin = GetSelectedAutoHideMin();
                _owner.UpdateMonitorPrefs(_alertErrChk.IsChecked == true, _autoMultiChk.IsChecked == true, _currentAutoHideMin);
            };
            _restoreBtn = MakeHeaderBtn("👁️", (s, e) =>
            {
                if (_owner != null) _owner.RestoreHiddenMonitorItems();
            });
            _restoreBtn.FontSize = 10.0;
            _restoreBtn.Padding = new Thickness(6, 1, 6, 1);
            _restoreBtn.Margin = new Thickness(6, 0, 0, 0);
            _restoreBtn.Visibility = Visibility.Collapsed;
            cleanRow.Children.Add(_autoHideLabel);
            cleanRow.Children.Add(_autoHideBox);
            cleanRow.Children.Add(_restoreBtn);
            footerPanel.Children.Add(cleanRow);

            _footerTime = new TextBlock { FontSize = 10.0, Opacity = 0.78 };
            footerPanel.Children.Add(_footerTime);
            root.Children.Add(footerPanel);

            _outerBorder.Child = root;
            Content = _outerBorder;
        }

        private int GetSelectedAutoHideMin()
        {
            if (_autoHideBox != null)
            {
                var item = _autoHideBox.SelectedItem as ComboBoxItem;
                int v;
                if (item != null && int.TryParse(Convert.ToString(item.Tag), out v)) return v;
            }
            return _currentAutoHideMin;
        }

        private void PopulateAutoHideBox(bool en, int selectedMin)
        {
            if (_autoHideBox == null) return;
            _updatingPrefs = true;
            try
            {
                _autoHideBox.Items.Clear();
                _autoHideBox.Items.Add(new ComboBoxItem { Content = en ? "Manual only" : "手动清理", Tag = "0" });
                _autoHideBox.Items.Add(new ComboBoxItem { Content = en ? "After 1 min" : "1 分钟后", Tag = "1" });
                _autoHideBox.Items.Add(new ComboBoxItem { Content = en ? "After 2 min" : "2 分钟后", Tag = "2" });
                _autoHideBox.Items.Add(new ComboBoxItem { Content = en ? "After 5 min" : "5 分钟后", Tag = "5" });
                _autoHideBox.Items.Add(new ComboBoxItem { Content = en ? "After 15 min" : "15 分钟后", Tag = "15" });
                _autoHideBox.Items.Add(new ComboBoxItem { Content = en ? "After 1 hour" : "1 小时后", Tag = "60" });

                string target = Convert.ToString(selectedMin);
                bool matched = false;
                foreach (ComboBoxItem ci in _autoHideBox.Items)
                {
                    if (string.Equals(Convert.ToString(ci.Tag), target, StringComparison.Ordinal))
                    {
                        _autoHideBox.SelectedItem = ci;
                        matched = true;
                        break;
                    }
                }
                if (!matched && _autoHideBox.Items.Count > 3) _autoHideBox.SelectedIndex = 3;
            }
            finally { _updatingPrefs = false; }
        }

        public void SyncPrefs(bool alertOnError, bool autoMulti, int autoHideIdleMin)
        {
            _currentAutoHideMin = autoHideIdleMin;
            _updatingPrefs = true;
            try
            {
                if (_alertErrChk != null) _alertErrChk.IsChecked = alertOnError;
                if (_autoMultiChk != null) _autoMultiChk.IsChecked = autoMulti;
            }
            finally { _updatingPrefs = false; }
            PopulateAutoHideBox(I18n.IsEn(_lang), autoHideIdleMin);
        }

        public void ApplyTheme(bool agy, string lang)
        {
            _isAgyTheme = agy;
            _lang = lang;
            bool en = I18n.IsEn(lang);
            var font = agy ? AuroraTheme.AgyFont : AuroraTheme.TeaFont;
            this.FontFamily = font;

            bool hasErrors = _lastSnapshot != null && _lastSnapshot.ErrorCount > 0;

            _outerBorder.Background = agy
                ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 1, 1,
                    AuroraTheme.Stop(0.0, 250, 255, 255, 255),
                    AuroraTheme.Stop(0.55, 250, 242, 247, 255),
                    AuroraTheme.Stop(1.0, 250, 243, 238, 255))
                : new SolidColorBrush(System.Windows.Media.Color.FromArgb(248, 42, 31, 24));
            _outerBorder.BorderBrush = hasErrors
                ? (System.Windows.Media.Brush)new SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 68, 68))
                : (agy
                    ? AuroraTheme.PrismBorderBrush()
                    : new SolidColorBrush(System.Windows.Media.Color.FromRgb(218, 188, 154)));
            _outerBorder.BorderThickness = new Thickness(hasErrors ? 2.4 : (agy ? 2.0 : 1.8));
            _outerBorder.Effect = agy ? AuroraTheme.CardShadow(12, 3, 0.22) : null;

            _titleText.Text = en ? "📡 Multi-Project Live Monitor" : "📡 多项目实时进程屏";
            _titleText.Foreground = new SolidColorBrush(hasErrors
                ? (agy ? System.Windows.Media.Color.FromRgb(220, 38, 38) : System.Windows.Media.Color.FromRgb(252, 165, 165))
                : (agy ? System.Windows.Media.Color.FromRgb(37, 99, 235) : System.Windows.Media.Color.FromRgb(253, 224, 71)));
            _titleText.FontFamily = font;

            _summaryPill.Foreground = new SolidColorBrush(agy
                ? System.Windows.Media.Color.FromRgb(71, 85, 105)
                : System.Windows.Media.Color.FromRgb(218, 188, 154));
            _summaryPill.FontFamily = font;

            _divider.Background = new SolidColorBrush(agy
                ? System.Windows.Media.Color.FromArgb(140, 148, 163, 184)
                : System.Windows.Media.Color.FromArgb(120, 218, 188, 154));

            var subFg = new SolidColorBrush(agy
                ? System.Windows.Media.Color.FromRgb(71, 85, 105)
                : System.Windows.Media.Color.FromRgb(218, 188, 154));
            _alertErrChk.Content = en ? "🚨 Auto-alert on errors" : "🚨 模型异常自动弹窗";
            _alertErrChk.Foreground = subFg;
            _alertErrChk.FontFamily = font;
            _autoMultiChk.Content = en ? "📡 Auto-open on 2+ running" : "📡 多项目运行自动展开";
            _autoMultiChk.Foreground = subFg;
            _autoMultiChk.FontFamily = font;
            if (_autoHideLabel != null)
            {
                _autoHideLabel.Text = en ? "Auto-clear done:" : "已完成自动移除:";
                _autoHideLabel.Foreground = subFg;
                _autoHideLabel.FontFamily = font;
            }
            if (_autoHideBox != null)
            {
                _autoHideBox.FontFamily = font;
                PopulateAutoHideBox(en, _currentAutoHideMin);
            }
            _footerTime.Foreground = subFg;
            _footerTime.FontFamily = font;

            System.Windows.Media.Brush btnBg = agy
                ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 0, 1,
                    AuroraTheme.Stop(0.0, 255, 255, 255),
                    AuroraTheme.Stop(1.0, 235, 242, 254))
                : new SolidColorBrush(System.Windows.Media.Color.FromRgb(68, 49, 37));
            var btnFg = new SolidColorBrush(agy
                ? System.Windows.Media.Color.FromRgb(30, 41, 59)
                : System.Windows.Media.Color.FromRgb(243, 226, 204));
            var btnBd = new SolidColorBrush(agy
                ? System.Windows.Media.Color.FromRgb(191, 210, 244)
                : System.Windows.Media.Color.FromRgb(140, 104, 73));
            foreach (var btn in new Button[] { _clearIdleBtn, _dockBtn, _refreshBtn, _closeBtn, _restoreBtn })
            {
                if (btn == null) continue;
                btn.Background = btnBg;
                btn.Foreground = btnFg;
                btn.BorderBrush = btnBd;
                btn.FontFamily = font;
            }
            if (_clearIdleBtn != null) _clearIdleBtn.ToolTip = en ? "Clear all Idle/Completed cards (keeps original chats)" : "一键清空所有「已完成/待命」记录（不会删除原对话）";
            if (_restoreBtn != null) _restoreBtn.ToolTip = en ? "Temporarily show hidden/completed items" : "恢复显示所有近 12 小时已完成记录";
            _dockBtn.ToolTip = en ? "Snap back beside pet" : "重新吸附到桌宠旁";
            _refreshBtn.ToolTip = en ? "Refresh live projects now" : "立即刷新所有项目进程";
            _closeBtn.ToolTip = en ? "Hide monitor (Esc)" : "隐藏进程屏 (Esc)";

            if (_lastSnapshot != null) RenderSnapshot(_lastSnapshot);
        }

        public void RenderSnapshot(ProjectMonitorSnapshot snap)
        {
            _lastSnapshot = snap;
            bool en = I18n.IsEn(_lang);
            bool agy = _isAgyTheme;
            var font = agy ? AuroraTheme.AgyFont : AuroraTheme.TeaFont;

            bool hasErrors = snap != null && snap.ErrorCount > 0;
            _outerBorder.BorderBrush = hasErrors
                ? (System.Windows.Media.Brush)new SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 68, 68))
                : (agy
                    ? AuroraTheme.PrismBorderBrush()
                    : new SolidColorBrush(System.Windows.Media.Color.FromRgb(218, 188, 154)));
            _outerBorder.BorderThickness = new Thickness(hasErrors ? 2.4 : (agy ? 2.0 : 1.8));
            _titleText.Foreground = new SolidColorBrush(hasErrors
                ? (agy ? System.Windows.Media.Color.FromRgb(220, 38, 38) : System.Windows.Media.Color.FromRgb(252, 165, 165))
                : (agy ? System.Windows.Media.Color.FromRgb(37, 99, 235) : System.Windows.Media.Color.FromRgb(253, 224, 71)));

            _cardsPanel.Children.Clear();

            if (snap == null || !snap.Connected)
            {
                _summaryPill.Text = en ? "⚪ Disconnected" : "⚪ 未检测到 Antigravity 服务";
                var emptyCard = MakeStatusNoteCard(
                    snap != null && !string.IsNullOrWhiteSpace(snap.StatusMessage)
                        ? snap.StatusMessage
                        : (en ? "Waiting for Antigravity client..." : "正在等待连接本地 Antigravity 服务..."),
                    agy, font);
                _cardsPanel.Children.Add(emptyCard);
                _footerTime.Text = en ? "Retries automatically every 5s · Drag header to move" : "每 5 秒自动重连 · 拖动顶部栏可自由移动位置";
                return;
            }

            if (snap.ErrorCount > 0)
            {
                _summaryPill.Text = en
                    ? string.Format("🔴 {0} Alert(s) · 🟢 {1} Running · {2} Total", snap.ErrorCount, snap.RunningCount, snap.Items.Count)
                    : string.Format("🔴 {0} 个异常告警 · 🟢 {1} 运行中 · 共 {2} 个项目", snap.ErrorCount, snap.RunningCount, snap.Items.Count);
            }
            else if (snap.StalledCount > 0)
            {
                _summaryPill.Text = en
                    ? string.Format("🟢 {0} Running · 🟡 {1} Quiet · {2} Total", snap.RunningCount, snap.StalledCount, snap.Items.Count)
                    : string.Format("🟢 {0} 运行中 · 🟡 {1} 静默 · 共 {2} 个项目", snap.RunningCount, snap.StalledCount, snap.Items.Count);
            }
            else
            {
                _summaryPill.Text = en
                    ? string.Format("🟢 {0} Running · ✅ All Healthy · {1} Recent", snap.RunningCount, snap.Items.Count)
                    : string.Format("🟢 {0} 个项目运行中 · ✅ 全部正常 · 近12h共 {1} 个", snap.RunningCount, snap.Items.Count);
            }

            if (snap.Items.Count == 0)
            {
                string emptyMsg = snap.HiddenIdleCount > 0
                    ? (en
                        ? ("All clear! " + snap.HiddenIdleCount + " completed item(s) cleared/hidden (original chats untouched).")
                        : ("当前无运行中或异常项目（已自动收起 " + snap.HiddenIdleCount + " 条已完成记录，原对话完好保留）。"))
                    : (en ? "No active or recent project conversations in the last 12 hours." : "最近 12 小时内暂无活跃或正在运行的项目对话。");
                _cardsPanel.Children.Add(MakeStatusNoteCard(emptyMsg, agy, font));
            }
            else
            {
                for (int i = 0; i < snap.Items.Count; i++)
                {
                    _cardsPanel.Children.Add(BuildProjectCard(snap.Items[i], agy, en, font));
                }
            }

            if (_restoreBtn != null)
            {
                if (snap.HiddenIdleCount > 0)
                {
                    _restoreBtn.Content = en ? ("👁️ Show (" + snap.HiddenIdleCount + ")") : ("👁️ 恢复(" + snap.HiddenIdleCount + ")");
                    _restoreBtn.Visibility = Visibility.Visible;
                }
                else
                {
                    _restoreBtn.Visibility = Visibility.Collapsed;
                }
            }

            string localTime = snap.FetchedAtUtc.ToLocalTime().ToString("HH:mm:ss");
            _footerTime.Text = en
                ? ("Synced " + localTime + " · 5s refresh · Drag header · Click card to copy full Antigravity report")
                : ("同步于 " + localTime + " · 5秒刷新 · 拖顶栏移动 · 点卡片复制完整 Antigravity 报告");
        }

        private static Border MakeStatusNoteCard(string msg, bool agy, System.Windows.Media.FontFamily font)
        {
            return new Border
            {
                Background = new SolidColorBrush(agy
                    ? System.Windows.Media.Color.FromArgb(190, 241, 245, 253)
                    : System.Windows.Media.Color.FromArgb(190, 58, 42, 32)),
                BorderBrush = new SolidColorBrush(agy
                    ? System.Windows.Media.Color.FromRgb(203, 213, 225)
                    : System.Windows.Media.Color.FromRgb(120, 88, 62)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 10, 10, 10),
                Child = new TextBlock
                {
                    Text = msg,
                    FontFamily = font,
                    FontSize = 11.5,
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = new SolidColorBrush(agy
                        ? System.Windows.Media.Color.FromRgb(71, 85, 105)
                        : System.Windows.Media.Color.FromRgb(218, 188, 154))
                }
            };
        }

        private Border BuildProjectCard(ProjectSessionItem item, bool agy, bool en, System.Windows.Media.FontFamily font)
        {
            bool isErr = item.Severity == "error_model" || item.Severity == "error_api";
            bool isWarn = item.Severity == "error_retry" || item.Severity == "stalled";
            bool isRun = item.Severity == "running";

            System.Windows.Media.Color bgCol;
            System.Windows.Media.Color bdCol;
            System.Windows.Media.Color badgeFg;
            if (isErr)
            {
                bgCol = agy ? System.Windows.Media.Color.FromArgb(245, 254, 242, 242) : System.Windows.Media.Color.FromArgb(235, 86, 26, 26);
                bdCol = agy ? System.Windows.Media.Color.FromRgb(248, 113, 113) : System.Windows.Media.Color.FromRgb(239, 68, 68);
                badgeFg = agy ? System.Windows.Media.Color.FromRgb(185, 28, 28) : System.Windows.Media.Color.FromRgb(254, 202, 202);
            }
            else if (isWarn)
            {
                bgCol = agy ? System.Windows.Media.Color.FromArgb(240, 255, 251, 235) : System.Windows.Media.Color.FromArgb(225, 82, 54, 22);
                bdCol = agy ? System.Windows.Media.Color.FromRgb(251, 191, 36) : System.Windows.Media.Color.FromRgb(217, 119, 6);
                badgeFg = agy ? System.Windows.Media.Color.FromRgb(180, 83, 9) : System.Windows.Media.Color.FromRgb(253, 230, 138);
            }
            else if (isRun)
            {
                bgCol = agy ? System.Windows.Media.Color.FromArgb(235, 240, 253, 244) : System.Windows.Media.Color.FromArgb(215, 34, 58, 42);
                bdCol = agy ? System.Windows.Media.Color.FromRgb(134, 239, 172) : System.Windows.Media.Color.FromRgb(52, 211, 153);
                badgeFg = agy ? System.Windows.Media.Color.FromRgb(21, 128, 61) : System.Windows.Media.Color.FromRgb(110, 231, 183);
            }
            else
            {
                bgCol = agy ? System.Windows.Media.Color.FromArgb(215, 248, 250, 252) : System.Windows.Media.Color.FromArgb(195, 56, 41, 32);
                bdCol = agy ? System.Windows.Media.Color.FromRgb(203, 213, 225) : System.Windows.Media.Color.FromRgb(115, 86, 62);
                badgeFg = agy ? System.Windows.Media.Color.FromRgb(71, 85, 105) : System.Windows.Media.Color.FromRgb(218, 188, 154);
            }

            var card = new Border
            {
                Background = new SolidColorBrush(bgCol),
                BorderBrush = new SolidColorBrush(bdCol),
                BorderThickness = new Thickness(isErr ? 1.6 : 1.0),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(9, 7, 9, 7),
                Margin = new Thickness(0, 0, 0, 6),
                Cursor = Cursors.Hand,
                ToolTip = (isErr || item.Severity == "error_retry")
                    ? (en ? "Click to copy full Antigravity error details" : "点击复制该对话完整报错信息")
                    : (en ? "Click to copy latest full Antigravity reply/report" : "点击复制该对话最新完整 Antigravity 回复报告")
            };

            var stack = new StackPanel();
            var topRow = new DockPanel { LastChildFill = true };

            bool canDismiss = item.Severity == "idle" || item.Severity == "error_model" || item.Severity == "error_api";
            if (canDismiss)
            {
                var dismissBtn = new Button
                {
                    Content = "✕",
                    FontFamily = font,
                    FontSize = 9.5,
                    Padding = new Thickness(4, 0, 4, 0),
                    Margin = new Thickness(6, 0, 0, 0),
                    Background = System.Windows.Media.Brushes.Transparent,
                    BorderThickness = new Thickness(0),
                    Foreground = new SolidColorBrush(agy
                        ? System.Windows.Media.Color.FromRgb(100, 116, 139)
                        : System.Windows.Media.Color.FromRgb(205, 178, 148)),
                    Cursor = Cursors.Hand,
                    VerticalAlignment = VerticalAlignment.Center,
                    ToolTip = item.Severity == "idle"
                        ? (en ? "Dismiss from monitor (keeps original conversation)" : "从监控屏移除此已完成项（不会删除原对话）")
                        : (en ? "Acknowledge & dismiss this error (re-alerts on new error)" : "确认并忽略此条旧报错（有新报错会再次提醒）")
                };
                dismissBtn.MouseLeftButtonUp += (s, ev) => { ev.Handled = true; };
                dismissBtn.Click += (s, ev) => { ev.Handled = true; if (_owner != null) _owner.DismissMonitorItem(item); };
                DockPanel.SetDock(dismissBtn, Dock.Right);
                topRow.Children.Add(dismissBtn);
            }

            string metaRight = "";
            if (!string.IsNullOrEmpty(item.ModelBadge)) metaRight += item.ModelBadge;
            string ago = AntigravityMonitorService.FormatRelativeTime(item.LastUpdateUtc, en);
            if (!string.IsNullOrEmpty(ago)) metaRight += (string.IsNullOrEmpty(metaRight) ? "" : " · ") + ago;

            var rightTxt = new TextBlock
            {
                Text = metaRight,
                FontFamily = font,
                FontSize = 10.0,
                Foreground = new SolidColorBrush(agy
                    ? System.Windows.Media.Color.FromRgb(100, 116, 139)
                    : System.Windows.Media.Color.FromRgb(205, 178, 148)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 0, 0)
            };
            DockPanel.SetDock(rightTxt, Dock.Right);
            topRow.Children.Add(rightTxt);

            var statusTxt = new TextBlock
            {
                Text = item.StatusLabel,
                FontFamily = font,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(badgeFg),
                VerticalAlignment = VerticalAlignment.Center
            };
            topRow.Children.Add(statusTxt);
            stack.Children.Add(topRow);

            var titleTxt = new TextBlock
            {
                Text = item.Title,
                FontFamily = font,
                FontSize = 12.0,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 2),
                Foreground = new SolidColorBrush(agy
                    ? System.Windows.Media.Color.FromRgb(15, 23, 42)
                    : System.Windows.Media.Color.FromRgb(255, 247, 237))
            };
            stack.Children.Add(titleTxt);

            var detailTxt = new TextBlock
            {
                Text = item.Detail ?? "",
                FontFamily = font,
                FontSize = 11.0,
                TextWrapping = TextWrapping.Wrap,
                Foreground = new SolidColorBrush(isErr
                    ? (agy ? System.Windows.Media.Color.FromRgb(185, 28, 28) : System.Windows.Media.Color.FromRgb(254, 202, 202))
                    : (agy ? System.Windows.Media.Color.FromRgb(51, 65, 85) : System.Windows.Media.Color.FromRgb(235, 214, 190)))
            };
            stack.Children.Add(detailTxt);

            card.Child = stack;
            card.MouseLeftButtonUp += (s, e) =>
            {
                if (e.Handled) return;
                try
                {
                    string reportKind;
                    bool wantErr = isErr || item.Severity == "error_retry";
                    string fullReport = AntigravityMonitorService.ReadLatestFullReport(item.ConvId, wantErr, out reportKind);
                    if (!string.IsNullOrWhiteSpace(fullReport))
                    {
                        System.Windows.Clipboard.SetText(fullReport);
                        if (_footerTime != null)
                        {
                            if (reportKind == "error")
                                _footerTime.Text = en
                                    ? string.Format("✓ Copied full error ({0} chars): {1}", fullReport.Length, item.Title)
                                    : string.Format("✓ 已复制完整报错 ({0} 字)：{1}", fullReport.Length, item.Title);
                            else
                                _footerTime.Text = en
                                    ? string.Format("✓ Copied full Antigravity report ({0} chars): {1}", fullReport.Length, item.Title)
                                    : string.Format("✓ 已复制完整 Antigravity 报告 ({0} 字)：{1}", fullReport.Length, item.Title);
                        }
                    }
                    else
                    {
                        if (_footerTime != null)
                            _footerTime.Text = en
                                ? ("ℹ️ No text report yet in transcript: " + item.Title)
                                : ("ℹ️ 该对话暂未生成文本报告：" + item.Title);
                    }
                }
                catch { }
            };
            return card;
        }

        public void RepositionNearPet(double podLeft, double podRight, double podCenterY)
        {
            if (_isUserPinned) return;
            var wa = SystemParameters.WorkArea;
            double spaceLeft = podLeft - wa.Left;
            double spaceRight = wa.Right - podRight;
            bool placeLeft = spaceLeft >= spaceRight;

            double availSide = placeLeft ? spaceLeft : spaceRight;
            double targetW = availSide >= 360
                ? Math.Min(450, availSide - 18)
                : Math.Min(420, wa.Width - 24);
            Width = Math.Max(330, targetW);

            if (_scrollViewer != null)
            {
                _scrollViewer.MaxHeight = Math.Min(460, Math.Max(220, wa.Height - 190));
            }
            UpdateLayout();

            double panelW = ActualWidth > 0 ? ActualWidth : Width;
            double panelH = ActualHeight > 0 ? ActualHeight : 360;
            double gap = 4;

            double rawLeft = placeLeft ? (podLeft - panelW - gap) : (podRight + gap);
            Left = Math.Max(wa.Left + 8, Math.Min(wa.Right - panelW - 8, rawLeft));
            Top = Math.Max(wa.Top + 10, Math.Min(wa.Bottom - panelH - 10, podCenterY - panelH / 2.0));
        }
    }

    // =========================================================================
    // 高帧率零卡顿主悬浮窗（GPU 平滑悬浮 + 无软阴影 + Win32 轻量句柄缓存 + 后台异步截屏）
    // =========================================================================
    public class MainPetWindow : Window
    {
        public const int PORT = 47821;

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
        [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)] private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref uint lpdwSize);
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr hObject);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int HOTKEY_ID = 9478;
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_WIN = 0x0008;
        private const uint VK_P = 0x50;
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

        private readonly string _configPath;
        private PetConfig _config;
        private PetState _liveAgentState = PetState.Idle;
        private DateTime _lastActivityUtc = DateTime.UtcNow;
        private DateTime _readyExpireUtc = DateTime.MinValue;
        private DateTime _suppressReadyUntilUtc = DateTime.MinValue;
        private volatile bool _agentTaskActive = false;
        private DateTime _agentTaskLastEventUtc = DateTime.MinValue;
        private volatile bool _petBridgeInFlight = false;
        private DateTime _petBridgeStartUtc = DateTime.MinValue;

        private readonly PixelCanvas _canvas = new PixelCanvas();
        private WriteableBitmap _wb;
        private System.Windows.Controls.Image _petImage;
        private TranslateTransform _hoverTranslateTransform;
        private RotateTransform _tiltTransform;
        private ScaleTransform _jellyScaleTransform;
        private byte[] _customAlphaMask = null;
        private int _customMaskW = 0;
        private int _customMaskH = 0;

        private Grid _rootGrid;
        private RowDefinition _bubbleRow;
        private Border _bubbleBorder;
        private ScrollViewer _bubbleScroll;
        private TextBlock _bubbleTitleText;
        private TextBlock _bubbleBodyText;
        private DispatcherTimer _bubbleHideTimer;

        private Border _hoverBar;
        private WrapPanel _barPanel;
        private DispatcherTimer _hoverHideTimer;
        private Border _chatInputPanel;
        private TextBox _chatInputBox;
        private Button _screenBtn;
        private Button _chatBtn;
        private Button _exploreBtn;
        private Button _monitorBtn;
        private Button _poseBtn;
        private Button _settingsBtn;
        private Button _sendBtn;
        private bool _isSettingsOpen = false;
        private MemoryStatusWindow _memoryWindow;
        private ProjectMonitorWindow _monitorWindow;
        private volatile bool _monitorPollInFlight = false;
        private DateTime _lastMonitorPollUtc = DateTime.MinValue;
        private ProjectMonitorSnapshot _lastMonitorSnapshot;
        private ProjectMonitorSnapshot _lastRawMonitorSnapshot;
        private readonly Dictionary<string, string> _notifiedErrorKeys = new Dictionary<string, string>();
        private readonly Dictionary<string, DateTime> _dismissedConvState = new Dictionary<string, DateTime>();
        private readonly Dictionary<string, string> _dismissedErrorFps = new Dictionary<string, string>();
        private bool _showHiddenIdleOverride = false;
        private bool _monitorDismissedForMulti = false;
        private int _runningProjectsCount = 0;
        private int _errorProjectsCount = 0;

        // 双定时器分离：33ms GPU 平滑物理插值 + 3s 后台低优先级窗口巡检（彻底消除每秒 UI 卡顿！）
        private DispatcherTimer _smoothMotionTimer;
        private DispatcherTimer _backgroundMonitorTimer;
        private int _motionFrame = 0;
        private int _spriteTick = 0;

        private bool _isDragging = false;
        private System.Windows.Point _dragStartMouse;
        private System.Windows.Point _dragStartWin;
        private double _lastMouseScreenX;
        private double _tiltAngle = 0.0;
        private double _tiltVelocity = 0.0;
        private double _jellyScaleX = 1.0;
        private double _jellyScaleY = 1.0;

        private bool _pomodoroActive = false;
        private DateTime _pomodoroEndUtc;
        private Button _pomoBtn;
        private Button _teaBtn;

        // 待机自娱自乐项目 (0=品茗, 1=拧魔方, 2=涮小火锅, 3=戴耳机听歌, 4=搓掌机) & 屏幕自由漫游状态
        private int _idleActivityIndex = 0;
        private DateTime _nextIdleActivitySwitchUtc = DateTime.UtcNow.AddSeconds(18);
        private bool _isRoaming = false;
        private double _roamVx = 1.15;
        private double _roamVy = 0.35;
        private DateTime _roamPhaseEndUtc = DateTime.UtcNow.AddSeconds(12);
        private readonly Random _roamRng = new Random();

        private readonly Dictionary<uint, string> _pidNameCache = new Dictionary<uint, string>();
        private string _lastExternalWindowTitle = "Desktop";
        private string _lastExternalProcessName = "explorer";
        private DateTime _lastAutoAiRoastUtc = DateTime.UtcNow;

        private HttpListener _listener;
        private string _httpToken;

        private string[] GetIdleQuotes()
        {
            bool en = I18n.IsEn(_config.Language);
            bool agy = IsAgyTheme();
            if (en)
            {
                return new[]
                {
                    agy ? "☕ Fresh coffee is brewed! Click 'Explore' so I can organize notes from your workspace~"
                        : "🍵 Warm tea is ready! Click 'Explore' so I can organize notes from your workspace~",
                    "✨ Type /compact inside the Chat box anytime to compress my session context~",
                    "💤 Steady pace wins complex tasks. Take a breath, I'm right here with you~",
                    agy ? "☕ Take a 5-minute coffee break whenever you need! Click Feed to top up my Quota~"
                        : "🍵 Take a 5-minute tea break whenever you need! Click Feed to share a cup~",
                    "🧭 I autonomously maintain my own Knowledge Notebook as I explore your folders!"
                };
            }
            return new[]
            {
                agy ? "☕ 现磨咖啡刚冲好，要不要点「🧭探索」让我自己去翻翻你的新资料？"
                    : "🍵 暖茶刚泡好，要不要点「🧭探索」让我自己去翻翻你的新资料？",
                "✨ 在「💬聊」里输入 /compact 可以随时压缩我的记忆上下文哦~",
                "💤 只要保持节奏，再复杂的任务也会慢慢收敛的~",
                agy ? "☕ 累了就歇五分钟喝杯咖啡，点下方投喂也能帮我涨涨额度值~"
                    : "🍵 累了就歇五分钟泡杯热茶，点下方投喂也能帮我涨涨茶力值~",
                "🧭 我会自己整理《资料圈手账》，越陪你久越懂你在忙什么！"
            };
        }

        public MainPetWindow()
        {
            _configPath = System.IO.Path.Combine(EnvPaths.GetAppDataDir(), "config.json");
            _config = LoadConfig();
            if (_config.KnowledgeRoots == null || _config.KnowledgeRoots.Count == 0)
            {
                _config.KnowledgeRoots = new List<string>
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                    System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", ".."))
                };
            }
            if (_config.CompactThreshold <= 0) _config.CompactThreshold = 6;
            if (string.IsNullOrWhiteSpace(_config.PetName)) _config.PetName = "antigravity_pet";
            if (string.IsNullOrWhiteSpace(_config.SeasonOutfit)) _config.SeasonOutfit = "winter";
            if (string.IsNullOrWhiteSpace(_config.ActiveSkin)) _config.ActiveSkin = "antigravity";
            if (string.IsNullOrWhiteSpace(_config.Language)) _config.Language = "zh";
            if (string.IsNullOrWhiteSpace(_config.VisionModel)
                || string.Equals(_config.VisionModel, "flash", StringComparison.OrdinalIgnoreCase)
                || string.Equals(_config.VisionModel, "gemini-4-hydrogen-tiered-high", StringComparison.OrdinalIgnoreCase))
                _config.VisionModel = "gemini-4-hydrogen-low";
            if (string.IsNullOrWhiteSpace(_config.ChatModel)
                || string.Equals(_config.ChatModel, "pro", StringComparison.OrdinalIgnoreCase)
                || string.Equals(_config.ChatModel, "gemini-4-argon-high", StringComparison.OrdinalIgnoreCase))
                _config.ChatModel = "gemini-4-neon-low";
            if (string.IsNullOrWhiteSpace(_config.ExploreModel)
                || string.Equals(_config.ExploreModel, "flash_lite", StringComparison.OrdinalIgnoreCase))
                _config.ExploreModel = "gemini-4-neon-low";
            if (string.IsNullOrWhiteSpace(_config.AgyModelTier)
                || string.Equals(_config.AgyModelTier, "flash", StringComparison.OrdinalIgnoreCase)
                || string.Equals(_config.AgyModelTier, "gemini-4-hydrogen-tiered-high", StringComparison.OrdinalIgnoreCase))
                _config.AgyModelTier = _config.VisionModel;
            if (_config.Scale < 0.6 || _config.Scale > 2.2) _config.Scale = 1.0;
            if (!_config.TeaPowerInitialized)
            {
                // 首次升级迁移：把之前投喂的茶杯数折算为初始茶力值
                _config.TeaPower = Math.Min(PetConfig.MAX_TEA_POWER, Math.Max(40, _config.TeaFedCount * PetConfig.TEA_PER_CUP));
                _config.TeaPowerInitialized = true;
                if (_config.BubbleStaySeconds <= 22) _config.BubbleStaySeconds = 50;
                _config.AutoRoam = true;
                SaveConfig();
            }

            try
            {
                string assetsDir = System.IO.Path.Combine(EnvPaths.GetPluginRoot(), "assets");
                string icoPath = System.IO.Path.Combine(assetsDir, "antigravity.ico");
                if (!File.Exists(icoPath)) icoPath = System.IO.Path.Combine(assetsDir, "aibai.ico");
                if (File.Exists(icoPath)) Icon = BitmapFrame.Create(new Uri(icoPath, UriKind.Absolute));
            }
            catch { }

            string sheetPath = System.IO.Path.Combine(EnvPaths.GetPluginRoot(), "assets", "antigravity_spritesheet.png");
            AibaiSpriteRenderer.ExportSpritesheetPng(sheetPath, "antigravity");

            Title = "Antigravity Desktop Pet";
            Width = 240;
            Height = 320;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = System.Windows.Media.Brushes.Transparent;
            Topmost = _config.Topmost;
            ShowInTaskbar = false;
            ResizeMode = ResizeMode.NoResize;

            BuildUi();
            RefreshUiLanguage();
            UpdateWindowSizeForScale();
            RestorePosition();

            Loaded += OnWindowLoaded;
            Closing += OnWindowClosing;
        }

        private string T(string zh, string en)
        {
            return I18n.T(_config != null ? _config.Language : "zh", zh, en);
        }

        private bool IsAgyTheme()
        {
            return _config == null || !string.Equals(_config.ActiveSkin, "classic_dango", StringComparison.OrdinalIgnoreCase);
        }

        private string ResNameZh() { return IsAgyTheme() ? "额度值" : "茶力值"; }
        private string ResUnitZh() { return IsAgyTheme() ? "额度" : "茶力"; }
        private string DrinkZh()   { return IsAgyTheme() ? "热咖啡" : "热茶"; }
        private string ResNameEn() { return IsAgyTheme() ? "Quota" : "Tea"; }
        private string DrinkEn()   { return IsAgyTheme() ? "coffee" : "warm tea"; }

        private void BuildUi()
        {
            // 注意：Background 必须保持 null（纯零透明 Alpha=0），绝不能用 FromArgb(2,0,0,0) 铺满底层，否则 DWM 会拦截休眠舱外空白处的鼠标点击！
            _rootGrid = new Grid { Background = null };
            _bubbleRow = new RowDefinition { Height = new GridLength(128) };
            _rootGrid.RowDefinitions.Add(_bubbleRow);
            _rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // 0. 休眠舱正上方对话与锐评气泡（Bottom 对齐紧贴休眠舱顶，随 Scale 同步缩放！）
            _bubbleBorder = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(245, 42, 31, 24)),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(218, 188, 154)),
                BorderThickness = new Thickness(1.8),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(9, 5, 9, 5),
                Margin = new Thickness(4, 2, 4, 2),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                MaxWidth = 210,
                Visibility = Visibility.Collapsed
            };
            var bubbleStack = new StackPanel();
            _bubbleTitleText = new TextBlock
            {
                Text = "🚀 antigravity_pet",
                FontSize = 9.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(253, 224, 71)),
                Margin = new Thickness(0, 0, 0, 2)
            };
            _bubbleBodyText = new TextBlock
            {
                Text = "",
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(243, 226, 204))
            };
            _bubbleScroll = new ScrollViewer
            {
                Content = _bubbleBodyText,
                MaxHeight = 88,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            bubbleStack.Children.Add(_bubbleTitleText);
            bubbleStack.Children.Add(_bubbleScroll);
            _bubbleBorder.Child = bubbleStack;
            _bubbleBorder.MouseLeftButtonDown += (s, e) => { _bubbleBorder.Visibility = Visibility.Collapsed; };
            Grid.SetRow(_bubbleBorder, 0);
            _rootGrid.Children.Add(_bubbleBorder);

            // 1. 休眠舱/自定义形象图像区（GPU 硬件加速悬浮位移 + 钟摆倾斜 + Q弹缩放）
            _wb = new WriteableBitmap(PixelCanvas.W, PixelCanvas.H, 96, 96, PixelFormats.Pbgra32, null);
            _petImage = new System.Windows.Controls.Image
            {
                Source = _wb,
                Width = PixelCanvas.W * 1.8 * _config.Scale,
                Height = PixelCanvas.H * 1.8 * _config.Scale,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(4, 2, 4, 0),
                Cursor = Cursors.Hand,
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5)
            };
            RenderOptions.SetBitmapScalingMode(_petImage, BitmapScalingMode.NearestNeighbor);

            var tg = new TransformGroup();
            _jellyScaleTransform = new ScaleTransform(1.0, 1.0);
            _tiltTransform = new RotateTransform(0.0);
            _hoverTranslateTransform = new TranslateTransform(0.0, 0.0);
            tg.Children.Add(_jellyScaleTransform);
            tg.Children.Add(_tiltTransform);
            tg.Children.Add(_hoverTranslateTransform);
            _petImage.RenderTransform = tg;

            _petImage.MouseLeftButtonDown += OnPetMouseLeftDown;
            _petImage.MouseMove += OnPetMouseMove;
            _petImage.MouseLeftButtonUp += OnPetMouseLeftUp;
            _petImage.MouseRightButtonUp += (s, e) => OpenContextMenu();

            Grid.SetRow(_petImage, 1);
            _rootGrid.Children.Add(_petImage);

            // 2. 悬停快捷栏（未悬停时 Visibility.Hidden 完全跳过渲染与命中检测，绝不挡住底层鼠标！）
            _hoverBar = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(244, 42, 31, 24)),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(181, 142, 107)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(3, 2, 3, 2),
                Margin = new Thickness(2, 1, 2, 1),
                HorizontalAlignment = HorizontalAlignment.Center,
                Visibility = Visibility.Hidden
            };
            _barPanel = new WrapPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            _screenBtn = MakeQuickButton("👀看屏", "", (s, e) => TriggerScreenRoast());
            _chatBtn = MakeQuickButton("💬聊", "", (s, e) => ToggleChatBox());
            _exploreBtn = MakeQuickButton("🧭探索", "", (s, e) => TriggerMemoryAction("explore"));
            _monitorBtn = MakeQuickButton("📡屏", "", (s, e) => ToggleMonitorWindow());
            _teaBtn = MakeQuickButton("☕" + _config.TeaPower, "", (s, e) => FeedHotTea());
            _poseBtn = MakeQuickButton("🔬姿", "", (s, e) => CyclePoseMode());
            _pomoBtn = MakeQuickButton("🍅钟", "", (s, e) => TogglePomodoro());
            _settingsBtn = MakeQuickButton("⚙️", "", (s, e) => OpenSettingsWindow());
            _barPanel.Children.Add(_screenBtn);
            _barPanel.Children.Add(_chatBtn);
            _barPanel.Children.Add(_exploreBtn);
            _barPanel.Children.Add(_monitorBtn);
            _barPanel.Children.Add(_teaBtn);
            _barPanel.Children.Add(_poseBtn);
            _barPanel.Children.Add(_pomoBtn);
            _barPanel.Children.Add(_settingsBtn);
            _hoverBar.Child = _barPanel;
            Grid.SetRow(_hoverBar, 2);
            _rootGrid.Children.Add(_hoverBar);

            // 3. 内联对话输入框（支持 /compact, /explore, /memory, /clear 斜杠命令）
            _chatInputPanel = new Border
            {
                Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(246, 42, 31, 24)),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(56, 189, 248)),
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(5, 3, 5, 3),
                Margin = new Thickness(4, 2, 4, 2),
                HorizontalAlignment = HorizontalAlignment.Center,
                Visibility = Visibility.Collapsed
            };
            var chatGrid = new DockPanel();
            _sendBtn = new Button
            {
                Content = "发送",
                Padding = new Thickness(7, 2, 7, 2),
                Margin = new Thickness(4, 0, 0, 0),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(217, 119, 6)),
                Foreground = System.Windows.Media.Brushes.White,
                FontSize = 11
            };
            _sendBtn.Click += (s, e) => SubmitInlineChat();
            DockPanel.SetDock(_sendBtn, Dock.Right);
            _chatInputBox = new TextBox
            {
                FontSize = 11.5,
                MinWidth = 110,
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(62, 45, 34)),
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(243, 226, 204)),
                BorderThickness = new Thickness(0),
                Padding = new Thickness(4, 2, 4, 2)
            };
            _chatInputBox.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) SubmitInlineChat();
                else if (e.Key == Key.Escape) _chatInputPanel.Visibility = Visibility.Collapsed;
            };
            chatGrid.Children.Add(_sendBtn);
            chatGrid.Children.Add(_chatInputBox);
            _chatInputPanel.Child = chatGrid;
            Grid.SetRow(_chatInputPanel, 3);
            _rootGrid.Children.Add(_chatInputPanel);

            // 1.2s 延迟防抖悬停逻辑
            _hoverHideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };
            _hoverHideTimer.Tick += (s, e) =>
            {
                _hoverHideTimer.Stop();
                if (!_hoverBar.IsMouseOver && !_petImage.IsMouseOver && !_chatInputPanel.IsVisible)
                {
                    _hoverBar.Visibility = Visibility.Hidden;
                }
            };
            Action showHoverBar = () =>
            {
                _hoverHideTimer.Stop();
                _hoverBar.Visibility = Visibility.Visible;
            };
            Action scheduleHideHoverBar = () =>
            {
                if (!_chatInputPanel.IsVisible) { _hoverHideTimer.Stop(); _hoverHideTimer.Start(); }
            };
            _petImage.MouseEnter += (s, e) => showHoverBar();
            _petImage.MouseLeave += (s, e) => scheduleHideHoverBar();
            _hoverBar.MouseEnter += (s, e) => showHoverBar();
            _hoverBar.MouseLeave += (s, e) => scheduleHideHoverBar();

            ApplyUiTheme();
            Content = _rootGrid;
        }

        private void ApplyUiTheme()
        {
            if (_bubbleBorder == null || _hoverBar == null || _chatInputPanel == null) return;
            bool agy = IsAgyTheme();
            var font = agy ? AuroraTheme.AgyFont : AuroraTheme.TeaFont;
            this.FontFamily = font;

            var shadow = agy ? AuroraTheme.CardShadow(10, 2, 0.20) : null;

            _bubbleBorder.Background = agy
                ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 1, 1,
                    AuroraTheme.Stop(0.0, 248, 255, 255, 255),
                    AuroraTheme.Stop(0.55, 248, 242, 247, 255),
                    AuroraTheme.Stop(1.0, 248, 243, 238, 255))
                : new SolidColorBrush(System.Windows.Media.Color.FromArgb(245, 42, 31, 24));
            _bubbleBorder.BorderBrush = agy
                ? AuroraTheme.PrismBorderBrush()
                : new SolidColorBrush(System.Windows.Media.Color.FromRgb(218, 188, 154));
            _bubbleBorder.BorderThickness = new Thickness(agy ? 2.0 : 1.8);
            _bubbleBorder.Effect = shadow;
            if (_bubbleTitleText != null)
            {
                _bubbleTitleText.Foreground = new SolidColorBrush(agy
                    ? System.Windows.Media.Color.FromRgb(37, 99, 235)
                    : System.Windows.Media.Color.FromRgb(253, 224, 71));
                _bubbleTitleText.FontFamily = font;
            }
            if (_bubbleBodyText != null)
            {
                _bubbleBodyText.Foreground = new SolidColorBrush(agy
                    ? System.Windows.Media.Color.FromRgb(30, 41, 59)
                    : System.Windows.Media.Color.FromRgb(243, 226, 204));
                _bubbleBodyText.FontFamily = font;
            }

            _hoverBar.Background = agy
                ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 1, 0,
                    AuroraTheme.Stop(0.0, 248, 250, 252, 255),
                    AuroraTheme.Stop(0.5, 248, 241, 246, 255),
                    AuroraTheme.Stop(1.0, 248, 246, 242, 255))
                : new SolidColorBrush(System.Windows.Media.Color.FromArgb(244, 42, 31, 24));
            _hoverBar.BorderBrush = agy
                ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 1, 0,
                    AuroraTheme.Stop(0.0, 96, 165, 250),
                    AuroraTheme.Stop(0.5, 129, 140, 248),
                    AuroraTheme.Stop(1.0, 52, 211, 153))
                : new SolidColorBrush(System.Windows.Media.Color.FromRgb(181, 142, 107));
            _hoverBar.BorderThickness = new Thickness(agy ? 1.6 : 1.5);
            _hoverBar.Effect = shadow;

            System.Windows.Media.Brush btnBg = agy
                ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 0, 1,
                    AuroraTheme.Stop(0.0, 255, 255, 255),
                    AuroraTheme.Stop(1.0, 235, 242, 254))
                : new SolidColorBrush(System.Windows.Media.Color.FromRgb(68, 49, 37));
            var btnFg = new SolidColorBrush(agy
                ? System.Windows.Media.Color.FromRgb(30, 41, 59)
                : System.Windows.Media.Color.FromRgb(243, 226, 204));
            var btnBd = new SolidColorBrush(agy
                ? System.Windows.Media.Color.FromRgb(191, 210, 244)
                : System.Windows.Media.Color.FromRgb(140, 104, 73));
            foreach (var btn in new Button[] { _screenBtn, _chatBtn, _exploreBtn, _monitorBtn, _teaBtn, _poseBtn, _pomoBtn, _settingsBtn })
            {
                if (btn == null) continue;
                btn.Background = btnBg;
                btn.Foreground = btnFg;
                btn.BorderBrush = btnBd;
                btn.FontFamily = font;
            }

            _chatInputPanel.Background = agy
                ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 1, 0,
                    AuroraTheme.Stop(0.0, 250, 255, 255, 255),
                    AuroraTheme.Stop(1.0, 250, 242, 247, 255))
                : new SolidColorBrush(System.Windows.Media.Color.FromArgb(246, 42, 31, 24));
            _chatInputPanel.BorderBrush = agy
                ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 1, 0,
                    AuroraTheme.Stop(0.0, 56, 189, 248),
                    AuroraTheme.Stop(0.5, 99, 102, 241),
                    AuroraTheme.Stop(1.0, 168, 85, 247))
                : new SolidColorBrush(System.Windows.Media.Color.FromRgb(56, 189, 248));
            _chatInputPanel.BorderThickness = new Thickness(agy ? 1.6 : 1.5);
            _chatInputPanel.Effect = shadow;

            if (_chatInputBox != null)
            {
                _chatInputBox.Background = new SolidColorBrush(agy
                    ? System.Windows.Media.Color.FromRgb(241, 245, 253)
                    : System.Windows.Media.Color.FromRgb(62, 45, 34));
                _chatInputBox.Foreground = new SolidColorBrush(agy
                    ? System.Windows.Media.Color.FromRgb(30, 41, 59)
                    : System.Windows.Media.Color.FromRgb(243, 226, 204));
                _chatInputBox.CaretBrush = new SolidColorBrush(agy
                    ? System.Windows.Media.Color.FromRgb(59, 130, 246)
                    : System.Windows.Media.Color.FromRgb(243, 226, 204));
                _chatInputBox.FontFamily = font;
            }
            if (_sendBtn != null)
            {
                _sendBtn.Background = agy
                    ? (System.Windows.Media.Brush)AuroraTheme.Grad(0, 0, 1, 1,
                        AuroraTheme.Stop(0.0, 59, 130, 246),
                        AuroraTheme.Stop(1.0, 99, 102, 241))
                    : new SolidColorBrush(System.Windows.Media.Color.FromRgb(217, 119, 6));
                _sendBtn.BorderBrush = new SolidColorBrush(agy
                    ? System.Windows.Media.Color.FromRgb(79, 70, 229)
                    : System.Windows.Media.Color.FromRgb(217, 119, 6));
                _sendBtn.Foreground = System.Windows.Media.Brushes.White;
                _sendBtn.FontFamily = font;
            }

            UpdateTeaButtonVisual();
            UpdateMonitorButtonVisual();
            if (_memoryWindow != null && !_memoryWindow.IsDisposedWindow)
            {
                _memoryWindow.ApplyTheme(agy, _config != null ? _config.Language : "zh");
            }
            if (_monitorWindow != null && !_monitorWindow.IsDisposedWindow)
            {
                _monitorWindow.ApplyTheme(agy, _config != null ? _config.Language : "zh");
            }
        }

        private void UpdateMonitorButtonVisual()
        {
            if (_monitorBtn == null) return;
            bool agy = IsAgyTheme();
            if (_errorProjectsCount > 0)
            {
                _monitorBtn.Content = "📡!" + _errorProjectsCount;
                _monitorBtn.Foreground = new SolidColorBrush(agy
                    ? System.Windows.Media.Color.FromRgb(220, 38, 38)
                    : System.Windows.Media.Color.FromRgb(252, 165, 165));
                _monitorBtn.BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(239, 68, 68));
            }
            else if (_runningProjectsCount >= 2)
            {
                _monitorBtn.Content = "📡" + _runningProjectsCount;
                _monitorBtn.Foreground = new SolidColorBrush(agy
                    ? System.Windows.Media.Color.FromRgb(21, 128, 61)
                    : System.Windows.Media.Color.FromRgb(110, 231, 183));
            }
            else
            {
                _monitorBtn.Content = T("📡屏", "📡Mon");
                _monitorBtn.Foreground = new SolidColorBrush(agy
                    ? System.Windows.Media.Color.FromRgb(30, 41, 59)
                    : System.Windows.Media.Color.FromRgb(243, 226, 204));
            }
        }

        private void RefreshUiLanguage()
        {
            if (_screenBtn == null) return;
            _screenBtn.Content = T("👀看屏", "👀Screen");
            _screenBtn.ToolTip = T("结合连续记忆与资料圈手账，截屏锐评当前画面", "Capture screen & roast/comment using memory & notes");
            _chatBtn.Content = T("💬聊", "💬Chat");
            _chatBtn.ToolTip = T("连续上下文对话（支持 /compact、/explore、/memory、/clear）", "Chat with memory (supports /compact, /explore, /memory, /clear)");
            _exploreBtn.Content = T("🧭探索", "🧭Explore");
            _exploreBtn.ToolTip = T(
                "自主翻阅桌面与项目目录，整理《资料圈手账》(-12" + ResUnitZh() + ")",
                "Autonomously browse Desktop & projects into notebook (-12 " + ResNameEn() + ")");
            if (_monitorBtn != null)
            {
                _monitorBtn.ToolTip = T(
                    "打开/收起多项目实时进程监控屏（自动捕获模型不可用、报错与卡顿）",
                    "Toggle Multi-Project Live Monitor (auto-alerts on model unavailable & errors)");
            }
            _teaBtn.ToolTip = T(
                "投喂 1 杯" + DrinkZh() + " (+10 " + ResNameZh() + "，归零将掀桌罢工！)",
                "Feed 1 cup of " + DrinkEn() + " (+10 " + ResNameEn() + "; hits 0 -> strike!)");
            _poseBtn.Content = T("🔬姿", "🔬Pose");
            _poseBtn.ToolTip = T("切换休眠舱动作姿态", "Cycle pod pose");
            _pomoBtn.Content = _pomodoroActive
                ? ("🍅" + Math.Max(1, (int)Math.Ceiling((_pomodoroEndUtc - DateTime.UtcNow).TotalMinutes)) + "m")
                : T("🍅钟", "🍅Pomo");
            _pomoBtn.ToolTip = T("开启/停止 25 分钟极客专注番茄钟", "Start/Stop 25-min Pomodoro timer");
            _settingsBtn.ToolTip = T("打开控制台（居中置顶 · 支持双语与自定义形象上传）", "Open Control Panel (Centered · EN/ZH · Custom Skin Upload)");
            _sendBtn.Content = T("发送", "Send");
            _chatInputBox.ToolTip = T("输入问题按回车，或输入 /compact、/explore、/memory、/clear", "Ask a question (Enter), or type /compact, /explore, /memory, /clear");
            ApplyUiTheme();
        }

        private Button MakeQuickButton(string label, string tooltip, RoutedEventHandler onClick)
        {
            var btn = new Button
            {
                Content = label,
                ToolTip = tooltip,
                FontSize = 10.5,
                Padding = new Thickness(4.5, 2, 4.5, 2),
                Margin = new Thickness(1, 1, 1, 1),
                Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(68, 49, 37)),
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(243, 226, 204)),
                BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(140, 104, 73)),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            btn.Click += onClick;
            return btn;
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW);

            HwndSource src = HwndSource.FromHwnd(hwnd);
            if (src != null) src.AddHook(WndProc);
            try { RegisterHotKey(hwnd, HOTKEY_ID, MOD_WIN | MOD_ALT, VK_P); } catch { }

            StartHttpServer();

            _bubbleHideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(25) };
            _bubbleHideTimer.Tick += (s, ev) =>
            {
                // 如果鼠标正悬停在气泡上阅读，自动顺延不消失！
                if (_bubbleBorder.IsMouseOver)
                {
                    _bubbleHideTimer.Interval = TimeSpan.FromSeconds(8);
                    return;
                }
                _bubbleHideTimer.Stop();
                if (_config.TeaPower > 0 && _liveAgentState != PetState.Coding && _liveAgentState != PetState.GeekLab && _liveAgentState != PetState.Thinking)
                    _bubbleBorder.Visibility = Visibility.Collapsed;
            };
            UpdateTeaButtonVisual();

            // 初次绘帧
            RedrawPixelSprite(0.0);

            // 33ms (~30FPS) 极轻量 GPU 变换插值（不重绘像素时 CPU 占用近乎 0%）
            _smoothMotionTimer = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
            _smoothMotionTimer.Tick += OnSmoothMotionTick;
            _smoothMotionTimer.Start();

            // 3 秒一次的低优先级后台状态巡检（远离动画渲染主循环）
            _backgroundMonitorTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(3) };
            _backgroundMonitorTimer.Tick += OnBackgroundMonitorTick;
            _backgroundMonitorTimer.Start();

            string displayName = string.IsNullOrWhiteSpace(_config.PetName) ? "antigravity_pet" : _config.PetName.Trim();
            ShowBubble(
                T("🚀 " + displayName + " 已上线", "🚀 " + displayName + " Ready"),
                T("已启用" + (IsAgyTheme() ? "珠光极光悬浮舱 & 咖啡额度" : "暖茶休眠舱") + "！点「🧭探索」整理资料圈，点「📡屏」查看多项目实时进程~",
                  (IsAgyTheme() ? "Pearlescent Aurora Pod & Coffee Quota active!" : "Warm Tea Pod active!") + " Click 📡Mon for live multi-project monitor, or ⚙️ for settings."),
                9);
            PollMultiProjectMonitorIfDue(true);
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            try
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                UnregisterHotKey(hwnd, HOTKEY_ID);
            }
            catch { }
            try { if (_listener != null) _listener.Stop(); } catch { }
            try { if (_memoryWindow != null && !_memoryWindow.IsDisposedWindow) _memoryWindow.Close(); } catch { }
            try { if (_monitorWindow != null && !_monitorWindow.IsDisposedWindow) _monitorWindow.Close(); } catch { }
            SaveConfig();
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_HOTKEY = 0x0312;
            if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
            {
                if (Visibility == Visibility.Visible)
                {
                    if (_memoryWindow != null && _memoryWindow.IsVisible) _memoryWindow.Hide();
                    if (_monitorWindow != null && _monitorWindow.IsVisible) _monitorWindow.Hide();
                    Hide();
                }
                else { Show(); Activate(); }
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void EnterReadyState(int durationSeconds)
        {
            _liveAgentState = PetState.Ready;
            _readyExpireUtc = DateTime.UtcNow.AddSeconds(Math.Max(3, durationSeconds));
        }

        private PetState GetEffectiveState()
        {
            string lockMode = (_config.ManualModeLock ?? "auto").ToLowerInvariant();
            if (lockMode == "idle") return PetState.Idle;
            if (lockMode == "thinking") return PetState.Thinking;
            if (lockMode == "coding") return PetState.Coding;
            if (lockMode == "geek") return PetState.GeekLab;
            if (lockMode == "ready") return PetState.Ready;
            if (lockMode == "blocked") return PetState.Blocked;
            if (lockMode == "nap") return PetState.Nap;

            // 茶力耗尽时直接强制进入冒黑烟灵魂出窍掀键盘罢工形态！
            if (_config.TeaPower <= 0) return PetState.Blocked;

            if (_liveAgentState == PetState.Ready && _readyExpireUtc > DateTime.MinValue && DateTime.UtcNow >= _readyExpireUtc)
            {
                _liveAgentState = PetState.Idle;
                _readyExpireUtc = DateTime.MinValue;
                _lastActivityUtc = DateTime.UtcNow;
            }

            if (_liveAgentState == PetState.Idle && (DateTime.UtcNow - _lastActivityUtc).TotalMinutes >= 6)
                return PetState.Nap;
            return _liveAgentState;
        }

        private void OnSmoothMotionTick(object sender, EventArgs e)
        {
            if (Visibility != Visibility.Visible || Opacity < 0.05) return;
            _motionFrame++;

            // 1. GPU 丝滑正弦悬浮位移（亚像素平滑移动，彻底告别整数像素卡顿感！）
            PetState eff = GetEffectiveState();
            double hoverAmp = (eff == PetState.Nap) ? 1.8 : 4.2;
            double hoverSpeed = (eff == PetState.Nap) ? 0.045 : 0.085;
            double hoverY = Math.Sin(_motionFrame * hoverSpeed) * hoverAmp;
            if (eff == PetState.Blocked) hoverY += ((_motionFrame % 2 == 0) ? -1.2 : 1.2);
            _hoverTranslateTransform.Y = _isDragging ? 0.0 : hoverY;

            // 2. 物理钟摆阻尼回正与待机屏幕自由漫游巡航
            if (!_isDragging)
            {
                if (_config.AutoRoam && eff == PetState.Idle && _config.TeaPower > 0 && !_isSettingsOpen && !_petImage.IsMouseOver && !_hoverBar.IsMouseOver && !_chatInputPanel.IsVisible && (_memoryWindow == null || !_memoryWindow.IsVisible) && (_monitorWindow == null || !_monitorWindow.IsVisible || _monitorWindow.IsUserPinned))
                {
                    UpdateIdleRoaming();
                }
                else
                {
                    _isRoaming = false;
                }

                double targetTilt = _isRoaming ? (-_roamVx * 3.2) : 0.0;
                double springForce = -0.22 * (_tiltAngle - targetTilt);
                _tiltVelocity = (_tiltVelocity + springForce) * 0.76;
                _tiltAngle += _tiltVelocity;
                if (Math.Abs(_tiltAngle - targetTilt) < 0.1 && Math.Abs(_tiltVelocity) < 0.1) _tiltAngle = targetTilt;
                _tiltTransform.Angle = _tiltAngle;
            }

            if (Math.Abs(1.0 - _jellyScaleX) > 0.005 || Math.Abs(1.0 - _jellyScaleY) > 0.005)
            {
                _jellyScaleX += (1.0 - _jellyScaleX) * 0.28;
                _jellyScaleY += (1.0 - _jellyScaleY) * 0.28;
                _jellyScaleTransform.ScaleX = _jellyScaleX;
                _jellyScaleTransform.ScaleY = _jellyScaleY;
            }

            // 3. 每 4 个平滑帧 (~130ms) 才推进一次像素动画帧，大幅降低 CPU 重绘开销
            if (_motionFrame % 4 == 0)
            {
                _spriteTick++;
                double pomoRatio = 0.0;
                if (_pomodoroActive)
                {
                    double totalSec = Math.Max(60, _config.PomodoroMinutes * 60);
                    double remainSec = (_pomodoroEndUtc - DateTime.UtcNow).TotalSeconds;
                    pomoRatio = Math.Max(0.0, Math.Min(1.0, 1.0 - (remainSec / totalSec)));
                }
                RedrawPixelSprite(pomoRatio);
            }
        }

        private void UpdateIdleRoaming()
        {
            DateTime now = DateTime.UtcNow;
            if (now >= _roamPhaseEndUtc)
            {
                _isRoaming = !_isRoaming;
                if (_isRoaming)
                {
                    double speed = 0.85 + _roamRng.NextDouble() * 0.75;
                    _roamVx = (_roamRng.Next(2) == 0 ? 1.0 : -1.0) * speed;
                    _roamVy = (_roamRng.NextDouble() - 0.5) * 0.55;
                    _roamPhaseEndUtc = now.AddSeconds(5 + _roamRng.Next(6));
                }
                else
                {
                    _roamPhaseEndUtc = now.AddSeconds(10 + _roamRng.Next(12));
                }
            }

            if (_isRoaming)
            {
                double minX = SystemParameters.WorkArea.Left + 20;
                double maxX = SystemParameters.WorkArea.Right - Width - 20;
                double minY = SystemParameters.WorkArea.Top + 30;
                double maxY = SystemParameters.WorkArea.Bottom - Height - 10;

                double nextX = Left + _roamVx;
                double nextY = Top + _roamVy;
                if (nextX <= minX || nextX >= maxX)
                {
                    _roamVx = -_roamVx;
                    nextX = Math.Max(minX, Math.Min(maxX, nextX));
                }
                if (nextY <= minY || nextY >= maxY)
                {
                    _roamVy = -_roamVy;
                    nextY = Math.Max(minY, Math.Min(maxY, nextY));
                }
                Left = nextX;
                Top = nextY;
            }
        }

        private void RedrawPixelSprite(double pomoRatio)
        {
            PetState eff = GetEffectiveState();
            string skin = string.IsNullOrWhiteSpace(_config.ActiveSkin) ? "antigravity" : _config.ActiveSkin;

            if (skin.StartsWith("custom:", StringComparison.OrdinalIgnoreCase))
            {
                BitmapSource frame;
                byte[] mask;
                int mw, mh;
                bool preferNearest;
                if (CustomSkinManager.TryGetFrame(skin, eff, _spriteTick, out frame, out mask, out mw, out mh, out preferNearest))
                {
                    _petImage.Source = frame;
                    _customAlphaMask = mask;
                    _customMaskW = mw;
                    _customMaskH = mh;
                    RenderOptions.SetBitmapScalingMode(_petImage, preferNearest ? BitmapScalingMode.NearestNeighbor : BitmapScalingMode.HighQuality);
                    return;
                }
            }

            _customAlphaMask = null;
            if (!object.ReferenceEquals(_petImage.Source, _wb))
            {
                _petImage.Source = _wb;
                RenderOptions.SetBitmapScalingMode(_petImage, BitmapScalingMode.NearestNeighbor);
            }
            double teaRatio = Math.Max(0.0, Math.Min(1.0, _config.TeaPower / (double)PetConfig.MAX_TEA_POWER));
            AibaiSpriteRenderer.RenderFrame(_canvas, eff, _spriteTick, _isDragging, pomoRatio, teaRatio, _config.SeasonOutfit, _idleActivityIndex, skin);
            _wb.WritePixels(new Int32Rect(0, 0, PixelCanvas.W, PixelCanvas.H), _canvas.Buf, PixelCanvas.W * 4, 0);
        }

        private void OnBackgroundMonitorTick(object sender, EventArgs e)
        {
            TrackExternalForegroundWindowFast();
            if (_config.HideOnFullscreen && !_isDragging && !_isSettingsOpen) CheckFullscreenAutoHide();

            // 待机时每隔 20~35 秒自动切换一套自娱自乐小活动 (品茗 / 拧魔方 / 涮小火锅 / 戴耳机听歌 / 搓掌机)
            if (GetEffectiveState() == PetState.Idle && DateTime.UtcNow >= _nextIdleActivitySwitchUtc)
            {
                _idleActivityIndex = (_idleActivityIndex + 1 + _roamRng.Next(2)) % 5;
                _nextIdleActivitySwitchUtc = DateTime.UtcNow.AddSeconds(20 + _roamRng.Next(15));
                RedrawPixelSprite(0.0);
            }

            if (_pomodoroActive)
            {
                double remainSec = (_pomodoroEndUtc - DateTime.UtcNow).TotalSeconds;
                if (remainSec <= 0)
                {
                    _pomodoroActive = false;
                    _pomoBtn.Content = T("🍅钟", "🍅Pomo");
                    EnterReadyState(12);
                    ShowBubble(
                        T("🍅 番茄钟到点啦！", "🍅 Pomodoro Complete!"),
                        T("已经连续专注 " + _config.PomodoroMinutes + " 分钟啦，快喝杯" + DrinkZh() + "活动一下眼睛吧~ ☕",
                          "You focused for " + _config.PomodoroMinutes + " mins straight! Grab " + DrinkEn() + " and rest your eyes~ ☕"),
                        18);
                }
                else
                {
                    _pomoBtn.Content = "🍅" + (int)Math.Ceiling(remainSec / 60.0) + "m";
                }
            }

            CheckPeriodicAutoRoast();
            PollMultiProjectMonitorIfDue(false);
        }

        // 零开销 Win32 QueryFullProcessImageName + PID 字典缓存（替代极慢的 Process.GetProcessById）
        private string ResolveProcessNameFast(uint pid)
        {
            if (pid == 0) return "explorer";
            string cached;
            if (_pidNameCache.TryGetValue(pid, out cached)) return cached;

            string name = "app";
            IntPtr hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hProc != IntPtr.Zero)
            {
                try
                {
                    StringBuilder sb = new StringBuilder(260);
                    uint sz = (uint)sb.Capacity;
                    if (QueryFullProcessImageName(hProc, 0, sb, ref sz))
                    {
                        name = System.IO.Path.GetFileNameWithoutExtension(sb.ToString());
                    }
                }
                finally { CloseHandle(hProc); }
            }
            if (_pidNameCache.Count > 128) _pidNameCache.Clear();
            _pidNameCache[pid] = name;
            return name;
        }

        private void TrackExternalForegroundWindowFast()
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                IntPtr myHwnd = new WindowInteropHelper(this).Handle;
                if (fg == IntPtr.Zero || fg == myHwnd) return;
                uint pid;
                GetWindowThreadProcessId(fg, out pid);
                if (pid == (uint)Process.GetCurrentProcess().Id) return;

                StringBuilder sb = new StringBuilder(256);
                GetWindowText(fg, sb, 256);
                string title = (sb.ToString() ?? "").Trim();
                if (string.IsNullOrEmpty(title) || title == "Program Manager") return;

                _lastExternalWindowTitle = title;
                _lastExternalProcessName = ResolveProcessNameFast(pid);
            }
            catch { }
        }

        private void CheckPeriodicAutoRoast()
        {
            try
            {
                if (_agentTaskActive && (DateTime.UtcNow - _agentTaskLastEventUtc).TotalMinutes >= 15)
                    _agentTaskActive = false;
                if (_petBridgeInFlight && (DateTime.UtcNow - _petBridgeStartUtc).TotalMinutes >= 2)
                    _petBridgeInFlight = false;

                int aiIntervalMin = _config.AutoRoastIntervalMin;
                if (_config.TeaPower <= 0) return; // 茶力耗尽罢工期间绝不自动看屏干活！

                PetState eff = GetEffectiveState();
                bool isBusy = _agentTaskActive
                    || _petBridgeInFlight
                    || eff != PetState.Idle
                    || _liveAgentState != PetState.Idle
                    || _isSettingsOpen
                    || _isDragging
                    || (_chatInputPanel != null && _chatInputPanel.IsVisible)
                    || (_memoryWindow != null && _memoryWindow.IsVisible);

                if (isBusy)
                {
                    if (aiIntervalMin > 0 && (DateTime.UtcNow - _lastAutoAiRoastUtc).TotalMinutes >= aiIntervalMin)
                    {
                        _lastAutoAiRoastUtc = DateTime.UtcNow;
                    }
                    return;
                }

                if (aiIntervalMin > 0 && (DateTime.UtcNow - _lastAutoAiRoastUtc).TotalMinutes >= aiIntervalMin)
                {
                    _lastAutoAiRoastUtc = DateTime.UtcNow;
                    TriggerScreenRoast();
                }
            }
            catch { }
        }

        private void CheckFullscreenAutoHide()
        {
            try
            {
                IntPtr fg = GetForegroundWindow();
                if (fg == IntPtr.Zero || fg == new WindowInteropHelper(this).Handle) return;
                RECT r;
                if (!GetWindowRect(fg, out r)) return;
                double sw = SystemParameters.PrimaryScreenWidth;
                double sh = SystemParameters.PrimaryScreenHeight;
                bool isFull = (r.Left <= 0 && r.Top <= 0 && (r.Right - r.Left) >= sw && (r.Bottom - r.Top) >= sh);
                if ( _lastExternalWindowTitle == "桌面") isFull = false;

                if (isFull && Opacity > 0.1) Opacity = 0.0;
                else if (!isFull && Opacity < 0.9) Opacity = 1.0;
            }
            catch { }
        }

        // =====================================================================
        // 丝滑实时鼠标拖拽与戳脸互动
        // =====================================================================
        private void OnPetMouseLeftDown(object sender, MouseButtonEventArgs e)
        {
            _lastActivityUtc = DateTime.UtcNow;
            _isDragging = true;
            _dragStartMouse = PointToScreen(e.GetPosition(this));
            _lastMouseScreenX = _dragStartMouse.X;
            _dragStartWin = new System.Windows.Point(Left, Top);
            _petImage.CaptureMouse();
            RedrawPixelSprite(0.0);
        }

        private void OnPetMouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging) return;
            System.Windows.Point cur = PointToScreen(e.GetPosition(this));
            Left = _dragStartWin.X + (cur.X - _dragStartMouse.X);
            Top = _dragStartWin.Y + (cur.Y - _dragStartMouse.Y);

            double vx = cur.X - _lastMouseScreenX;
            _lastMouseScreenX = cur.X;
            _tiltAngle = Math.Max(-26.0, Math.Min(26.0, -vx * 1.35));
            _tiltTransform.Angle = _tiltAngle; // 拖拽时实时更新 GPU 旋转角，丝滑无延迟！
            if (_memoryWindow != null && _memoryWindow.IsVisible) RepositionMemoryWindow();
            if (_monitorWindow != null && _monitorWindow.IsVisible && !_monitorWindow.IsUserPinned) RepositionMonitorWindow();
        }

        private void OnPetMouseLeftUp(object sender, MouseButtonEventArgs e)
        {
            if (!_isDragging) return;
            _isDragging = false;
            _petImage.ReleaseMouseCapture();
            RedrawPixelSprite(0.0);

            System.Windows.Point cur = PointToScreen(e.GetPosition(this));
            double moved = Math.Sqrt(Math.Pow(cur.X - _dragStartMouse.X, 2) + Math.Pow(cur.Y - _dragStartMouse.Y, 2));
            if (moved < 6.0)
            {
                _jellyScaleX = 1.18;
                _jellyScaleY = 0.84;
                if (_config.TeaPower <= 0)
                {
                    ShowBubble(
                        T("👻 " + ResNameZh() + "归零 · 掀桌罢工中 (┻━┻)", "👻 0 " + ResNameEn() + " · On Strike! (┻━┻)"),
                        T("一口" + DrinkZh() + "都没剩了（" + ResNameZh() + " 0/" + PetConfig.MAX_TEA_POWER + "）！戳我也没用，快点下方「☕0」喂" + DrinkZh() + "续命才能复工！",
                          "Out of " + DrinkEn() + " (0/" + PetConfig.MAX_TEA_POWER + ")! Click '☕0(Strike)' below to feed " + DrinkEn() + " before I work again!"),
                        35);
                    return;
                }
                if (_liveAgentState == PetState.Nap) _liveAgentState = PetState.Idle;
                var rng = new Random();
                string[] quotes = GetIdleQuotes();
                string drinkIcon = IsAgyTheme() ? "☕ " : "🍵 ";
                ShowBubble(
                    T(string.Format("{0}{1} [{2} {3}/{4}]", drinkIcon, _config.PetName, ResUnitZh(), _config.TeaPower, PetConfig.MAX_TEA_POWER),
                      string.Format("{0}{1} [{2} {3}/{4}]", drinkIcon, _config.PetName, ResNameEn(), _config.TeaPower, PetConfig.MAX_TEA_POWER)),
                    quotes[rng.Next(quotes.Length)], 16);
            }
            else
            {
                _config.Left = Left;
                _config.Top = Top;
                SaveConfig();
                if (_memoryWindow != null && _memoryWindow.IsVisible) RepositionMemoryWindow();
                if (_monitorWindow != null && _monitorWindow.IsVisible && !_monitorWindow.IsUserPinned) RepositionMonitorWindow();
                if (moved > 140)
                    ShowBubble(T("🌀 陀螺仪回正中", "🌀 Gyro Re-centering"),
                               T("诶诶诶慢点拎！休眠舱里的" + DrinkZh() + "差点洒出来~", "Whoa easy there! Almost spilled my " + DrinkEn() + "~"), 5);
            }
        }

        // =====================================================================
        // 交互功能：看屏锐评（后台异步截屏零卡顿）、斜杠命令与自主资料圈探索
        // =====================================================================
        private int GetAiBubbleStaySec()
        {
            return _config.BubbleStaySeconds; // 0 = 常驻直到点击气泡，默认 50 秒
        }

        private void UpdateTeaButtonVisual()
        {
            if (_teaBtn == null) return;
            bool agy = IsAgyTheme();
            if (_config.TeaPower <= 0)
            {
                _teaBtn.Content = T(agy ? "☕0(缺额)" : "☕0(罢工)", "☕0(Strike)");
                _teaBtn.Foreground = new SolidColorBrush(agy
                    ? System.Windows.Media.Color.FromRgb(217, 48, 37)
                    : System.Windows.Media.Color.FromRgb(252, 165, 165));
            }
            else
            {
                _teaBtn.Content = "☕" + _config.TeaPower;
                _teaBtn.Foreground = new SolidColorBrush(_config.TeaPower <= 20
                    ? (agy ? System.Windows.Media.Color.FromRgb(217, 119, 6) : System.Windows.Media.Color.FromRgb(253, 186, 116))
                    : (agy ? System.Windows.Media.Color.FromRgb(30, 41, 59) : System.Windows.Media.Color.FromRgb(243, 226, 204)));
            }
        }

        private bool TryConsumeTeaPower(int cost, string taskZh, string taskEn)
        {
            if (_config.TeaPower <= 0)
            {
                _liveAgentState = PetState.Blocked;
                _jellyScaleX = 1.2;
                _jellyScaleY = 0.82;
                UpdateTeaButtonVisual();
                RedrawPixelSprite(0.0);
                ShowBubble(
                    T("👻 " + ResNameZh() + "耗尽 · 罢工抗议 (┻━┻)", "👻 " + ResNameEn() + " Exhausted · On Strike! (┻━┻)"),
                    T(string.Format("杯子彻底空啦（剩余{0}: 0/{1} 点）！拒绝执行「{2}」，快点下方喂" + DrinkZh() + "才复工！", ResNameZh(), PetConfig.MAX_TEA_POWER, taskZh),
                      string.Format("Zero {0} left (0/{1} pts)! Refusing '{2}' until you feed {3} via '☕0(Strike)'!", ResNameEn(), PetConfig.MAX_TEA_POWER, taskEn, DrinkEn())),
                    55);
                return false;
            }
            _config.TeaPower = Math.Max(0, _config.TeaPower - cost);
            SaveConfig();
            UpdateTeaButtonVisual();
            RedrawPixelSprite(0.0);
            return true;
        }

        public void FeedHotTea()
        {
            bool wasOnStrike = (_config.TeaPower <= 0);
            _lastActivityUtc = DateTime.UtcNow;
            _config.TeaFedCount++;
            _config.TeaPower = Math.Min(PetConfig.MAX_TEA_POWER, _config.TeaPower + PetConfig.TEA_PER_CUP);
            SaveConfig();
            UpdateTeaButtonVisual();
            _jellyScaleX = 1.22;
            _jellyScaleY = 0.82;
            EnterReadyState(8);
            RedrawPixelSprite(0.0);
            string msg = wasOnStrike
                ? T(string.Format("吨吨吨~ 救命{0}到账！灵魂归位复工啦！{1}: {2}/{3} 点（第 {4} 杯）✨", DrinkZh(), ResNameZh(), _config.TeaPower, PetConfig.MAX_TEA_POWER, _config.TeaFedCount),
                    string.Format("Gulp gulp~ Life-saving {0} arrived! Back to work! {1}: {2}/{3} pts (Cup #{4}) ✨", DrinkEn(), ResNameEn(), _config.TeaPower, PetConfig.MAX_TEA_POWER, _config.TeaFedCount))
                : T(string.Format("吨吨吨~ 喝下第 {0} 杯{1}（+{2} {3}）！当前{3}: {4}/{5} 点（约 {6:0.0} 杯）☕", _config.TeaFedCount, DrinkZh(), PetConfig.TEA_PER_CUP, ResNameZh(), _config.TeaPower, PetConfig.MAX_TEA_POWER, _config.TeaPower / 10.0),
                    string.Format("Sipped cup #{0} of {1} (+{2} {3})! Remaining: {4}/{5} pts ({6:0.0} cups) ☕", _config.TeaFedCount, DrinkEn(), PetConfig.TEA_PER_CUP, ResNameEn(), _config.TeaPower, PetConfig.MAX_TEA_POWER, _config.TeaPower / 10.0));
            ShowBubble(
                T("☕ 喂一杯" + DrinkZh() + " (+10 " + ResNameZh() + ")", "☕ Fed " + (IsAgyTheme() ? "Coffee" : "Warm Tea") + " (+10 " + ResNameEn() + ")"),
                msg, 18);
        }

        private void CyclePoseMode()
        {
            string[] modes = new[] { "auto", "thinking", "coding", "geek", "ready", "blocked", "nap", "idle" };
            bool agyTheme = IsAgyTheme();
            string[] namesZh = new[] {
                "⚡ 自动随状态实时联动", "🤔 托腮多指思考形态", "👓 环绕全息屏狂敲代码", agyTheme ? "🧱 戴工程帽搭积木城堡 & 黑板公式分析" : "🔬 戴工程帽调光路 & 示波器",
                "🏆 撒星星举奖杯庆祝", "👻 冒黑烟灵魂出窍掀翻键盘", "💤 趴在休眠舱呼呼打盹", agyTheme ? "☕ 现磨咖啡摸鱼待机" : "🍵 佛系泡茶待机"
            };
            string[] namesEn = new[] {
                "⚡ Auto-Sync Live State", "🤔 Chin-Stroking Thinking Pose", "👓 Holo-Screens Coding", agyTheme ? "🧱 Castle Blocks & Chalkboard Analysis" : "🔬 Geek Lab Oscilloscope & Optics",
                "🏆 Victory Trophy & Stars", "👻 Smoke & Table Flip Strike", "💤 Cozy Nap Zzz", agyTheme ? "☕ Chill Coffee Idle" : "🍵 Chill Tea Idle"
            };
            int idx = Array.IndexOf(modes, (_config.ManualModeLock ?? "auto").ToLowerInvariant());
            int next = (idx + 1) % modes.Length;
            _config.ManualModeLock = modes[next];
            SaveConfig();
            _jellyScaleX = 1.15;
            _jellyScaleY = 0.88;
            RedrawPixelSprite(0.0);
            ShowBubble(T("🔬 休眠舱姿态切换", "🔬 Pose Switched"),
                       T("当前姿态：" + namesZh[next], "Current Pose: " + namesEn[next]), 12);
        }

        private void TogglePomodoro()
        {
            if (_pomodoroActive)
            {
                _pomodoroActive = false;
                _pomoBtn.Content = T("🍅钟", "🍅Pomo");
                ShowBubble(T("🍅 番茄钟已暂停", "🍅 Pomodoro Paused"), T("随时点我重新开启专注计时~", "Click anytime to resume your focus timer~"), 5);
            }
            else
            {
                _pomodoroActive = true;
                _pomodoroEndUtc = DateTime.UtcNow.AddMinutes(Math.Max(1, _config.PomodoroMinutes));
                _pomoBtn.Content = "🍅" + _config.PomodoroMinutes + "m";
                ShowBubble(T("🍅 极客番茄钟启动", "🍅 Pomodoro Started"),
                           T("已开启 " + _config.PomodoroMinutes + " 分钟专注倒计时（底座绿色能量槽已点亮）！",
                             _config.PomodoroMinutes + "-minute focus timer active (green base bar lit)!"), 6);
            }
        }

        private void ToggleChatBox()
        {
            if (_chatInputPanel.Visibility == Visibility.Visible)
                _chatInputPanel.Visibility = Visibility.Collapsed;
            else
            {
                _chatInputPanel.Visibility = Visibility.Visible;
                _chatInputBox.Focus();
            }
        }

        private void SubmitInlineChat()
        {
            string prompt = (_chatInputBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(prompt)) return;
            _chatInputBox.Text = "";
            _chatInputPanel.Visibility = Visibility.Collapsed;

            string lower = prompt.ToLowerInvariant();
            if (lower == "/compact") { TriggerMemoryAction("compact"); return; }
            if (lower == "/explore") { TriggerMemoryAction("explore"); return; }
            if (lower == "/memory") { TriggerMemoryAction("memory_status"); return; }
            if (lower == "/clear") { TriggerMemoryAction("clear_memory"); return; }

            if (!TryConsumeTeaPower(5, "聊天问答", "Chat Q&A")) return;

            _liveAgentState = PetState.Thinking;
            RedrawPixelSprite(0.0);
            ShowBubble(
                T(string.Format("🤔 正在托腮思考 (-5{0} | 剩{1})", ResUnitZh(), _config.TeaPower),
                  string.Format("🤔 Thinking (-5 {0} | Left {1})", ResNameEn(), _config.TeaPower)),
                T("正在动脑筋解答：「" + prompt + "」...", "Thinking about: \"" + prompt + "\"..."), 35);
            LaunchAgyAiBridgeAsync("chat", prompt, _lastExternalWindowTitle, _lastExternalProcessName, false, 5);
        }

        public void TriggerMemoryAction(string mode)
        {
            _lastActivityUtc = DateTime.UtcNow;
            int cost = 0;
            if (mode == "explore")
            {
                cost = 12;
                if (!TryConsumeTeaPower(cost, "自主探索整理资料圈", "Workspace Exploration")) return;
                _liveAgentState = PetState.GeekLab;
                RedrawPixelSprite(0.0);
                ShowBubble(
                    T(string.Format("🧭 正在自主探索资料圈 (-12{0} | 剩{1})", ResUnitZh(), _config.TeaPower),
                      string.Format("🧭 Exploring Workspace (-12 {0} | Left {1})", ResNameEn(), _config.TeaPower)),
                    T("正自己去翻阅感兴趣的文件，归纳更新《资料圈手账》...", "Browsing your workspace folders to update my Knowledge Notebook..."), 40);
            }
            else if (mode == "compact")
            {
                cost = 4;
                if (!TryConsumeTeaPower(cost, "/compact 记忆压缩", "/compact Context Compression")) return;
                _liveAgentState = PetState.Thinking;
                RedrawPixelSprite(0.0);
                ShowBubble(
                    T(string.Format("🤔 正在托腮压缩记忆 (-4{0} | 剩{1})", ResUnitZh(), _config.TeaPower),
                      string.Format("🤔 Compacting Memory (-4 {0} | Left {1})", ResNameEn(), _config.TeaPower)),
                    T("正在将近期看屏吐槽与对话记录提炼压缩为核心长期记忆...", "Distilling recent chats and screen notes into compact memory..."), 35);
            }
            LaunchAgyAiBridgeAsync(mode, "", _lastExternalWindowTitle, _lastExternalProcessName, false, cost);
        }

        public void TriggerScreenRoast()
        {
            _lastActivityUtc = DateTime.UtcNow;
            if (!TryConsumeTeaPower(8, "看屏锐评", "Screen Roast")) return;

            TrackExternalForegroundWindowFast();
            string winTitle = _lastExternalWindowTitle;
            string procName = _lastExternalProcessName;

            if (string.Equals(_config.RoastEngine, "local_fast", StringComparison.OrdinalIgnoreCase))
            {
                _liveAgentState = PetState.GeekLab;
                RedrawPixelSprite(0.0);
                ShowBubble(
                    T(string.Format("👀 窗口观察 [剩{0}{1}]", _config.TeaPower, ResUnitZh()),
                      string.Format("👀 Window Watch [{0} {1}]", ResNameEn(), _config.TeaPower)),
                    T("瞅见你正在「" + winTitle + "」(" + procName + ") 里忙活呢~",
                      "Spotted you working in \"" + winTitle + "\" (" + procName + ")~"), GetAiBubbleStaySec());
                return;
            }

            _liveAgentState = PetState.Thinking;
            RedrawPixelSprite(0.0);
            ShowBubble(
                T(string.Format("🤔 正在看屏思考锐评 (-8{0} | 剩{1})", ResUnitZh(), _config.TeaPower),
                  string.Format("🤔 Inspecting Screen (-8 {0} | Left {1})", ResNameEn(), _config.TeaPower)),
                T("已在后台截屏（焦点：「" + (winTitle.Length > 18 ? winTitle.Substring(0, 18) + "..." : winTitle) + "」），正结合记忆思考...",
                  "Captured screen (focus: \"" + (winTitle.Length > 18 ? winTitle.Substring(0, 18) + "..." : winTitle) + "\"), thinking with memory..."), 35);

            LaunchAgyAiBridgeAsync("roast", "", winTitle, procName, true, 8);
        }

        private static void CaptureScreenToPng(string outPath)
        {
            try
            {
                int sw = (int)SystemParameters.PrimaryScreenWidth;
                int sh = (int)SystemParameters.PrimaryScreenHeight;
                using (var fullBmp = new Bitmap(sw, sh, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                {
                    using (var g = Graphics.FromImage(fullBmp))
                    {
                        g.CopyFromScreen(0, 0, 0, 0, new System.Drawing.Size(sw, sh), CopyPixelOperation.SourceCopy);
                    }
                    int targetW = Math.Min(1280, sw);
                    int targetH = (int)Math.Round(sh * (targetW / (double)sw));
                    using (var scaled = new Bitmap(fullBmp, new System.Drawing.Size(targetW, targetH)))
                    {
                        scaled.Save(outPath, ImageFormat.Png);
                    }
                }
            }
            catch { }
        }

        private void LaunchAgyAiBridgeAsync(string mode, string prompt, string winTitle, string procName, bool captureScreen, int teaCostThisTurn = 0)
        {
            if (mode != "memory_status" && mode != "clear_memory")
            {
                _petBridgeInFlight = true;
                _petBridgeStartUtc = DateTime.UtcNow;
            }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    string shotPath = "";
                    if (captureScreen)
                    {
                        shotPath = System.IO.Path.Combine(EnvPaths.GetTempDir(), "latest_screen.png");
                        CaptureScreenToPng(shotPath);
                    }

                    string nodeExe = EnvPaths.GetNodeExe();
                    string scriptPath = System.IO.Path.Combine(EnvPaths.GetPluginRoot(), "scripts", "agy-ai-bridge.mjs");
                    if (!File.Exists(scriptPath))
                    {
                        _petBridgeInFlight = false;
                        return;
                    }

                    string selectedModel = _config.VisionModel;
                    if (string.Equals(mode, "chat", StringComparison.OrdinalIgnoreCase))
                        selectedModel = _config.ChatModel;
                    else if (string.Equals(mode, "explore", StringComparison.OrdinalIgnoreCase) || string.Equals(mode, "compact", StringComparison.OrdinalIgnoreCase))
                        selectedModel = _config.ExploreModel;
                    if (string.IsNullOrWhiteSpace(selectedModel))
                        selectedModel = "gemini-4-hydrogen-low";

                    string reqFile = System.IO.Path.Combine(EnvPaths.GetTempDir(), "ai-request.json");
                    var ser = new JavaScriptSerializer();
                    File.WriteAllText(reqFile, ser.Serialize(new
                    {
                        mode = mode,
                        petName = string.IsNullOrWhiteSpace(_config.PetName) ? "antigravity_pet" : _config.PetName.Trim(),
                        customPersona = (_config.CustomPersona ?? "").Trim(),
                        language = string.IsNullOrWhiteSpace(_config.Language) ? "zh" : _config.Language,
                        activeSkin = string.IsNullOrWhiteSpace(_config.ActiveSkin) ? "antigravity" : _config.ActiveSkin,
                        prompt = prompt,
                        windowTitle = winTitle,
                        processName = procName,
                        imagePath = shotPath,
                        roastEngine = _config.RoastEngine,
                        agyModelTier = selectedModel,
                        visionModel = _config.VisionModel,
                        chatModel = _config.ChatModel,
                        exploreModel = _config.ExploreModel,
                        ephemeralCleanupMode = string.IsNullOrWhiteSpace(_config.EphemeralCleanupMode) ? "archive" : _config.EphemeralCleanupMode,
                        compactThreshold = _config.CompactThreshold > 0 ? _config.CompactThreshold : 6,
                        knowledgeRoots = _config.KnowledgeRoots,
                        teaPower = _config.TeaPower,
                        maxTeaPower = PetConfig.MAX_TEA_POWER,
                        teaFedCount = _config.TeaFedCount,
                        teaCostThisTurn = teaCostThisTurn,
                        completedTasksCount = _config.CompletedTasksCount,
                        toolCallsCount = _config.ToolCallsCount,
                        customApiUrl = _config.CustomApiUrl,
                        customApiKey = _config.CustomApiKey,
                        customApiModel = _config.CustomApiModel
                    }), new UTF8Encoding(false));

                    var proc = Process.Start(new ProcessStartInfo
                    {
                        FileName = nodeExe,
                        Arguments = "\"" + scriptPath + "\" \"" + reqFile + "\"",
                        WorkingDirectory = EnvPaths.GetPluginRoot(),
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden
                    });
                    if (proc == null) _petBridgeInFlight = false;
                }
                catch { _petBridgeInFlight = false; }
            });
        }

        private void OpenSettingsWindow()
        {
            if (_isSettingsOpen) return;
            _isSettingsOpen = true;
            try
            {
                // 打开控制台时短暂取消主桌宠置顶，确保居中弹出的控制台永远在最前方且绝不出现在桌宠身后！
                Topmost = false;
                var win = new RetroSettingsWindow(this, _config);
                win.ShowDialog();
            }
            finally
            {
                _isSettingsOpen = false;
                Topmost = _config.Topmost;
            }
        }

        public void CycleIdleEntertainment()
        {
            _idleActivityIndex = (_idleActivityIndex + 1) % 5;
            _nextIdleActivitySwitchUtc = DateTime.UtcNow.AddSeconds(35);
            _liveAgentState = PetState.Idle;
            _jellyScaleX = 1.15;
            _jellyScaleY = 0.88;
            RedrawPixelSprite(0.0);
            string[] actZh = new[] {
                IsAgyTheme() ? "☕ 端着现磨拉花咖啡悠闲摸鱼" : "🍵 捧着白瓷茶杯悠闲品茗",
                "🧊 飞速翻转三阶彩色魔方",
                "🍲 支起红汤铜锅偷涮小火锅",
                "🎧 戴上复古耳机听歌晃脑 ♪",
                "🎮 掏出复古掌机摸鱼通关"
            };
            string[] actEn = new[] {
                IsAgyTheme() ? "☕ Sipping freshly brewed coffee" : "🍵 Sipping warm porcelain cup tea",
                "🧊 Speed-solving a Rubik's cube",
                "🍲 Simmering a cyber hotpot",
                "🎧 Vibing with retro headphones ♪",
                "🎮 Playing retro handheld console"
            };
            ShowBubble(T("🎮 待机自娱自乐切换", "🎮 Idle Activity Switched"),
                       T("开始：" + actZh[_idleActivityIndex], "Now doing: " + actEn[_idleActivityIndex]), 14);
        }

        public void CycleSeasonOutfit()
        {
            string[] outfits = new[] { "winter", "summer", "auto", "none" };
            string[] namesZh = new[] {
                "🧣 冬日暖绒毛线帽 + 红围脖 + 飘雪",
                "🕶️ 夏日酷炫反光黑超墨镜",
                "🍂 按月份自动换装",
                "✨ 清爽原味造型"
            };
            string[] namesEn = new[] {
                "🧣 Winter Beanie + Scarf + Snowflakes",
                "🕶️ Summer Reflective Sunglasses",
                "🍂 Auto by Month",
                "✨ Clean Default Look"
            };
            int idx = Array.IndexOf(outfits, (_config.SeasonOutfit ?? "winter").ToLowerInvariant());
            int next = (idx + 1) % outfits.Length;
            _config.SeasonOutfit = outfits[next];
            SaveConfig();
            _jellyScaleX = 1.16;
            _jellyScaleY = 0.86;
            RedrawPixelSprite(0.0);
            ShowBubble(T("🧣 休眠舱换装完毕", "🧣 Outfit Updated"),
                       T("已换上：" + namesZh[next], "Equipped: " + namesEn[next]), 14);
        }

        private void OpenContextMenu()
        {
            var menu = new ContextMenu
            {
                FontFamily = IsAgyTheme() ? AuroraTheme.AgyFont : AuroraTheme.TeaFont
            };
            AddMenuItem(menu, T("👀 立即看屏锐评", "👀 Screen Vision Roast"), (s, e) => TriggerScreenRoast());
            AddMenuItem(menu, T("📡 打开/收起多项目实时进程监控屏", "📡 Toggle Multi-Project Live Monitor"), (s, e) => ToggleMonitorWindow());
            AddMenuItem(menu, T("🧣 切换冬夏穿搭 (毛线帽围脖 / 墨镜)", "🧣 Cycle Seasonal Outfit (Hat / Shades)"), (s, e) => CycleSeasonOutfit());
            AddMenuItem(menu, T("🎮 切换待机娱乐活动 (魔方/火锅/听歌/掌机)", "🎮 Cycle Idle Mini-Activity"), (s, e) => CycleIdleEntertainment());
            AddMenuItem(menu, _config.AutoRoam ? T("🛸 暂停屏幕自由漫游溜达", "🛸 Pause Screen Roaming") : T("🛸 开启屏幕自由漫游溜达", "🛸 Resume Screen Roaming"), (s, e) => { _config.AutoRoam = !_config.AutoRoam; SaveConfig(); });
            AddMenuItem(menu, T("🧭 自主探索整理《资料圈手账》", "🧭 Autonomous Workspace Explore"), (s, e) => TriggerMemoryAction("explore"));
            AddMenuItem(menu, T("🗜️ 立即运行 /compact 压缩记忆", "🗜️ Run /compact Memory Compression"), (s, e) => TriggerMemoryAction("compact"));
            AddMenuItem(menu, T("🧠 查看当前会话记忆与手账统计", "🧠 View Memory & Notebook Status"), (s, e) => TriggerMemoryAction("memory_status"));
            AddMenuItem(menu, T("💬 打开连续上下文聊天框", "💬 Open Context Chat Box"), (s, e) => ToggleChatBox());
            AddMenuItem(menu, T("☕ 喂一杯" + DrinkZh() + " (+10 " + ResNameZh() + ")", "☕ Feed " + (IsAgyTheme() ? "Coffee" : "Warm Tea") + " (+10 " + ResNameEn() + ")"), (s, e) => FeedHotTea());
            AddMenuItem(menu, T("🔬 切换动作姿态", "🔬 Cycle Pod Pose"), (s, e) => CyclePoseMode());
            AddMenuItem(menu, _pomodoroActive ? T("🍅 停止番茄钟", "🍅 Stop Pomodoro") : T("🍅 开启 25 分钟番茄钟", "🍅 Start 25m Pomodoro"), (s, e) => TogglePomodoro());
            menu.Items.Add(new Separator());
            AddMenuItem(menu, T("⚙️ 打开控制台 (切换形象/上传PNG/双语)", "⚙️ Control Panel (Skins / Upload / Language)"), (s, e) => OpenSettingsWindow());
            AddMenuItem(menu, T("🙈 隐藏休眠舱 (Win + Alt + P 唤回)", "🙈 Hide Pet (Win + Alt + P)"), (s, e) =>
            {
                if (_memoryWindow != null && _memoryWindow.IsVisible) _memoryWindow.Hide();
                if (_monitorWindow != null && _monitorWindow.IsVisible) _monitorWindow.Hide();
                Hide();
            });
            AddMenuItem(menu, T("❌ 退出桌面宠物", "❌ Quit Pet"), (s, e) => Close());
            menu.IsOpen = true;
        }

        private static void AddMenuItem(ContextMenu menu, string header, RoutedEventHandler handler)
        {
            var item = new MenuItem { Header = header };
            item.Click += handler;
            menu.Items.Add(item);
        }

        public void ShowBubble(string title, string body, int autoHideSec = 10)
        {
            if (string.Equals(_config.BubbleMode, "off", StringComparison.OrdinalIgnoreCase)) return;
            string fallbackName = string.IsNullOrWhiteSpace(_config.PetName) ? "antigravity_pet" : _config.PetName.Trim();
            _bubbleTitleText.Text = string.IsNullOrWhiteSpace(title) ? ("🚀 " + fallbackName) : title;
            _bubbleBodyText.Text = body ?? "";
            _bubbleBorder.Visibility = Visibility.Visible;
            if (_bubbleHideTimer != null)
            {
                _bubbleHideTimer.Stop();
                if (autoHideSec > 0)
                {
                    _bubbleHideTimer.Interval = TimeSpan.FromSeconds(autoHideSec);
                    _bubbleHideTimer.Start();
                }
            }
        }

        private void RepositionMemoryWindow()
        {
            if (_memoryWindow == null || _memoryWindow.IsDisposedWindow) return;
            double winW = ActualWidth > 0 ? ActualWidth : Width;
            double podW = (_petImage != null && _petImage.ActualWidth > 0) ? _petImage.ActualWidth : (_petImage != null ? _petImage.Width : winW);
            double podH = (_petImage != null && _petImage.ActualHeight > 0) ? _petImage.ActualHeight : (_petImage != null ? _petImage.Height : 144);
            double bubbleH = _bubbleRow != null ? (_bubbleRow.ActualHeight > 0 ? _bubbleRow.ActualHeight : _bubbleRow.Height.Value) : 126;

            double podCenterX = Left + winW / 2.0;
            double podLeft = podCenterX - podW / 2.0;
            double podRight = podCenterX + podW / 2.0;
            double podCenterY = Top + bubbleH + podH / 2.0;
            _memoryWindow.RepositionNearPet(podLeft, podRight, podCenterY);
        }

        public void ShowMemoryPanel(string title, string body)
        {
            if (_memoryWindow == null || _memoryWindow.IsDisposedWindow)
            {
                _memoryWindow = new MemoryStatusWindow(this);
                _memoryWindow.Closed += (s, e) => { _memoryWindow = null; };
            }
            _memoryWindow.Topmost = _config.Topmost;
            if (IsVisible && _memoryWindow.Owner != this) _memoryWindow.Owner = this;
            _memoryWindow.ApplyTheme(IsAgyTheme(), _config.Language);
            _memoryWindow.UpdateContent(title, body);
            RepositionMemoryWindow();
            _memoryWindow.Show();
            RepositionMemoryWindow();
            _memoryWindow.Activate();
        }

        public void RepositionMonitorWindow()
        {
            if (_monitorWindow == null || _monitorWindow.IsDisposedWindow || _monitorWindow.IsUserPinned) return;
            double winW = ActualWidth > 0 ? ActualWidth : Width;
            double podW = (_petImage != null && _petImage.ActualWidth > 0) ? _petImage.ActualWidth : (_petImage != null ? _petImage.Width : winW);
            double podH = (_petImage != null && _petImage.ActualHeight > 0) ? _petImage.ActualHeight : (_petImage != null ? _petImage.Height : 144);
            double bubbleH = _bubbleRow != null ? (_bubbleRow.ActualHeight > 0 ? _bubbleRow.ActualHeight : _bubbleRow.Height.Value) : 126;

            double podCenterX = Left + winW / 2.0;
            double podLeft = podCenterX - podW / 2.0;
            double podRight = podCenterX + podW / 2.0;
            double podCenterY = Top + bubbleH + podH / 2.0;
            _monitorWindow.RepositionNearPet(podLeft, podRight, podCenterY);
        }

        public void ShowMonitorWindow(bool activate)
        {
            if (_monitorWindow == null || _monitorWindow.IsDisposedWindow)
            {
                _monitorWindow = new ProjectMonitorWindow(this);
                _monitorWindow.Closed += (s, e) => { _monitorWindow = null; };
            }
            _monitorWindow.Topmost = _config.Topmost;
            if (IsVisible && _monitorWindow.Owner != this) _monitorWindow.Owner = this;
            _monitorWindow.SyncPrefs(_config.MonitorAlertOnError, _config.AutoOpenMonitorOnMultiProject, _config.MonitorAutoHideIdleMin);
            _monitorWindow.ApplyTheme(IsAgyTheme(), _config.Language);
            if (_lastMonitorSnapshot != null) _monitorWindow.RenderSnapshot(_lastMonitorSnapshot);
            if (!_monitorWindow.IsUserPinned) RepositionMonitorWindow();
            _monitorWindow.Show();
            if (!_monitorWindow.IsUserPinned) RepositionMonitorWindow();
            if (activate) _monitorWindow.Activate();
            PollMultiProjectMonitorIfDue(true);
        }

        public void ToggleMonitorWindow()
        {
            if (_monitorWindow != null && !_monitorWindow.IsDisposedWindow && _monitorWindow.IsVisible)
            {
                OnMonitorManuallyDismissed();
                _monitorWindow.Hide();
            }
            else
            {
                _monitorDismissedForMulti = false;
                ShowMonitorWindow(true);
            }
        }

        public void OnMonitorManuallyDismissed()
        {
            if (_runningProjectsCount >= 2) _monitorDismissedForMulti = true;
        }

        public void UpdateMonitorPrefs(bool alertOnError, bool autoMulti, int autoHideIdleMin)
        {
            _config.MonitorAlertOnError = alertOnError;
            _config.AutoOpenMonitorOnMultiProject = autoMulti;
            if (_config.MonitorAutoHideIdleMin != autoHideIdleMin)
            {
                _config.MonitorAutoHideIdleMin = Math.Max(0, autoHideIdleMin);
                _showHiddenIdleOverride = false;
            }
            SaveConfig();
            RefreshMonitorDisplayFromRaw();
        }

        internal void DismissMonitorItem(ProjectSessionItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.ConvId)) return;
            if (item.Severity == "idle")
            {
                _dismissedConvState[item.ConvId] = item.LastUpdateUtc > DateTime.MinValue ? item.LastUpdateUtc : DateTime.UtcNow;
            }
            else if (!string.IsNullOrEmpty(item.ErrorFingerprint))
            {
                _dismissedErrorFps[item.ConvId] = item.ErrorFingerprint;
            }
            RefreshMonitorDisplayFromRaw();
        }

        public void ClearAllCompletedMonitorItems()
        {
            if (_lastRawMonitorSnapshot != null)
            {
                for (int i = 0; i < _lastRawMonitorSnapshot.Items.Count; i++)
                {
                    var it = _lastRawMonitorSnapshot.Items[i];
                    if (it.Severity == "idle")
                    {
                        _dismissedConvState[it.ConvId] = it.LastUpdateUtc > DateTime.MinValue ? it.LastUpdateUtc : DateTime.UtcNow;
                    }
                }
            }
            _showHiddenIdleOverride = false;
            RefreshMonitorDisplayFromRaw();
        }

        public void RestoreHiddenMonitorItems()
        {
            _dismissedConvState.Clear();
            _dismissedErrorFps.Clear();
            _showHiddenIdleOverride = true;
            RefreshMonitorDisplayFromRaw();
        }

        private ProjectMonitorSnapshot BuildFilteredMonitorSnapshot(ProjectMonitorSnapshot raw)
        {
            if (raw == null) return null;
            var filtered = new ProjectMonitorSnapshot
            {
                Connected = raw.Connected,
                StatusMessage = raw.StatusMessage,
                FetchedAtUtc = raw.FetchedAtUtc
            };
            int autoHideMin = _config != null ? _config.MonitorAutoHideIdleMin : 5;
            DateTime nowUtc = DateTime.UtcNow;
            int hiddenIdle = 0;

            for (int i = 0; i < raw.Items.Count; i++)
            {
                var it = raw.Items[i];
                if (it.Severity == "idle")
                {
                    DateTime disUtc;
                    if (_dismissedConvState.TryGetValue(it.ConvId, out disUtc))
                    {
                        if (it.LastUpdateUtc <= disUtc.AddSeconds(2))
                        {
                            hiddenIdle++;
                            continue;
                        }
                        else
                        {
                            _dismissedConvState.Remove(it.ConvId);
                        }
                    }
                    if (!_showHiddenIdleOverride && autoHideMin > 0)
                    {
                        DateTime refUtc = it.LatestActivityUtc > DateTime.MinValue ? it.LatestActivityUtc : it.LastUpdateUtc;
                        if (refUtc > DateTime.MinValue && (nowUtc - refUtc).TotalMinutes >= autoHideMin)
                        {
                            hiddenIdle++;
                            continue;
                        }
                    }
                }
                else if (it.Severity == "error_model" || it.Severity == "error_api")
                {
                    string disFp;
                    if (!string.IsNullOrEmpty(it.ErrorFingerprint)
                        && _dismissedErrorFps.TryGetValue(it.ConvId, out disFp)
                        && string.Equals(disFp, it.ErrorFingerprint, StringComparison.Ordinal))
                    {
                        hiddenIdle++;
                        continue;
                    }
                }

                filtered.Items.Add(it);
                if (it.Severity == "error_model" || it.Severity == "error_api" || it.Severity == "error_retry")
                    filtered.ErrorCount++;
                if (string.Equals(it.RunState, "RUN_STATE_RUNNING", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(it.RunState, "RUN_STATE_CANCELLING", StringComparison.OrdinalIgnoreCase))
                    filtered.RunningCount++;
                if (it.Severity == "stalled")
                    filtered.StalledCount++;
            }

            filtered.HiddenIdleCount = hiddenIdle;
            return filtered;
        }

        private void RefreshMonitorDisplayFromRaw()
        {
            if (_lastRawMonitorSnapshot == null) return;
            var filtered = BuildFilteredMonitorSnapshot(_lastRawMonitorSnapshot);
            _lastMonitorSnapshot = filtered;
            _runningProjectsCount = filtered.RunningCount;
            _errorProjectsCount = filtered.ErrorCount;
            UpdateMonitorButtonVisual();
            if (_monitorWindow != null && !_monitorWindow.IsDisposedWindow && _monitorWindow.IsVisible)
            {
                _monitorWindow.RenderSnapshot(filtered);
                if (!_monitorWindow.IsUserPinned) RepositionMonitorWindow();
            }
        }

        public void TriggerMonitorRefreshNow()
        {
            PollMultiProjectMonitorIfDue(true);
        }

        private void PollMultiProjectMonitorIfDue(bool force)
        {
            if (_monitorPollInFlight) return;
            bool monVisible = _monitorWindow != null && !_monitorWindow.IsDisposedWindow && _monitorWindow.IsVisible;
            double minSec = force ? 1.5 : (monVisible ? 5.0 : 12.0);
            if ((DateTime.UtcNow - _lastMonitorPollUtc).TotalSeconds < minSec) return;

            _monitorPollInFlight = true;
            _lastMonitorPollUtc = DateTime.UtcNow;
            string lang = _config != null ? _config.Language : "zh";
            ThreadPool.QueueUserWorkItem(_ =>
            {
                ProjectMonitorSnapshot snap = null;
                try
                {
                    snap = AntigravityMonitorService.FetchLiveSnapshot(lang);
                }
                catch { }
                finally { _monitorPollInFlight = false; }

                if (snap == null) return;
                Dispatcher.BeginInvoke(new Action(() => HandleMonitorSnapshot(snap)));
            });
        }

        private void HandleMonitorSnapshot(ProjectMonitorSnapshot snap)
        {
            _lastRawMonitorSnapshot = snap;
            var filtered = BuildFilteredMonitorSnapshot(snap);
            _lastMonitorSnapshot = filtered;
            _runningProjectsCount = filtered.RunningCount;
            _errorProjectsCount = filtered.ErrorCount;
            if (_runningProjectsCount < 2) _monitorDismissedForMulti = false;
            UpdateMonitorButtonVisual();

            // 探测新增的模型不可用 / 异常报错（仅针对近 10 分钟内更新的会话，避免启动时对历史旧错误报警）
            ProjectSessionItem newlyErrored = null;
            DateTime nowUtc = DateTime.UtcNow;
            for (int i = 0; i < filtered.Items.Count; i++)
            {
                var it = filtered.Items[i];
                if (string.IsNullOrEmpty(it.ErrorFingerprint)) continue;
                bool isRecent = it.LatestActivityUtc > DateTime.MinValue && (nowUtc - it.LatestActivityUtc).TotalMinutes <= 10.0;
                if (!isRecent) continue;
                string prevFp;
                if (!_notifiedErrorKeys.TryGetValue(it.ConvId, out prevFp) || !string.Equals(prevFp, it.ErrorFingerprint, StringComparison.Ordinal))
                {
                    _notifiedErrorKeys[it.ConvId] = it.ErrorFingerprint;
                    if (newlyErrored == null) newlyErrored = it;
                }
            }

            if (newlyErrored != null && _config.MonitorAlertOnError)
            {
                bool isModelErr = newlyErrored.Severity == "error_model";
                ShowBubble(
                    isModelErr
                        ? T("🚨 模型不可用/额度告警", "🚨 Model Unavailable Alert")
                        : T("🚨 项目对话异常中断", "🚨 Project Conversation Error"),
                    string.Format("【{0}】\n{1}", newlyErrored.Title, newlyErrored.Detail),
                    35);
                if (_monitorWindow == null || _monitorWindow.IsDisposedWindow || !_monitorWindow.IsVisible)
                {
                    ShowMonitorWindow(false);
                }
            }
            else if (_config.AutoOpenMonitorOnMultiProject && filtered.RunningCount >= 2 && !_monitorDismissedForMulti
                && (_monitorWindow == null || _monitorWindow.IsDisposedWindow || !_monitorWindow.IsVisible))
            {
                ShowMonitorWindow(false);
            }

            if (_monitorWindow != null && !_monitorWindow.IsDisposedWindow && _monitorWindow.IsVisible)
            {
                _monitorWindow.RenderSnapshot(filtered);
                if (!_monitorWindow.IsUserPinned) RepositionMonitorWindow();
            }
        }

        private void UpdateWindowSizeForScale()
        {
            double s = Math.Max(0.6, Math.Min(2.2, _config.Scale));
            double imgW = Math.Round(PixelCanvas.W * 1.8 * s);
            double imgH = Math.Round(PixelCanvas.H * 1.8 * s);
            double bScale = Math.Max(0.75, Math.Min(1.55, s));
            double uiScale = Math.Max(0.82, Math.Min(1.22, s));

            bool keepBottomAnchor = IsLoaded && Width > 0 && Height > 0;
            double oldCx = Left + Width / 2.0;
            double oldBottom = Top + Height;

            if (_petImage != null)
            {
                _petImage.Width = imgW;
                _petImage.Height = imgH;
                _petImage.Margin = new Thickness(Math.Round(4 * s), Math.Round(4 * s), Math.Round(4 * s), 0);
            }
            if (_bubbleBorder != null)
            {
                _bubbleBorder.MaxWidth = Math.Round(215 * bScale);
                _bubbleBorder.Padding = new Thickness(Math.Round(9 * bScale), Math.Round(5 * bScale), Math.Round(9 * bScale), Math.Round(5 * bScale));
                _bubbleBorder.CornerRadius = new CornerRadius(Math.Round(8 * bScale));
            }
            if (_bubbleTitleText != null) _bubbleTitleText.FontSize = Math.Round(9.5 * bScale, 1);
            if (_bubbleBodyText != null) _bubbleBodyText.FontSize = Math.Round(11.0 * bScale, 1);

            double bubbleReserveH = Math.Round(126 * bScale);
            if (_bubbleRow != null) _bubbleRow.Height = new GridLength(bubbleReserveH);
            if (_bubbleScroll != null) _bubbleScroll.MaxHeight = Math.Max(54, bubbleReserveH - Math.Round(34 * bScale));

            if (_hoverBar != null)
            {
                _hoverBar.LayoutTransform = new ScaleTransform(uiScale, uiScale);
            }
            if (_chatInputPanel != null)
            {
                _chatInputPanel.LayoutTransform = new ScaleTransform(uiScale, uiScale);
                _chatInputPanel.Width = Math.Round(Math.Max(150, Math.Min(250, imgW + 16)));
            }

            double bubbleMaxW = _bubbleBorder != null ? _bubbleBorder.MaxWidth + 14 : 225;
            double newW = Math.Max(Math.Ceiling(imgW + 12 * s), Math.Ceiling(Math.Max(bubbleMaxW, 165 * uiScale)));
            double hoverAndChatReserve = Math.Round(74 * uiScale);
            double newH = bubbleReserveH + Math.Ceiling(imgH + 6 * s) + hoverAndChatReserve;

            Width = newW;
            Height = newH;

            if (keepBottomAnchor)
            {
                var wa = SystemParameters.WorkArea;
                Left = Math.Max(wa.Left + 4, Math.Min(wa.Right - newW - 4, oldCx - newW / 2.0));
                Top = Math.Max(wa.Top + 4, Math.Min(wa.Bottom - newH - 4, oldBottom - newH));
            }
            if (_memoryWindow != null && _memoryWindow.IsVisible) RepositionMemoryWindow();
            if (_monitorWindow != null && _monitorWindow.IsVisible && !_monitorWindow.IsUserPinned) RepositionMonitorWindow();
        }

        public void ApplyConfigChanges()
        {
            Topmost = _config.Topmost;
            RefreshUiLanguage();
            UpdateWindowSizeForScale();
            RedrawPixelSprite(0.0);
            SaveConfig();
            if (_memoryWindow != null && !_memoryWindow.IsDisposedWindow)
            {
                _memoryWindow.Topmost = _config.Topmost;
                if (_memoryWindow.IsVisible) RepositionMemoryWindow();
            }
            if (_monitorWindow != null && !_monitorWindow.IsDisposedWindow)
            {
                _monitorWindow.Topmost = _config.Topmost;
                if (_monitorWindow.IsVisible && !_monitorWindow.IsUserPinned) RepositionMonitorWindow();
            }
            ShowBubble(
                T("⚙️ 设置已保存", "⚙️ Settings Saved"),
                T(string.Format("形象: {0} | 看屏: {1}", _config.ActiveSkin, _config.VisionModel),
                  string.Format("Skin: {0} | Vision: {1}", _config.ActiveSkin, _config.VisionModel)),
                6);
        }

        private void RestorePosition()
        {
            double sw = SystemParameters.WorkArea.Width;
            double sh = SystemParameters.WorkArea.Height;
            if (_config.Left >= 0 && _config.Top >= 0 && _config.Left < sw - 80 && _config.Top < sh - 80)
            {
                Left = _config.Left;
                Top = _config.Top;
            }
            else
            {
                Left = sw - Width - 36;
                Top = sh - Height - 24;
            }
        }

        private PetConfig LoadConfig()
        {
            try
            {
                if (File.Exists(_configPath))
                {
                    var ser = new JavaScriptSerializer();
                    var cfg = ser.Deserialize<PetConfig>(File.ReadAllText(_configPath, Encoding.UTF8));
                    if (cfg != null) return cfg;
                }
            }
            catch { }
            return new PetConfig();
        }

        private void SaveConfig()
        {
            try
            {
                var ser = new JavaScriptSerializer();
                File.WriteAllText(_configPath, ser.Serialize(_config), new UTF8Encoding(false));
            }
            catch { }
        }

        private void StartHttpServer()
        {
            try
            {
                _httpToken = Guid.NewGuid().ToString("N");
                string bridgeFile = System.IO.Path.Combine(EnvPaths.GetBridgeDir(), "http-bridge.json");
                var ser = new JavaScriptSerializer();
                File.WriteAllText(bridgeFile, ser.Serialize(new { port = PORT, token = _httpToken }), new UTF8Encoding(false));

                _listener = new HttpListener();
                _listener.Prefixes.Add("http://127.0.0.1:" + PORT + "/");
                _listener.Start();
                ThreadPool.QueueUserWorkItem(_ => HttpListenLoop());
            }
            catch { }
        }

        private void HttpListenLoop()
        {
            while (_listener != null && _listener.IsListening)
            {
                try
                {
                    var ctx = _listener.GetContext();
                    ThreadPool.QueueUserWorkItem(_ => HandleHttpRequest(ctx));
                }
                catch { break; }
            }
        }

        private void HandleHttpRequest(HttpListenerContext ctx)
        {
            string path = ctx.Request.Url.AbsolutePath.ToLowerInvariant();
            string body = "";
            if (ctx.Request.HasEntityBody)
            {
                using (var sr = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                    body = sr.ReadToEnd();
            }

            var ser = new JavaScriptSerializer();
            string respJson = "{\"ok\":true}";

            try
            {
                if (path == "/health")
                {
                    string nbPath = System.IO.Path.Combine(EnvPaths.GetMemoryDir(), "knowledge-notebook.md");
                    respJson = ser.Serialize(new
                    {
                        ok = true,
                        running = true,
                        version = "1.0.8",
                        petName = _config.PetName,
                        customPersonaEnabled = !string.IsNullOrWhiteSpace(_config.CustomPersona),
                        activeSkin = _config.ActiveSkin,
                        language = _config.Language,
                        state = GetEffectiveState().ToString().ToLowerInvariant(),
                        manualModeLock = _config.ManualModeLock,
                        roastEngine = _config.RoastEngine,
                        agyModelTier = _config.AgyModelTier,
                        compactThreshold = _config.CompactThreshold,
                        notebookExists = File.Exists(nbPath),
                        scale = _config.Scale,
                        teaPower = _config.TeaPower,
                        quotaPower = _config.TeaPower,
                        themeMode = IsAgyTheme() ? "antigravity_white_coffee" : "classic_tea",
                        maxTeaPower = PetConfig.MAX_TEA_POWER,
                        onStrike = (_config.TeaPower <= 0),
                        teaFedCount = _config.TeaFedCount,
                        completedTasksCount = _config.CompletedTasksCount,
                        toolCallsCount = _config.ToolCallsCount,
                        pomodoroActive = _pomodoroActive,
                        monitorVisible = (_monitorWindow != null && !_monitorWindow.IsDisposedWindow && _monitorWindow.IsVisible),
                        runningProjectsCount = _runningProjectsCount,
                        errorProjectsCount = _errorProjectsCount
                    });
                }
                else if (path == "/state")
                {
                    var d = ser.Deserialize<Dictionary<string, object>>(body) ?? new Dictionary<string, object>();
                    string st = d.ContainsKey("state") ? Convert.ToString(d["state"]).ToLowerInvariant() : "idle";
                    string msg = d.ContainsKey("message") ? Convert.ToString(d["message"]) : "";
                    string toolType = d.ContainsKey("toolType") ? Convert.ToString(d["toolType"]).ToLowerInvariant() : "";
                    bool isTool = d.ContainsKey("isToolCall") && Convert.ToBoolean(d["isToolCall"]);

                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _lastActivityUtc = DateTime.UtcNow;
                        if (st == "thinking" || st == "coding" || st == "running" || st == "geek")
                        {
                            _agentTaskActive = true;
                            _agentTaskLastEventUtc = DateTime.UtcNow;
                        }
                        else if (st == "ready" || st == "blocked" || st == "idle")
                        {
                            _agentTaskActive = false;
                        }

                        if (_config.TeaPower <= 0)
                        {
                            _liveAgentState = PetState.Blocked;
                            UpdateTeaButtonVisual();
                            RedrawPixelSprite(0.0);
                            ShowBubble(
                                T("👻 " + ResNameZh() + "归零罢工中 (┻━┻)", "👻 0 " + ResNameEn() + " · On Strike! (┻━┻)"),
                                T("主人在写代码我也掀桌罢工！" + ResNameZh() + " 0 点啦，快点下方喂" + DrinkZh() + "才肯陪跑~",
                                  "Zero " + ResNameEn() + "! Click '☕0(Strike)' below to feed " + DrinkEn() + " before I work!"), 45);
                            return;
                        }

                        if (isTool)
                        {
                            _config.ToolCallsCount++;
                            if (_config.ToolCallsCount % 2 == 0)
                            {
                                _config.TeaPower = Math.Max(0, _config.TeaPower - 1);
                                UpdateTeaButtonVisual();
                            }
                        }

                        if (st == "thinking")
                        {
                            _liveAgentState = PetState.Thinking;
                            if (!string.IsNullOrWhiteSpace(msg)) ShowBubble(T("🤔 正在托腮思考", "🤔 Thinking"), msg, 24);
                        }
                        else if (st == "coding" || st == "running")
                        {
                            _liveAgentState = (toolType == "command" || toolType == "geek") ? PetState.GeekLab : PetState.Coding;
                            if (!string.IsNullOrWhiteSpace(msg))
                            {
                                string geekHdr = IsAgyTheme() ? T("🧱 积木工程与黑板推演中", "🧱 Building & Analyzing") : T("🔬 示波器与光路实验室", "🔬 Oscilloscope & Optics Lab");
                                ShowBubble(_liveAgentState == PetState.GeekLab ? geekHdr : T("👓 正在编码", "👓 Coding"), msg, 24);
                            }
                        }
                        else if (st == "geek")
                        {
                            _liveAgentState = PetState.GeekLab;
                            if (!string.IsNullOrWhiteSpace(msg))
                                ShowBubble(IsAgyTheme() ? T("🧱 搭积木城堡 & 黑板公式分析", "🧱 Castle Blocks & Chalkboard") : T("🔬 戴工程帽调光路 & 示波器", "🔬 Oscilloscope & Optics Lab"), msg, 24);
                        }
                        else if (st == "ready")
                        {
                            if (DateTime.UtcNow >= _suppressReadyUntilUtc)
                            {
                                _config.CompletedTasksCount++;
                                _config.TeaPower = Math.Max(0, _config.TeaPower - 3);
                                SaveConfig();
                                UpdateTeaButtonVisual();
                                if (_config.TeaPower <= 0)
                                {
                                    _liveAgentState = PetState.Blocked;
                                    ShowBubble(
                                        T("👻 干完这单" + ResNameZh() + "耗尽罢工啦!", "👻 Task Done · Out of " + ResNameEn() + "!"),
                                        T("最后一点" + DrinkZh() + "能量也烧干了（剩余 0 点）！快喂" + DrinkZh() + "续命 (┻━┻)",
                                          "Final drop of " + DrinkEn() + " burned (0 left)! Feed " + DrinkEn() + " to resume (┻━┻)"), 55);
                                }
                                else
                                {
                                    EnterReadyState(12);
                                    ShowBubble(
                                        T(string.Format("🏆 任务完成! [{0}剩 {1}]", ResUnitZh(), _config.TeaPower),
                                          string.Format("🏆 Done! [{0} {1}]", ResNameEn(), _config.TeaPower)),
                                        string.IsNullOrWhiteSpace(msg) ? T("搞定收工！举起香槟撒星星庆祝 🥂✨", "All done! Celebrating with champagne & stars 🥂✨") : msg, 20);
                                }
                            }
                        }
                        else if (st == "blocked")
                        {
                            _liveAgentState = PetState.Blocked;
                            ShowBubble(T("👻 报错警报 (┻━┻)", "👻 Error Alert (┻━┻)"),
                                       string.IsNullOrWhiteSpace(msg) ? T("出 Bug 啦！休眠舱冒黑烟灵魂出窍中...", "Something broke! Emitting smoke & flipping keyboard...") : msg, 25);
                        }
                        else
                        {
                            _liveAgentState = PetState.Idle;
                        }
                        RedrawPixelSprite(0.0);
                        PollMultiProjectMonitorIfDue(true);
                    }));
                }
                else if (path == "/roast")
                {
                    var d = ser.Deserialize<Dictionary<string, object>>(body) ?? new Dictionary<string, object>();
                    string defName = string.IsNullOrWhiteSpace(_config.PetName) ? "antigravity_pet" : _config.PetName.Trim();
                    string title = d.ContainsKey("title") ? Convert.ToString(d["title"]) : ("🚀 " + defName);
                    string text = d.ContainsKey("text") ? Convert.ToString(d["text"]) : "";
                    string display = d.ContainsKey("display") ? Convert.ToString(d["display"]) : "";
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _liveAgentState = (_config.TeaPower <= 0) ? PetState.Blocked : PetState.Idle;
                        _jellyScaleX = 1.15;
                        _jellyScaleY = 0.86;
                        RedrawPixelSprite(0.0);
                        if (string.Equals(display, "memory_panel", StringComparison.OrdinalIgnoreCase))
                        {
                            ShowMemoryPanel(title, text);
                        }
                        else
                        {
                            _petBridgeInFlight = false;
                            _suppressReadyUntilUtc = DateTime.UtcNow.AddSeconds(6);
                            ShowBubble(title, text, GetAiBubbleStaySec());
                        }
                    }));
                }
                else if (path == "/control")
                {
                    var d = ser.Deserialize<Dictionary<string, object>>(body) ?? new Dictionary<string, object>();
                    string act = d.ContainsKey("action") ? Convert.ToString(d["action"]).ToLowerInvariant() : "";
                    string val = d.ContainsKey("value") ? Convert.ToString(d["value"]) : "";
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (act == "quit") Close();
                        else if (act == "show") { Show(); Activate(); }
                        else if (act == "hide")
                        {
                            if (_memoryWindow != null && _memoryWindow.IsVisible) _memoryWindow.Hide();
                            if (_monitorWindow != null && _monitorWindow.IsVisible) _monitorWindow.Hide();
                            Hide();
                        }
                        else if (act == "monitor") ToggleMonitorWindow();
                        else if (act == "monitor_show") { _monitorDismissedForMulti = false; ShowMonitorWindow(false); }
                        else if (act == "monitor_hide") { if (_monitorWindow != null && _monitorWindow.IsVisible) { OnMonitorManuallyDismissed(); _monitorWindow.Hide(); } }
                        else if (act == "monitor_refresh") TriggerMonitorRefreshNow();
                        else if (act == "feed") FeedHotTea();
                        else if (act == "roast") TriggerScreenRoast();
                        else if (act == "explore") TriggerMemoryAction("explore");
                        else if (act == "compact") TriggerMemoryAction("compact");
                        else if (act == "memory_status") TriggerMemoryAction("memory_status");
                        else if (act == "outfit")
                        {
                            if (!string.IsNullOrWhiteSpace(val)) { _config.SeasonOutfit = val.ToLowerInvariant(); SaveConfig(); RedrawPixelSprite(0.0); }
                            else CycleSeasonOutfit();
                        }
                        else if (act == "skin" && !string.IsNullOrWhiteSpace(val))
                        {
                            _config.ActiveSkin = val;
                            RefreshUiLanguage();
                            SaveConfig();
                            RedrawPixelSprite(0.0);
                        }
                        else if (act == "language" && !string.IsNullOrWhiteSpace(val))
                        {
                            _config.Language = val.ToLowerInvariant();
                            RefreshUiLanguage();
                            SaveConfig();
                        }
                        else if (act == "play") CycleIdleEntertainment();
                        else if (act == "chat" && !string.IsNullOrWhiteSpace(val))
                        {
                            _chatInputBox.Text = val;
                            SubmitInlineChat();
                        }
                        else if (act == "settings") OpenSettingsWindow();
                        else if (act == "mode" && !string.IsNullOrWhiteSpace(val))
                        {
                            _config.ManualModeLock = val.ToLowerInvariant();
                            SaveConfig();
                            RedrawPixelSprite(0.0);
                            ShowBubble(T("🔬 模式已切换", "🔬 Mode Switched"),
                                       T("当前休眠舱模式：" + _config.ManualModeLock, "Current pod mode: " + _config.ManualModeLock), 6);
                        }
                    }));
                }
            }
            catch (Exception ex)
            {
                respJson = ser.Serialize(new { ok = false, error = ex.Message });
            }

            byte[] buf = Encoding.UTF8.GetBytes(respJson);
            ctx.Response.ContentType = "application/json; charset=utf-8";
            ctx.Response.ContentLength64 = buf.Length;
            ctx.Response.OutputStream.Write(buf, 0, buf.Length);
            ctx.Response.OutputStream.Close();
        }
    }

    public static class Program
    {
        private static Mutex _mutex;

        [STAThread]
        public static void Main()
        {
            bool createdNew;
            _mutex = new Mutex(true, "Local\\AibaiIIUPet_Singleton_Mutex", out createdNew);
            if (!createdNew) return;

            var app = new Application();
            app.Run(new MainPetWindow());
        }
    }
}
