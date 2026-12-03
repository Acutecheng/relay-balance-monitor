// 中转站余额 · 桌面版
// 适用：New-API / One-API 类中转站（/api/user/self），并兼容 OpenAI 兼容站的 /v1/dashboard/billing
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ZZB
{
    // ---------------- 圆角绘制工具 ----------------
    public static class Round
    {
        public static GraphicsPath Path(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = Math.Max(1, radius * 2);
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Fill(Graphics g, Rectangle r, int radius, Color color)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = Path(r, radius))
            using (SolidBrush b = new SolidBrush(color))
                g.FillPath(b, p);
        }

        public static void FillBorder(Graphics g, Rectangle r, int radius, Color fill, Color border, float w)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rr = new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1);
            using (GraphicsPath p = Path(rr, radius))
            {
                using (SolidBrush b = new SolidBrush(fill)) g.FillPath(b, p);
                if (w > 0)
                    using (Pen pen = new Pen(border, w)) g.DrawPath(pen, p);
            }
        }
    }

    // 圆角面板（可登记内部输入框的圆角底，统一在此绘制）
    public class RoundPanel : Panel
    {
        public int Radius = 10;
        public Color FillColor = Th.Card;
        public Color BorderColor = Color.Transparent;
        public float BorderWidth = 1f;

        // 需要绘制圆角底的输入框区域（相对本面板）
        public List<RoundedTextBox> FieldRects = new List<RoundedTextBox>();

        public RoundPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.UserPaint
                   | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        public void AddField(RoundedTextBox field) { FieldRects.Add(field); Invalidate(); }

        // 背景绘制放在 OnPaintBackground —— 子 Label 透明时取的就是这里画的内容
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Glass.Surface(this, e.Graphics);
            Round.Fill(e.Graphics, ClientRectangle, Radius, Color.FromArgb(Glass.CardAlpha, Color.White));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // 细描边（半透明白，玻璃质感）
            if (BorderWidth > 0)
            {
                using (GraphicsPath gp = Round.Path(new Rectangle(0, 0, Width - 1, Height - 1), Radius))
                using (Pen pen = new Pen(Color.FromArgb(70, 255, 255, 255), BorderWidth))
                    g.DrawPath(pen, gp);
            }

            // 输入框底座
            foreach (RoundedTextBox field in FieldRects)
            {
                if (!field.Visible) continue;
                Rectangle fr = field.BoxRect;
                Point center = new Point(fr.Left + fr.Width / 2, fr.Top + fr.Height / 2);
                Color fill = Glass.SurfaceColor(this, center, 41);
                if (field.BackColor != fill) field.BackColor = fill;
                Round.FillBorder(g, fr, 8, fill, Color.FromArgb(66, Color.White), 1f);
            }

            base.OnPaint(e);
        }

        // 恢复可见时强制重绘（托盘唤回场景）
        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible) { Invalidate(); Update(); }
        }

        Color GetParentBack()
        {
            try
            {
                if (Parent == null) return Color.FromArgb(120, 60, 70, 130);
                Color c = Parent.BackColor;
                if (c == Color.Transparent) return Color.FromArgb(120, 60, 70, 130);
                return c;
            }
            catch { return Color.FromArgb(120, 60, 70, 130); }
        }
    }

    // 圆角按钮
    public class RoundButton : Button
    {
        public int Radius = 8;
        Color _back = Color.FromArgb(46, Color.White);
        Color _backHover = Color.FromArgb(68, Color.White);
        Color _backDown = Color.FromArgb(32, Color.White);
        Color _fore = Color.White;
        bool _hover = false, _down = false;

        public RoundButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public Color BackNormal { get { return _back; } set { _back = value; Invalidate(); } }
        public Color BackHover { get { return _backHover; } set { _backHover = value; Invalidate(); } }
        public Color BackDown { get { return _backDown; } set { _backDown = value; Invalidate(); } }
        public Color ForeNormal { get { return _fore; } set { _fore = value; Invalidate(); } }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Glass.Surface(this, e.Graphics);
            Color fill = !Enabled ? Color.FromArgb(24, Color.White) : (_down ? _backDown : (_hover ? _backHover : _back));
            Color fore = Enabled ? _fore : Th.Dim;
            Round.Fill(e.Graphics, ClientRectangle, Radius, fill);

            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, Width, Height), fore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    // 滚动条只更新偏移；可见行在视口的同一帧绘制。
    public class ThinScroll : Panel
    {
        public Panel Host;              // 被滚动的容器
        Rectangle _thumb;
        bool _dragging = false;
        int _dragStartY = 0;
        int _dragStartScroll = 0;
        bool _hover = false;
        int _scrollY = 0;               // 当前滚动偏移
        public int ScrollY { get { return _scrollY; } }

        public ThinScroll()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.UserPaint | ControlStyles.Opaque, true);
            Width = 10;
            Visible = false;
        }

        public int ContentHeight;

        public void Attach(Panel host)
        {
            Host = host;
            host.MouseWheel += ScrollWheel;
            host.Resize += delegate { ScrollTo(_scrollY); };
        }

        public void ScrollWheel(object sender, MouseEventArgs e)
        {
            ScrollTo(_scrollY - e.Delta);
            HandledMouseEventArgs wheel = e as HandledMouseEventArgs;
            if (wheel != null) wheel.Handled = true;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            ScrollWheel(this, e);
            base.OnMouseWheel(e);
        }

        public int TotalHeight()
        {
            return ContentHeight;
        }

        public void ScrollTo(int y)
        {
            if (Host == null) return;
            int viewH = Host.ClientSize.Height;
            int maxScroll = Math.Max(0, TotalHeight() - viewH);
            int offset = Math.Max(0, Math.Min(maxScroll, y));
            if (_scrollY != offset)
            {
                _scrollY = offset;
                Host.Invalidate();
            }
            Sync();
        }

        public void Sync()
        {
            if (Host == null) { Visible = false; return; }
            int viewH = Host.ClientSize.Height;
            int totalH = TotalHeight();

            if (totalH <= viewH || viewH <= 0)
            {
                Visible = false;
                return;
            }
            Visible = true;

            float ratio = (float)viewH / totalH;
            int thumbH = Math.Max(36, (int)(Height * ratio));
            int trackH = Height - thumbH;
            int maxScroll = totalH - viewH;
            int ty = maxScroll > 0 ? (int)((float)_scrollY / maxScroll * trackH) : 0;
            ty = Math.Max(0, Math.Min(trackH, ty));
            _thumb = new Rectangle(2, ty, Width - 5, thumbH);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Glass.Surface(this, e.Graphics);
            if (_thumb.Height <= 0) return;

            Color c = Color.FromArgb(_dragging || _hover ? 190 : 112, Color.White);
            Round.Fill(e.Graphics, _thumb, 4, c);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (_thumb.Contains(e.Location))
            {
                _dragging = true;
                Capture = true;
                _dragStartY = e.Y;
                _dragStartScroll = _scrollY;
            }
            else if (Visible)
            {
                // 点轨迹：向上/下翻一屏
                ScrollTo(_scrollY + (e.Y < _thumb.Top ? -Host.ClientSize.Height + 40 : Host.ClientSize.Height - 40));
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture) { _dragging = false; Invalidate(); }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_dragging && Host != null)
            {
                int totalH = TotalHeight();
                int viewH = Host.ClientSize.Height;
                int maxScroll = Math.Max(1, totalH - viewH);
                int trackH = Math.Max(1, Height - _thumb.Height);
                int delta = (int)((float)(e.Y - _dragStartY) / trackH * maxScroll);
                ScrollTo(_dragStartScroll + delta);
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _dragging = false; Capture = false; Invalidate(); base.OnMouseUp(e);
        }
    }

    // 高对比自绘复选框
    public class NiceCheck : CheckBox
    {
        public NiceCheck()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            UpdateStyles();
            ForeColor = Th.Fg;
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            TextAlign = ContentAlignment.MiddleLeft;
        }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            Invalidate();
        }

        static readonly Color BoxOff = Color.FromArgb(110, Color.White);
        static readonly Color BoxFill = Color.FromArgb(41, Color.White);
        static readonly Color BoxOn = Th.Accent;
        static readonly Color Tick = Th.AccentInk;

        protected override void OnPaint(PaintEventArgs e)
        {
            Glass.Surface(this, e.Graphics);

            int size = 18;
            int y = (Height - size) / 2;
            Rectangle box = new Rectangle(1, y, size, size);

            if (Checked)
            {
                Round.FillBorder(e.Graphics, box, 5, BoxOn, BoxOn, 1.5f);
                // 打勾
                using (Pen p = new Pen(Tick, 2.4f))
                {
                    p.StartCap = System.Drawing.Drawing2D.LineCap.Round;
                    p.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                    float x0 = box.X + 4.2f, y0 = box.Y + size / 2f;
                    float x1 = box.X + 7.6f, y1 = box.Y + size - 5.2f;
                    float x2 = box.X + size - 3.6f, y2 = box.Y + 4.8f;
                    e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    e.Graphics.DrawLines(p, new PointF[] {
                        new PointF(x0, y0), new PointF(x1, y1), new PointF(x2, y2)
                    });
                }
            }
            else
            {
                Round.FillBorder(e.Graphics, box, 5, BoxFill, BoxOff, 1.8f);
            }

            Rectangle tr = new Rectangle(box.Right + 8, 0, Width - box.Right - 8, Height);
            TextRenderer.DrawText(e.Graphics, Text, Font, tr, ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        protected override void OnMouseEnter(EventArgs e) { Invalidate(); base.OnMouseEnter(e); }
    }

    // 分段按钮组（取代下拉框，贴合应用整体风格）
    public class ModeSeg : Panel
    {
        public string[] Items = new string[0];
        public event EventHandler SelectionChanged;

        int _hover = -1;
        public int Radius = 8;

        public ModeSeg()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        int SegWidth { get { return Items.Length > 0 ? Width / Items.Length : Width; } }

        int HitTest(Point p)
        {
            if (Items.Length == 0) return -1;
            int i = p.X / Math.Max(1, SegWidth);
            return (i >= 0 && i < Items.Length) ? i : -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int i = HitTest(e.Location);
            if (i != _hover) { _hover = i; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = -1; Invalidate(); base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int i = HitTest(e.Location);
            if (i >= 0 && i != _selected)
            {
                Index = i;      // setter 会启动滑动动画并触发事件
            }
            base.OnMouseDown(e);
        }

        // 滑块位置（用于滑动动画）
        float _pos = 0f;
        float _target = 0f;
        System.Windows.Forms.Timer _anim;
        bool _inited = false;

        int _selected = 0;
        // 当前选中项（避开 Panel.SelectedIndex 命名冲突）
        public int Index
        {
            get { return _selected; }
            set
            {
                int v = Math.Max(0, Math.Min(Items.Length - 1, value));
                if (v == _selected && _inited) return;
                _selected = v;
                StartSlide();
                if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
            }
        }

        // 内部设置（不触发事件），用于加载配置
        public void SetIndexSilent(int v)
        {
            _selected = Math.Max(0, Math.Min(Items.Length - 1, v));
            _pos = _selected * SegWidth;
            _target = _pos;
            _inited = true;
            Invalidate();
        }

        void StartSlide()
        {
            float dest = _selected * SegWidth;
            if (!_inited)
            {
                // 首次：直接定位，不做动画
                _pos = dest; _target = dest; _inited = true;
                Invalidate();
                return;
            }
            // 之后无论向左还是向右，都做滑动动画
            _target = dest;
            EnsureAnim();
            _anim.Start();
        }

        void EnsureAnim()
        {
            if (_anim != null) return;
            _anim = new System.Windows.Forms.Timer();
            _anim.Interval = 15;
            _anim.Tick += delegate
            {
                float diff = _target - _pos;
                if (Math.Abs(diff) < 0.6f)
                {
                    _pos = _target;
                    _anim.Stop();
                }
                else
                {
                    _pos += diff * 0.28f;
                }
                Invalidate();
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Glass.Surface(this, e.Graphics);
            if (Items.Length == 0) return;

            if (!_inited)
            {
                _pos = _selected * SegWidth;
                _target = _pos;
                _inited = true;
            }

            // 整体底槽
            Round.FillBorder(e.Graphics, new Rectangle(0, 0, Width, Height), Radius,
                Color.FromArgb(36, Color.White), Color.FromArgb(61, Color.White), 1f);

            int w = SegWidth;
            if (w <= 6 || Height <= 6) return;
            if (_hover >= 0 && _hover != _selected)
            {
                Rectangle hr = new Rectangle(_hover * w + 3, 3, w - 6, Height - 6);
                Round.Fill(e.Graphics, hr, Radius - 2, Color.FromArgb(30, Color.White));
            }

            Rectangle slide = new Rectangle((int)Math.Round(_pos) + 3, 3, w - 6, Height - 6);
            Round.Fill(e.Graphics, slide, Radius - 2, Color.FromArgb(235, Color.White));

            // 文字
            for (int i = 0; i < Items.Length; i++)
            {
                Rectangle inner = new Rectangle(i * w + 3, 3, w - 6, Height - 6);
                bool onSlide = slide.Contains(inner.Left + inner.Width / 2, inner.Top + inner.Height / 2);
                Color fore = onSlide ? Th.AccentInk : Color.FromArgb(228, 220, 250);
                TextRenderer.DrawText(e.Graphics, Items[i], Font, inner, fore,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }
    }

    // 圆角输入框：自绘外框 + 内嵌原生编辑区
    public class RoundedTextBox : TextBox
    {
        public Rectangle BoxRect; // 外框坐标相对于父容器，编辑区由原生 EDIT 绘制。
    }

    // ---------------- 单个站点配置 ----------------
    public class Station
    {
        public Bal LastBalance;
        public string Id = "";          // 稳定唯一标识（不随地址变化，用于结果缓存）
        public string Name = "";        // 显示名，留空时用域名
        public string Url = "";
        public string Token = "";
        public string Uid = "";
        // 认证方式："auto" = 自动识别；"newapi" = New-API/One-API 访问令牌；"api" = sub2api 的 API Key
        public string AuthMode = "auto";
        public decimal Divider = 500000m;
        public string Currency = "$";
        public bool IgnoreSsl = false;

        // ===== 独立设置 =====
        // true = 使用全局设置；false = 使用下面这些本站点配置
        public bool UseGlobal = true;
        public bool AutoRefresh = true;
        public int IntervalMin = 5;
        public bool LowAlert = true;
        public decimal LowThreshold = 5m;

        public string DisplayName
        {
            get
            {
                if (Name.Trim().Length > 0) return Name.Trim();
                string h = HostOf(Url);
                return h.Length > 0 ? h : "未命名站点";
            }
        }

        public static string HostOf(string url)
        {
            string u = (url ?? "").Trim();
            if (u.Length == 0) return "";
            if (!u.StartsWith("http", StringComparison.OrdinalIgnoreCase)) u = "https://" + u;
            try
            {
                Uri uri = new Uri(u);
                return uri.Host;
            }
            catch { return u; }
        }

        public Station Clone()
        {
            Station s = new Station();
            s.Id = Id; s.Name = Name; s.Url = Url; s.Token = Token; s.Uid = Uid;
            s.AuthMode = AuthMode; s.Divider = Divider; s.Currency = Currency;
            s.UseGlobal = UseGlobal; s.AutoRefresh = AutoRefresh;
            s.IntervalMin = IntervalMin; s.LowAlert = LowAlert; s.LowThreshold = LowThreshold;
            s.IgnoreSsl = IgnoreSsl;
            return s;
        }

        public static Station FromDict(Dictionary<string, object> d)
        {
            Station s = new Station();
            s.LastBalance = Bal.ReadSnapshot(J.D(J.Get(d, "LastBalance")));
            s.Id = J.Str(d, "Id").Trim();
            if (s.Id.Length == 0) s.Id = Guid.NewGuid().ToString("N");
            s.Name = J.Str(d, "Name").Trim();
            s.Url = J.Str(d, "Url").Trim();
            s.Token = J.Str(d, "Token").Trim();
            s.Uid = J.Str(d, "Uid").Trim();
            s.AuthMode = J.Str(d, "AuthMode").Trim().ToLowerInvariant();
            if (s.AuthMode != "newapi" && s.AuthMode != "api") s.AuthMode = "auto";
            s.Currency = J.Str(d, "Currency").Trim();
            if (s.Currency.Length == 0) s.Currency = "$";
            s.Divider = (decimal)J.Num(d, "Divider", 500000);
            if (s.Divider <= 0) s.Divider = 500000m;
            s.IgnoreSsl = J.Bool(d, "IgnoreSsl");
            s.UseGlobal = d.ContainsKey("UseGlobal") ? J.Bool(d, "UseGlobal") : true;
            s.AutoRefresh = d.ContainsKey("AutoRefresh") ? J.Bool(d, "AutoRefresh") : true;
            s.IntervalMin = (int)J.Num(d, "IntervalMin", 5);
            if (s.IntervalMin <= 0) s.IntervalMin = 5;
            s.LowAlert = d.ContainsKey("LowAlert") ? J.Bool(d, "LowAlert") : true;
            s.LowThreshold = (decimal)J.Num(d, "LowThreshold", 5);
            return s;
        }

        public Dictionary<string, object> ToDict()
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            if (LastBalance != null && LastBalance.Ok) d["LastBalance"] = LastBalance.Snapshot();
            d["Id"] = Id; d["Name"] = Name; d["Url"] = Url; d["Token"] = Token; d["Uid"] = Uid;
            d["AuthMode"] = AuthMode; d["Divider"] = (double)Divider;
            d["Currency"] = Currency; d["IgnoreSsl"] = IgnoreSsl;
            d["UseGlobal"] = UseGlobal; d["AutoRefresh"] = AutoRefresh;
            d["IntervalMin"] = IntervalMin; d["LowAlert"] = LowAlert;
            d["LowThreshold"] = (double)LowThreshold;
            return d;
        }
    }

    // ---------------- 全局配置（多站点） ----------------
    public class Config
    {
        public const int TrayLimit = 3;
        // null 使用自动模式；空列表表示用户主动取消了全部站点。
        public List<string> TraySiteIds;
        public List<Station> Sites = new List<Station>();
        public string ActiveId = "";          // 当前选中的站点（用 Url 作 id）
        public bool AutoRefresh = true;
        public int IntervalMin = 5;
        public bool LowAlert = true;
        public decimal LowThreshold = 5m;
        public bool RefreshOnStartup = true;
        public bool CloseToTray = true;       // 关闭窗口时保持后台运行

        public static string ModeName(string m)
        {
            if (m == "newapi") return "New-API 令牌";
            if (m == "api") return "API Key";
            return "自动识别";
        }

        public static string ConfigDir
        {
            get
            {
                string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ZhongzhuanBalance");
                try { if (!Directory.Exists(d)) Directory.CreateDirectory(d); } catch { }
                return d;
            }
        }
        public static string DefaultPath { get { return Path.Combine(ConfigDir, "config.json"); } }

        public Station Find(string id)
        {
            foreach (Station s in Sites) if (s.Url == id) return s;
            return null;
        }

        public Station Active { get { return Find(ActiveId); } }

        public static Config Load(string path)
        {
            Config c = new Config();
            try
            {
                if (!File.Exists(path)) return c;
                string json = File.ReadAllText(path, Encoding.UTF8);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                Dictionary<string, object> d = ser.DeserializeObject(json) as Dictionary<string, object>;
                if (d == null) return c;

                // 全局项
                c.ActiveId = J.Str(d, "ActiveId").Trim();
                c.AutoRefresh = d.ContainsKey("AutoRefresh") ? J.Bool(d, "AutoRefresh") : true;
                c.RefreshOnStartup = !d.ContainsKey("RefreshOnStartup") || J.Bool(d, "RefreshOnStartup");
                c.IntervalMin = (int)J.Num(d, "IntervalMin", 5);
                if (c.IntervalMin <= 0) c.IntervalMin = 5;
                c.LowAlert = d.ContainsKey("LowAlert") ? J.Bool(d, "LowAlert") : true;
                c.LowThreshold = (decimal)J.Num(d, "LowThreshold", 5);
                c.CloseToTray = d.ContainsKey("CloseToTray") ? J.Bool(d, "CloseToTray") : true;

                // 多站点列表
                object raw = J.Get(d, "Sites");
                object[] arr = raw as object[];
                if (arr != null)
                {
                    foreach (object o in arr)
                    {
                        Dictionary<string, object> sd = o as Dictionary<string, object>;
                        if (sd == null) continue;
                        Station s = Station.FromDict(sd);
                        // 空站点也要保留（用户可能正在填写），不再跳过
                        c.Sites.Add(s);
                    }
                }

                // 兼容旧版单站点配置（顶层直接有 Url/Token）
                if (c.Sites.Count == 0 && J.Str(d, "Url").Trim().Length > 0)
                {
                    Station s = Station.FromDict(d);
                    c.Sites.Add(s);
                    c.ActiveId = s.Url;
                }

                object[] pinned = J.Get(d, "TraySiteIds") as object[];
                if (pinned != null)
                {
                    c.TraySiteIds = new List<string>();
                    foreach (object value in pinned)
                    {
                        string id = value as string;
                        if (id != null && !c.TraySiteIds.Contains(id) && c.Sites.Exists(s => s.Id == id))
                            c.TraySiteIds.Add(id);
                        if (c.TraySiteIds.Count == TrayLimit) break;
                    }
                }
                if (c.Active == null && c.Sites.Count > 0) c.ActiveId = c.Sites[0].Url;
            }
            catch { }
            return c;
        }

        public void Save(string path)
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            List<object> arr = new List<object>();
            foreach (Station s in Sites) arr.Add(s.ToDict());
            d["Sites"] = arr.ToArray();
            if (TraySiteIds != null)
                d["TraySiteIds"] = TraySiteIds.FindAll(id => Sites.Exists(site => site.Id == id)).ToArray();
            d["ActiveId"] = ActiveId;
            d["AutoRefresh"] = AutoRefresh;
            d["IntervalMin"] = IntervalMin;
            d["LowAlert"] = LowAlert;
            d["LowThreshold"] = (double)LowThreshold;
            d["RefreshOnStartup"] = RefreshOnStartup;
            d["CloseToTray"] = CloseToTray;
            WriteJson(path, d);
        }

        public void SaveSnapshots(string path)
        {
            JavaScriptSerializer ser = new JavaScriptSerializer();
            Dictionary<string, object> root = J.D(ser.DeserializeObject(File.ReadAllText(path, Encoding.UTF8)));
            if (root == null) throw new InvalidDataException("配置文件格式不正确");
            object[] saved = J.Get(root, "Sites") as object[] ?? new object[] { root };
            foreach (object entry in saved)
            {
                var d = J.D(entry);
                if (d == null) continue;
                string id = J.Str(d, "Id").Trim(), url = J.Str(d, "Url").Trim(), token = J.Str(d, "Token").Trim(), uid = J.Str(d, "Uid").Trim();
                Station s = Sites.Find(site => (id.Length == 0 || site.Id == id) && site.Url == url && site.Token == token && site.Uid == uid);
                if (s != null && s.LastBalance != null && !s.LastBalance.FromDisk) d["LastBalance"] = s.LastBalance.Snapshot();
            }
            WriteJson(path, root);
        }

        static void WriteJson(string path, Dictionary<string, object> data)
        {
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, new JavaScriptSerializer().Serialize(data), new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }

    // ---------------- JSON 小工具 ----------------
    public static class J
    {
        public static Dictionary<string, object> D(object o) { return o as Dictionary<string, object>; }

        public static object Get(Dictionary<string, object> d, string k)
        {
            if (d == null) return null;
            object v; return d.TryGetValue(k, out v) ? v : null;
        }
        public static string Str(Dictionary<string, object> d, string k)
        {
            object v = Get(d, k);
            return v == null ? "" : Convert.ToString(v);
        }
        public static double Num(Dictionary<string, object> d, string k, double def)
        {
            object v = Get(d, k);
            if (v == null) return def;
            try { return Convert.ToDouble(v); } catch { return def; }
        }
        public static bool Bool(Dictionary<string, object> d, string k)
        {
            object v = Get(d, k);
            if (v == null) return false;
            if (v is bool) return (bool)v;
            string s = Convert.ToString(v).ToLowerInvariant();
            return s == "true" || s == "1";
        }
        public static double NumDeep(Dictionary<string, object> d, string k, double def)
        {
            double v = Num(d, k, double.NaN);
            if (!double.IsNaN(v)) return v;
            // 兼容字符串数字
            object o = Get(d, k);
            if (o == null) return def;
            double r; return double.TryParse(Convert.ToString(o), out r) ? r : def;
        }
    }

    // ---------------- 网络 ----------------
    public static class Net
    {
        public static void Init(bool ignoreSsl)
        {
            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | (SecurityProtocolType)192;
            }
            catch { }
            if (ignoreSsl)
                ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };
            else
                ServicePointManager.ServerCertificateValidationCallback = null;
        }

        public static string Get(string url, string bearer, string extraName, string extraValue, string cookie, out int code, out string err)
        {
            code = 0; err = "";
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "GET";
                req.Timeout = 12000;
                req.ReadWriteTimeout = 12000;
                req.UserAgent = "ZZB/1.0 (Windows)";
                req.Accept = "application/json, text/plain, */*";
                req.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                if (!string.IsNullOrEmpty(bearer)) req.Headers["Authorization"] = "Bearer " + bearer;
                if (!string.IsNullOrEmpty(extraName)) req.Headers[extraName] = extraValue;
                if (!string.IsNullOrEmpty(cookie)) req.Headers["Cookie"] = cookie;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream s = resp.GetResponseStream())
                using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                {
                    code = (int)resp.StatusCode;
                    return sr.ReadToEnd();
                }
            }
            catch (WebException we)
            {
                HttpWebResponse r = we.Response as HttpWebResponse;
                if (r != null)
                {
                    code = (int)r.StatusCode;
                    try
                    {
                        using (Stream s = r.GetResponseStream())
                        using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                            return sr.ReadToEnd();
                    }
                    catch { }
                    err = "HTTP " + code;
                }
                else
                {
                    err = we.Status.ToString();
                    if (we.Status == WebExceptionStatus.Timeout) err = "请求超时";
                    else if (we.Status == WebExceptionStatus.NameResolutionFailure) err = "域名解析失败，检查网址";
                    else if (we.Status == WebExceptionStatus.TrustFailure) err = "证书校验失败（可勾选「忽略证书错误」）";
                    else if (we.Status == WebExceptionStatus.ConnectFailure) err = "连接失败，站点不可达或被墙";
                }
                return "";
            }
            catch (Exception ex) { err = ex.Message; return ""; }
        }
    }

    // ---------------- 查询结果 ----------------
    public class Bal
    {
        public bool Ok = false;
        public bool AuthFail = false;
        public string Error = "";
        public string Mode = "";
        public double Quota = 0;
        public double Used = 0;
        public int Requests = 0;
        public string Group = "";
        public string User = "";
        public double Divider = 500000;
        public string Currency = "$";
        public DateTime QueryTime = DateTime.Now;   // 真正查询的时刻

        public bool FromDisk;

        public Dictionary<string, object> Snapshot()
        {
            return new Dictionary<string, object> {
                { "Quota", Quota }, { "Used", Used }, { "Divider", Divider }, { "Requests", Requests },
                { "Currency", Currency }, { "Mode", Mode }, { "QueryTime", QueryTime.ToBinary() }
            };
        }

        public static Bal ReadSnapshot(Dictionary<string, object> d)
        {
            if (d == null) return null;
            double quota = J.Num(d, "Quota", double.NaN), divider = J.Num(d, "Divider", 0);
            long stamp;
            if (double.IsNaN(quota) || double.IsInfinity(quota) || !(divider > 0) || double.IsInfinity(divider)
                || !long.TryParse(J.Str(d, "QueryTime"), out stamp) || stamp == 0) return null;
            DateTime when;
            try { when = DateTime.FromBinary(stamp); } catch (ArgumentException) { return null; }
            return new Bal { Ok = true, FromDisk = true, Quota = quota, Divider = divider,
                Used = J.Num(d, "Used", 0), Requests = (int)J.Num(d, "Requests", 0),
                Currency = J.Str(d, "Currency"), Mode = J.Str(d, "Mode"), QueryTime = when };
        }

        public double Money { get { return Divider > 0 ? Quota / Divider : Quota; } }
        public double UsedMoney { get { return Divider > 0 ? Used / Divider : Used; } }

        public string Fmt(double v)
        {
            if (Math.Abs(v) >= 1000) return Currency + v.ToString("N2");
            if (Math.Abs(v) >= 1) return Currency + v.ToString("0.00");
            return Currency + v.ToString("0.0000");
        }
        public string MoneyText { get { return Fmt(Money); } }
    }

    // ---------------- 业务查询 ----------------
    public static class Api
    {
        // 解析出站点根地址。不给路径名做白名单，因为各家中转站的页面路径千奇百怪；
        // 统一在失败时回退到纯域名重试（见 Query），这样任何页面路径都能兜住。
        static string Root(string url)
        {
            string u = (url ?? "").Trim();
            if (u.Length == 0) return "";
            if (!u.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                string host0 = u.Split('/')[0].Split(':')[0].ToLowerInvariant();
                bool local0 = host0 == "localhost" || host0 == "127.0.0.1"
                    || host0.StartsWith("192.168.") || host0.StartsWith("10.") || host0.StartsWith("172.");
                u = (local0 ? "http://" : "https://") + u;
            }
            return u.TrimEnd('/');
        }

        // 纯域名（协议 + 主机 + 端口），去掉所有路径
        static string OriginOf(string url)
        {
            string u = (url ?? "").Trim();
            if (u.Length == 0) return "";
            if (!u.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                string host0 = u.Split('/')[0].Split(':')[0].ToLowerInvariant();
                bool local0 = host0 == "localhost" || host0 == "127.0.0.1"
                    || host0.StartsWith("192.168.") || host0.StartsWith("10.") || host0.StartsWith("172.");
                u = (local0 ? "http://" : "https://") + u;
            }
            Uri uri;
            if (Uri.TryCreate(u, UriKind.Absolute, out uri))
                return (uri.Scheme + "://" + uri.Authority).TrimEnd('/');
            return u.TrimEnd('/');
        }

        public static Bal Query(Station c)
        {
            Net.Init(c.IgnoreSsl);
            Bal b = new Bal();
            b.Divider = (double)c.Divider;
            b.Currency = string.IsNullOrEmpty(c.Currency) ? "$" : c.Currency;
            b.QueryTime = DateTime.Now;

            if (string.IsNullOrEmpty(Root(c.Url))) { b.Error = "请先填写站点地址"; return b; }
            if (string.IsNullOrEmpty(c.Token)) { b.Error = "请先填写访问令牌"; return b; }

            // 第一轮：用用户填写的地址
            b = QueryOnce(c, b);
            b.QueryTime = DateTime.Now;
            if (b.Ok) return b;
            string firstErr = b.Error;

            // 第二轮：如果地址带路径（如 /profile、/checkin 等页面链接），自动回退到纯域名重试
            string origin = OriginOf(c.Url);
            string root = Root(c.Url);
            if (!string.Equals(origin, root, StringComparison.OrdinalIgnoreCase))
            {
                // 先判断站点本身通不通：不通就是网络问题，跟路径无关
                Bal r2 = QueryOnce(WithUrl(c, origin), b);
                if (r2.Ok) { r2.QueryTime = DateTime.Now; return r2; }

                if (IsNetworkError(r2.Error))
                {
                    r2.Error = "站点连不上（" + ShortenNet(r2.Error) + "）\r\n请检查网址：" + origin;
                    r2.QueryTime = DateTime.Now;
                    return r2;
                }

                Bal last = new Bal();
                last.Divider = (double)c.Divider;
                last.Currency = string.IsNullOrEmpty(c.Currency) ? "$" : c.Currency;
                last.Error = "地址填错了，只填域名即可\r\n正确：" + origin;
                last.QueryTime = DateTime.Now;
                return last;
            }

            b.Error = firstErr;
            b.QueryTime = DateTime.Now;
            return b;
        }

        static Station WithUrl(Station src, string url)
        {
            Station c = src.Clone();
            c.Url = url;
            return c;
        }

        static bool IsNetworkError(string e)
        {
            if (string.IsNullOrEmpty(e)) return false;
            return e.IndexOf("连接失败", StringComparison.Ordinal) >= 0
                || e.IndexOf("域名解析失败", StringComparison.Ordinal) >= 0
                || e.IndexOf("请求超时", StringComparison.Ordinal) >= 0
                || e.IndexOf("证书校验失败", StringComparison.Ordinal) >= 0
                || e.IndexOf("站点不可达", StringComparison.Ordinal) >= 0;
        }

        static string ShortenNet(string e)
        {
            if (string.IsNullOrEmpty(e)) return "未知错误";
            int i = e.IndexOf(" / ");
            if (i > 0) e = e.Substring(0, i);
            if (e.StartsWith("usage: ")) e = e.Substring(7);
            e = e.Replace("接口不可用：", "").Replace("billing: ", "");
            return e;
        }

        // 用给定配置尝试三种站点类型
        static Bal QueryOnce(Station c, Bal tb)
        {
            Bal b = new Bal();
            b.Divider = (double)c.Divider;
            b.Currency = string.IsNullOrEmpty(c.Currency) ? "$" : c.Currency;

            List<string> tips = new List<string>();

            // 按用户选择的认证方式走不同接口
            if (c.AuthMode == "api")
            {
                // API Key → 只走 sub2api 的 /v1/usage
                b = TrySub2(c, b); if (b.Ok) return b;
                b.Error = "API Key 查询失败：" + b.Error + "\r\n如站点不是 sub2api 类型，请改选「New-API 令牌」。";
                return b;
            }
            if (c.AuthMode == "newapi")
            {
                // 访问令牌 → 只走 New-API / One-API 接口
                b = TrySelf(c, b); if (b.Ok) return b;
                if (b.AuthFail) return b;
                Bal b2 = TryBilling(c, b);
                if (b2.Ok) return b2;
                b.Error = "访问令牌查询失败：" + b.Error + "\r\n如站点是 sub2api 类型，请改选「API Key」。";
                return b;
            }

            // 自动识别：三种接口依次尝试
            b = TrySub2(c, b); if (b.Ok) return b; tips.Add("usage: " + b.Error);
            if (b.AuthFail) return b;

            b = TrySelf(c, b); if (b.Ok) return b;
            if (b.AuthFail) return b;   // 令牌/用户ID问题：不回退，直接报真因
            tips.Add("user/self: " + b.Error);
            b = TryBilling(c, b); if (b.Ok) return b; tips.Add("billing: " + b.Error);
            b = new Bal();
            b.Divider = (double)c.Divider;
            b.Currency = string.IsNullOrEmpty(c.Currency) ? "$" : c.Currency;
            b.Error = string.Join(" / ", tips.ToArray());
            if (b.Error.Length > 300) b.Error = b.Error.Substring(0, 300);
            return b;
        }

        static Bal Fail(Bal baseBal, string msg)
        {
            Bal b = new Bal();
            b.Divider = baseBal.Divider; b.Currency = baseBal.Currency;
            b.Error = msg; return b;
        }

        static Bal Auth(Bal baseBal, string msg)
        {
            Bal b = Fail(baseBal, msg);
            b.AuthFail = true; return b;
        }

        // sub2api 站：GET /v1/usage  → {"balance":x,"remaining":x,"unit":"USD","planName":"...","daily_usage":[...],"model_stats":[...],"usage":{...}}
        static Bal TrySub2(Station c, Bal tb)
        {
            string root = Root(c.Url);
            string tok = c.Token.Trim();
            int code; string err;
            string body = Net.Get(root + "/v1/usage", tok, null, null, null, out code, out err);

            if (string.IsNullOrEmpty(body) || body.TrimStart().StartsWith("<"))
            {
                if (code == 401) return Fail(tb, "令牌无效或已过期");
                return Fail(tb, "接口不可用：" + (string.IsNullOrEmpty(err) ? "HTTP " + code : err));
            }

            Dictionary<string, object> d;
            try { d = new JavaScriptSerializer().DeserializeObject(body) as Dictionary<string, object>; }
            catch { return Fail(tb, "地址不对：返回了网页而不是数据"); }
            if (d == null) return Fail(tb, "返回内容为空");

            if (J.Get(d, "balance") == null && J.Get(d, "remaining") == null)
            {
                if (code == 401) return Auth(tb, "令牌无效或已过期");
                string msg = J.Str(d, "message");
                if (msg.Length == 0) msg = J.Str(d, "detail");
                if (msg.Length == 0) msg = "未返回余额字段";
                return Fail(tb, msg);
            }

            Bal b = new Bal();
            b.Ok = true;
            b.Mode = "v1/usage";
            b.Divider = 1;                    // 该接口直接返回货币金额
            string unit = J.Str(d, "unit");
            b.Currency = unit == "USD" ? "$" : (unit.Length > 0 ? unit + " " : tb.Currency);
            b.Quota = J.Num(d, "balance", J.Num(d, "remaining", 0));
            b.User = J.Str(d, "planName");
            b.Group = J.Bool(d, "isValid") ? "" : "令牌已失效";

            // 用量汇总：累计花费与请求数
            Dictionary<string, object> usage = J.D(J.Get(d, "usage"));
            if (usage != null)
            {
                Dictionary<string, object> total = J.D(J.Get(usage, "total"));
                if (total != null)
                {
                    b.Used = J.Num(total, "actual_cost", J.Num(total, "cost", 0));
                    b.Requests = (int)J.Num(total, "requests", 0);
                }
            }
            return b;
        }

        // New-API / One-API: GET /api/user/self
        static Bal TrySelf(Station c, Bal tb)
        {
            string root = Root(c.Url);
            string url = root + "/api/user/self";
            string tok = c.Token.Trim();
            int code; string err;
            string body = "";

            // 1) Bearer + New-Api-User
            if (!string.IsNullOrEmpty(c.Uid.Trim()))
                body = Net.Get(url, tok, "New-Api-User", c.Uid.Trim(), null, out code, out err);
            else
                body = Net.Get(url, tok, null, null, null, out code, out err);

            if (string.IsNullOrEmpty(body) || body.TrimStart().StartsWith("<"))
            {
                // 2) Cookie 方式
                body = Net.Get(url, null, null, null, "session=" + tok, out code, out err);
                if (string.IsNullOrEmpty(body) || body.TrimStart().StartsWith("<"))
                    return Fail(tb, "接口不存在");
            }

            Dictionary<string, object> d;
            try { d = new JavaScriptSerializer().DeserializeObject(body) as Dictionary<string, object>; }
            catch { return Fail(tb, "返回内容无法解析为 JSON"); }
            if (d == null) return Fail(tb, "返回内容为空");

            bool success = !d.ContainsKey("success") || J.Bool(d, "success");
            Dictionary<string, object> data = J.D(J.Get(d, "data"));
            if (!success || data == null)
            {
                string msg = J.Str(d, "message");
                if (msg.Length == 0) msg = "未返回余额数据";
                return Auth(tb, msg);
            }
            if (J.Get(data, "quota") == null && J.Get(data, "data") != null)
            {
                Dictionary<string, object> inner = J.D(J.Get(data, "data"));
                if (inner != null) data = inner;
            }

            Bal b = new Bal();
            b.Ok = true;
            b.Mode = "user/self";
            b.Divider = tb.Divider;
            b.Currency = tb.Currency;
            b.Quota = J.Num(data, "quota", 0);
            b.Used = J.Num(data, "used_quota", 0);
            b.Requests = (int)J.Num(data, "request_count", 0);
            b.Group = J.Str(data, "group");
            b.User = J.Str(data, "username");
            if (b.User.Length == 0) b.User = J.Str(data, "display_name");
            return b;
        }

        // OpenAI 兼容站: /v1/dashboard/billing/subscription + usage
        static Bal TryBilling(Station c, Bal tb)
        {
            string root = Root(c.Url);
            string tok = c.Token.Trim();
            int code; string err;

            string body = Net.Get(root + "/v1/dashboard/billing/subscription", tok, null, null, null, out code, out err);
            if (string.IsNullOrEmpty(body)) return Fail(tb, "billing 接口不可用：" + err);
            Dictionary<string, object> sub;
            try { sub = new JavaScriptSerializer().DeserializeObject(body) as Dictionary<string, object>; }
            catch { return Fail(tb, "billing 返回无法解析"); }
            if (sub == null) return Fail(tb, "billing 返回为空");
            if (J.Get(sub, "soft_limit_usd") == null && J.Get(sub, "hard_limit_usd") == null && J.Get(sub, "message") != null)
                return Fail(tb, J.Str(sub, "message"));

            double soft = J.Num(sub, "soft_limit_usd", 0);
            if (soft <= 0) soft = J.Num(sub, "hard_limit_usd", 0);
            if (soft <= 0) soft = J.Num(sub, "system_hard_limit_usd", 0);

            double used = 0;
            DateTime now = DateTime.Now;
            string q = string.Format("?start_date={0:yyyy-MM-dd}&end_date={1:yyyy-MM-dd}", new DateTime(now.Year, 1, 1), now.AddDays(1));
            string ub = Net.Get(root + "/v1/dashboard/billing/usage" + q, tok, null, null, null, out code, out err);
            if (!string.IsNullOrEmpty(ub))
            {
                try
                {
                    Dictionary<string, object> us = new JavaScriptSerializer().DeserializeObject(ub) as Dictionary<string, object>;
                    if (us != null) used = J.Num(us, "total_usage", 0) / 100.0;
                }
                catch { }
            }

            Bal b = new Bal();
            b.Ok = true;
            b.Mode = "billing";
            b.Divider = 1;
            b.Currency = "$";
            b.Quota = soft - used;
            b.Used = used;
            return b;
        }
    }

    // ---------------- 霓虹暗黑主题 ----------------
    // 底色层次：Bg(窗口) < Side(侧栏) < Card(卡片) < CardHi(输入框)
    public static class Th
    {
        // ===== 玻璃拟态配色 =====
        // 渐变背景
        public static readonly Color GradA = Color.FromArgb(91, 110, 245);   // #5B6EF5 蓝紫
        public static readonly Color GradB = Color.FromArgb(139, 79, 216);   // #8B4FD8 紫
        public static readonly Color GradC = Color.FromArgb(194, 71, 154);   // #C2479A 品红

        // 玻璃层 —— 注意：WinForms 的 BackColor 不支持 alpha，
        // 这里全部用「已混合好的实色」，视觉效果等同半透明白叠在渐变上。
        // 渐变背景平均色约 #6E5BC8，白 12% 叠上去 ≈ #8A7AD2
        public static readonly Color Bg = Color.FromArgb(58, 42, 82);            // 窗体兜底色
        public static readonly Color Side = Color.FromArgb(84, 70, 124);         // 侧栏
        public static readonly Color Card = Color.FromArgb(82, 68, 124);         // 卡片
        public static readonly Color CardHi = Color.FromArgb(96, 82, 142);       // 输入框
        public static readonly Color Line = Color.FromArgb(120, 108, 168);       // 描边
        public static readonly Color RowSel = Color.FromArgb(104, 90, 152);      // 选中行
        public static readonly Color RowHover = Color.FromArgb(88, 74, 132);     // 悬停行

        // 文字
        public static readonly Color Fg = Color.FromArgb(255, 255, 255);         // 纯白
        public static readonly Color Muted = Color.FromArgb(240, 234, 251);
        public static readonly Color Dim = Color.FromArgb(230, 219, 248);

        public static readonly Color Accent = Color.FromArgb(252, 249, 255);
        public static readonly Color Accent2 = Color.FromArgb(240, 233, 254);
        public static readonly Color AccentInk = Color.FromArgb(98, 52, 177);
        public static readonly Color Warn = Color.FromArgb(255, 214, 130);       // #FFD682
        public static readonly Color Bad = Color.FromArgb(255, 138, 154);        // #FF8A9A

        // 卡片玻璃的平均外观色（供 Label 等不透明子控件做背景，视觉上与玻璃一致）
        public static readonly Color GlassCard = Color.FromArgb(146, 128, 190);

        // 预渲染的渐变背景位图（供各面板复用，避免透明层绘制问题）
        static Bitmap _gradCache;
        static Size _gradSize;
        public static Bitmap GradientBitmap(Size sz)
        {
            if (sz.Width <= 0 || sz.Height <= 0) return null;
            if (_gradCache != null && _gradSize == sz) return _gradCache;

            Bitmap bmp = new Bitmap(sz.Width, sz.Height);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                // The rectangular backdrop must cover the first client row and column at full opacity.
                g.SmoothingMode = SmoothingMode.None;
                Rectangle r = new Rectangle(0, 0, sz.Width, sz.Height);

                float reach = (r.Width + r.Height) / 4f;
                PointF from = new PointF(r.Width / 2f - reach, r.Height / 2f - reach);
                PointF to = new PointF(r.Width / 2f + reach, r.Height / 2f + reach);
                using (LinearGradientBrush gradient = new LinearGradientBrush(from, to, GradA, GradC))
                {
                    gradient.InterpolationColors = new ColorBlend(3) {
                        Colors = new Color[] { GradA, GradB, GradC },
                        Positions = new float[] { 0f, .52f, 1f }
                    };
                    g.FillRectangle(gradient, r);
                }
            }
            if (_gradCache != null) _gradCache.Dispose();
            _gradCache = bmp;
            _gradSize = sz;
            return bmp;
        }
    }

    // ---------------- 玻璃绘制助手 ----------------
    // 原理：每一层玻璃 = 父层渐变切片 + 白色蒙层(α)。
    // 因为全部不透明绘制，所以隐藏/恢复不会露白；
    // 同时按嵌套深度累加 α，视觉上与真正的半透明叠加完全一致。
    public static class Glass
    {
        public const int CardAlpha = 36;

        // A rounded card paints its own overlay inside its outline. Its children inherit it.
        static int OpacityFor(Control control, int extra)
        {
            int transmission = 255 - extra;
            for (Control ancestor = control; ancestor != null; ancestor = ancestor.Parent)
            {
                GlassPanel panel = ancestor as GlassPanel;
                int opacity = panel != null ? panel.ExtraAlpha :
                    (ancestor != control && ancestor is RoundPanel ? CardAlpha : 0);
                transmission = (transmission * (255 - opacity) + 127) / 255;
            }
            return 255 - transmission;
        }

        static Bitmap Backdrop(Control control, out Point origin)
        {
            origin = Point.Empty;
            Control root = control;
            while (root.Parent != null)
            {
                origin.Offset(root.Left, root.Top);
                root = root.Parent;
            }
            return Th.GradientBitmap(root.ClientSize);
        }

        public static void Surface(Control control, Graphics g)
        {
            Point origin;
            Bitmap image = Backdrop(control, out origin);
            if (image == null) return;
            Rectangle source = Rectangle.Intersect(new Rectangle(origin, control.ClientSize),
                new Rectangle(Point.Empty, image.Size));
            if (source.IsEmpty || source.Width <= 0 || source.Height <= 0) return;
            Rectangle dest = source;
            dest.Offset(-origin.X, -origin.Y);
            g.DrawImage(image, dest, source, GraphicsUnit.Pixel);
            int opacity = OpacityFor(control, 0);
            if (opacity > 0)
                using (Brush veil = new SolidBrush(Color.FromArgb(opacity, Color.White)))
                    g.FillRectangle(veil, dest);
        }

        // Native EDIT controls need one solid brush shared with their rounded field outline.
        public static Color SurfaceColor(Control control, Point local, int extraAlpha)
        {
            Point origin;
            Bitmap image = Backdrop(control, out origin);
            if (image == null) return Th.GradB;
            int x = Math.Max(0, Math.Min(image.Width - 1, origin.X + local.X));
            int y = Math.Max(0, Math.Min(image.Height - 1, origin.Y + local.Y));
            Color c = image.GetPixel(x, y);
            // A sample taken on a card describes its interior, including the rounded overlay.
            int opacity = OpacityFor(control, extraAlpha);
            if (control is RoundPanel) opacity += (255 - opacity) * CardAlpha / 255;
            return Color.FromArgb(c.R + (255 - c.R) * opacity / 255,
                c.G + (255 - c.G) * opacity / 255, c.B + (255 - c.B) * opacity / 255);
        }
    }

    // 玻璃面板：背景在 OnPaintBackground 里绘制，透明子控件能正确取到
    public class GlassPanel : Panel
    {
        public int ExtraAlpha = 0;

        public GlassPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.UserPaint
                   | ControlStyles.ResizeRedraw
                   | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Th.GradB;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Glass.Surface(this, e.Graphics);
        }
    }

    // 玻璃标签：自己画渐变切片 + 父层白色蒙层 + 文字，
    // 与父面板的玻璃底完全对齐，不会出现色块。
    public class GlassLabel : Label
    {
        public GlassLabel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.UserPaint
                   | ControlStyles.ResizeRedraw
                   | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Glass.Surface(this, e.Graphics);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // 只画文字
            TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter;
            switch (TextAlign)
            {
                case ContentAlignment.MiddleCenter:
                case ContentAlignment.TopCenter:
                    flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;
                    break;
                case ContentAlignment.MiddleRight:
                case ContentAlignment.TopRight:
                    flags = TextFormatFlags.Right | TextFormatFlags.VerticalCenter;
                    break;
                case ContentAlignment.TopLeft:
                    flags = TextFormatFlags.Left | TextFormatFlags.Top;
                    break;
                default:
                    flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter;
                    break;
            }

            flags |= TextFormatFlags.NoPrefix;
            // 小尺寸标签才省略，大字号（余额）不省略以免被裁掉
            if (Font.Size < 20f) flags |= TextFormatFlags.EndEllipsis;

            TextRenderer.DrawText(e.Graphics, Text, Font,
                new Rectangle(0, 0, Width, Height), ForeColor, flags);
        }
    }

    // ---------------- 主题化右键菜单 ----------------
    // 自绘 ContextMenuStrip，匹配霓虹暗黑主题
    public class ThemedMenu : ContextMenuStrip
    {
        public int CornerRadius = 10;

        public ThemedMenu()
        {
            Renderer = new ThemedRenderer(this);
            BackColor = Th.Card;
            ForeColor = Th.Fg;
            Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            ShowImageMargin = false;
            Padding = new Padding(1, 5, 1, 5);
            DropShadowEnabled = false;
            AutoSize = true;
        }

        // 圆角裁剪：尺寸变化 / 句柄创建时重建 Region
        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            ApplyRoundRegion();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyRoundRegion();
        }

        void ApplyRoundRegion()
        {
            try
            {
                if (Width <= 0 || Height <= 0) return;
                using (GraphicsPath gp = Round.Path(new Rectangle(0, 0, Width, Height), CornerRadius))
                    Region = new Region(gp);
            }
            catch { }
        }
    }

    public class ThemedRenderer : ToolStripProfessionalRenderer
    {
        ThemedMenu _menu;

        public ThemedRenderer() : base(new ThemedColorTable()) { }
        public ThemedRenderer(ThemedMenu menu) : base(new ThemedColorTable()) { _menu = menu; }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            int radius = _menu != null ? _menu.CornerRadius : 10;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, e.ToolStrip.Width, e.ToolStrip.Height);
            using (System.Drawing.Drawing2D.GraphicsPath gp = Round.Path(r, radius))
            using (SolidBrush b = new SolidBrush(Th.Card))
                e.Graphics.FillPath(b, gp);
        }

        // 自绘每个菜单项的完整背景，覆盖系统默认浅色
        protected override void OnRenderToolStripPanelBackground(ToolStripPanelRenderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Th.Card))
                e.Graphics.FillRectangle(b, e.ToolStripPanel.ClientRectangle);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            int radius = _menu != null ? _menu.CornerRadius : 10;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            using (System.Drawing.Drawing2D.GraphicsPath gp = Round.Path(r, radius))
            using (Pen p = new Pen(Th.Line, 1))
                e.Graphics.DrawPath(p, gp);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            ToolStripItem it = e.Item;

            // 先铺满深色底（覆盖系统默认浅灰）
            using (SolidBrush bb = new SolidBrush(Th.Card))
                e.Graphics.FillRectangle(bb, new Rectangle(0, 0, it.Width, it.Height));

            bool enabled = it.Enabled;
            bool hot = (it.Selected || it.Pressed) && enabled;

            if (hot)
            {
                Rectangle r = new Rectangle(2, 1, it.Width - 4, it.Height - 2);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(30, Th.Accent)))
                    e.Graphics.FillRectangle(b, r);
                using (SolidBrush sb = new SolidBrush(Th.Accent))
                    e.Graphics.FillRectangle(sb, 2, 1, 3, it.Height - 2);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            bool enabled = e.Item.Enabled;
            bool hot = (e.Item.Selected || e.Item.Pressed) && enabled;

            Color c = !enabled ? Color.FromArgb(70, 78, 94)
                     : hot ? Th.Accent
                     : Th.Fg;

            e.TextColor = c;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            Rectangle r = e.Item.ContentRectangle;
            int y = r.Top + r.Height / 2;
            using (Pen p = new Pen(Th.Line, 1))
                e.Graphics.DrawLine(p, r.Left + 8, y, r.Right - 8, y);
        }
    }

    public class ThemedColorTable : ProfessionalColorTable
    {
        public override Color MenuItemSelected { get { return Color.FromArgb(26, Th.Accent); } }
        public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(26, Th.Accent); } }
        public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(26, Th.Accent); } }
        public override Color MenuItemBorder { get { return Color.Transparent; } }
        public override Color MenuBorder { get { return Th.Line; } }
        public override Color ToolStripDropDownBackground { get { return Th.Card; } }
        public override Color ImageMarginGradientBegin { get { return Th.Card; } }
        public override Color ImageMarginGradientMiddle { get { return Th.Card; } }
        public override Color ImageMarginGradientEnd { get { return Th.Card; } }
        public override Color SeparatorDark { get { return Th.Line; } }
        public override Color SeparatorLight { get { return Th.Line; } }
    }

    // ---------------- 启动页 ----------------
    // 完全自绘，不使用任何子控件（避免系统默认底色出现白条）
    public class SplashForm : Form
    {
        string _status = "正在启动…";
        int _progress = 0;
        bool _done = false;

        public SplashForm()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.UserPaint
                   | ControlStyles.ResizeRedraw, true);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Th.Bg;
            ClientSize = new Size(420, 240);
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;

            try
            {
                using (GraphicsPath gp = Round.Path(new Rectangle(0, 0, Width, Height), 14))
                    Region = new Region(gp);
            }
            catch { }
        }

        // 进度：0-100
        public void Step(string text, int percent)
        {
            try
            {
                _status = text ?? "";
                _progress = Math.Max(_progress, Math.Min(100, percent));
                _done = _progress >= 100;
                Invalidate();
                Update();
                Application.DoEvents();
            }
            catch { }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // 背景
            using (SolidBrush b = new SolidBrush(Th.Bg))
                g.FillRectangle(b, ClientRectangle);

            // 1px 描边
            using (Pen p = new Pen(Th.Line, 1))
            using (GraphicsPath gp = Round.Path(new Rectangle(0, 0, Width - 1, Height - 1), 14))
                g.DrawPath(p, gp);

            // ---- 图标 ----
            Icon ic = MainForm.AppIcon;
            if (ic != null)
            {
                try { g.DrawIcon(ic, new Rectangle((Width - 44) / 2, 30, 44, 44)); }
                catch { }
            }

            // ---- 标题 ----
            using (Font ft = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold, GraphicsUnit.Point))
            using (SolidBrush tb = new SolidBrush(Th.Fg))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString("中转站余额", ft, tb, new RectangleF(0, 86, Width, 34), sf);
            }

            // ---- 副标题 ----
            using (Font fs = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point))
            using (SolidBrush sb = new SolidBrush(Th.Muted))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString("多站点余额监控", fs, sb, new RectangleF(0, 120, Width, 22), sf);
            }

            // ---- 进度条 ----
            int barX = 80, barY = 166, barW = Width - 160, barH = 4;
            using (SolidBrush bb = new SolidBrush(Th.CardHi))
                g.FillRectangle(bb, barX, barY, barW, barH);

            int fillW = (int)(barW * _progress / 100.0);
            if (fillW > 0)
            {
                Color c = _done ? Th.Accent2 : Th.Accent;
                using (SolidBrush fb = new SolidBrush(c))
                    g.FillRectangle(fb, barX, barY, fillW, barH);

                // 进度头部小高光
                if (!_done && fillW >= 2)
                {
                    using (SolidBrush gb = new SolidBrush(Color.FromArgb(90, 255, 255, 255)))
                        g.FillRectangle(gb, barX + fillW - 2, barY, 2, barH);
                }
            }

            // ---- 状态文字 ----
            using (Font fst = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point))
            using (SolidBrush stb = new SolidBrush(Th.Dim))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(_status, fst, stb, new RectangleF(0, 188, Width, 20), sf);
            }
        }
    }

    // ---------------- 自定义确认框 ----------------
    // 与霓虹暗黑主题一致，完全自绘，不使用系统 MessageBox
    public class ConfirmDialog : Form
    {
        public bool Result = false;

        string _title, _message;
        string _okText, _cancelText;
        bool _danger;
        Rectangle _btnOk, _btnCancel;
        bool _hoverOk, _hoverCancel;

        ConfirmDialog(string title, string message, string okText, string cancelText, bool danger)
        {
            _title = title;
            _message = message;
            _okText = okText;
            _cancelText = cancelText;
            _danger = danger;

            SetStyle(ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.UserPaint
                   | ControlStyles.ResizeRedraw, true);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Th.Bg;
            ClientSize = new Size(420, 196);
            ShowInTaskbar = false;
            DoubleBuffered = true;
            KeyPreview = true;

            try
            {
                using (GraphicsPath gp = Round.Path(new Rectangle(0, 0, Width, Height), 12))
                    Region = new Region(gp);
            }
            catch { }

            // 按钮区域（底部一行）
            int bw = 118, bh = 38, gap = 14;
            int totalW = bw * 2 + gap;
            int startX = (ClientSize.Width - totalW) / 2;
            int by = ClientSize.Height - 56;
            _btnCancel = new Rectangle(startX, by, bw, bh);
            _btnOk = new Rectangle(startX + bw + gap, by, bw, bh);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // 背景
            using (SolidBrush b = new SolidBrush(Th.Bg))
                g.FillRectangle(b, ClientRectangle);
            using (Pen p = new Pen(Th.Line, 1))
            using (GraphicsPath gp = Round.Path(new Rectangle(0, 0, Width - 1, Height - 1), 12))
                g.DrawPath(p, gp);

            // ---- 顶部标题栏 ----
            int titleH = 40;
            using (SolidBrush tb = new SolidBrush(Th.Card))
                g.FillRectangle(tb, 1, 1, Width - 2, titleH - 1);
            // 标题栏下边线
            using (Pen lp = new Pen(Th.Line, 1))
                g.DrawLine(lp, 1, titleH, Width - 2, titleH);

            // 标题文字
            using (Font ft = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold, GraphicsUnit.Point))
            using (SolidBrush fb = new SolidBrush(Th.Fg))
                g.DrawString(_title, ft, fb, new PointF(18, 11));

            // 关闭按钮 ×
            using (Font fx = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point))
            using (SolidBrush xb = new SolidBrush(Th.Dim))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString("×", fx, xb, new RectangleF(Width - 42, 1, 40, titleH), sf);
            }

            // ---- 提问图标 ----
            int cy = titleH + 36;
            Color icoColor = _danger ? Th.Bad : Th.Accent;
            Rectangle icoBox = new Rectangle(24, cy, 34, 34);
            using (SolidBrush ib = new SolidBrush(Color.FromArgb(30, icoColor)))
                g.FillEllipse(ib, icoBox);
            using (Pen ip = new Pen(icoColor, 1.6f))
                g.DrawEllipse(ip, icoBox);

            using (Font fi = new Font("Segoe UI", 15F, FontStyle.Bold, GraphicsUnit.Point))
            using (SolidBrush fb2 = new SolidBrush(icoColor))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(_danger ? "!" : "?", fi, fb2, icoBox, sf);
            }

            // ---- 消息文字 ----
            Rectangle msgRect = new Rectangle(76, cy - 10, Width - 104, 58);
            using (Font fm = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point))
            using (SolidBrush mb = new SolidBrush(Th.Fg))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Near;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(_message, fm, mb, msgRect, sf);
            }

            // ---- 按钮 ----
            DrawButton(g, _btnCancel, _cancelText, false, _hoverCancel);
            DrawButton(g, _btnOk, _okText, true, _hoverOk);

            // ---- 快捷键提示 ----
            using (Font fh = new Font("Microsoft YaHei UI", 7.5F, FontStyle.Regular, GraphicsUnit.Point))
            using (SolidBrush hb = new SolidBrush(Color.FromArgb(70, 82, 100)))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Far;
                g.DrawString("Enter 确认 · Esc 取消", fh, hb,
                    new RectangleF(0, Height - 22, Width - 16, 16), sf);
            }
        }

        void DrawButton(Graphics g, Rectangle r, string text, bool primary, bool hover)
        {
            Color fill, fore, border;
            if (primary)
            {
                fill = _danger ? Th.Bad : Th.Accent;
                fore = _danger ? Color.White : Th.AccentInk;
                border = fill;
                if (hover) fill = Lighten2(fill, 18);
            }
            else
            {
                fill = hover ? Color.FromArgb(28, 33, 44) : Th.CardHi;
                fore = Th.Fg;
                border = Th.Line;
            }

            Round.FillBorder(g, r, 8, fill, border, 1f);
            using (Font f = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point))
            using (SolidBrush b = new SolidBrush(fore))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(text, f, b, r, sf);
            }
        }

        static Color Lighten2(Color c, int d)
        {
            return Color.FromArgb(
                Math.Min(255, c.R + d), Math.Min(255, c.G + d), Math.Min(255, c.B + d));
        }

        // ---- 交互 ----
        protected override void OnMouseMove(MouseEventArgs e)
        {
            // 标题栏拖动
            if (_dragging)
            {
                Left += e.X - _dragPos.X;
                Top += e.Y - _dragPos.Y;
            }

            bool h1 = _btnOk.Contains(e.Location);
            bool h2 = _btnCancel.Contains(e.Location);
            if (h1 != _hoverOk || h2 != _hoverCancel)
            {
                _hoverOk = h1; _hoverCancel = h2;
                Cursor = (h1 || h2) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hoverOk = _hoverCancel = false;
            Cursor = Cursors.Default;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _dragging = false;
            if (e.Button == MouseButtons.Left)
            {
                if (_btnOk.Contains(e.Location)) { Result = true; Close(); }
                else if (_btnCancel.Contains(e.Location)) { Result = false; Close(); }
                else if (e.Y < 40 && e.X > Width - 42) { Result = false; Close(); }
            }
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { Result = false; Close(); }
            else if (e.KeyCode == Keys.Enter) { Result = true; Close(); }
            base.OnKeyDown(e);
        }

        // 拖动窗口
        Point _dragPos; bool _dragging = false;
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Y < 40)
            {
                _dragging = true;
                _dragPos = e.Location;
            }
            base.OnMouseDown(e);
        }

        // ---- 静态调用 ----
        public static bool Ask(IWin32Window owner, string title, string message,
                               string okText = "确定", string cancelText = "取消", bool danger = true)
        {
            using (ConfirmDialog dlg = new ConfirmDialog(title, message, okText, cancelText, danger))
            {
                // 跟随父窗口居中
                if (owner is Control)
                {
                    Control c = (Control)owner;
                    Point center = c.PointToScreen(new Point(c.Width / 2, c.Height / 2));
                    dlg.StartPosition = FormStartPosition.Manual;
                    dlg.Location = new Point(center.X - dlg.Width / 2, center.Y - dlg.Height / 2);
                }
                dlg.ShowDialog(owner);
                return dlg.Result;
            }
        }
    }

    // ---------------- 主窗体 ----------------
    public class MainForm : Form
    {
        // 转发主题（保持代码中的简短引用）
        static readonly Color Bg = Th.Bg;
        static readonly Color Side = Th.Side;
        static readonly Color Card = Th.Card;
        static readonly Color CardHi = Th.CardHi;
        static readonly Color Line = Th.Line;
        internal static readonly Color RowSel = Th.RowSel;
        static readonly Color Fg = Th.Fg;
        static readonly Color Muted = Th.Muted;
        static readonly Color Dim = Th.Dim;
        static readonly Color Accent = Th.Accent;
        static readonly Color Accent2 = Th.Accent2;
        static readonly Color AccentInk = Th.AccentInk;
        static readonly Color Warn = Th.Warn;
        static readonly Color Bad = Th.Bad;
        static readonly Color RowHover = Th.RowHover;

        // 列表余额字体（有金额时大号，状态文字用小号）
        static readonly Font FontBig = new Font("Segoe UI", 11F, FontStyle.Bold, GraphicsUnit.Point);
        internal static readonly Font FontRowName = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
        internal static readonly Font FontRowInfo = new Font("Microsoft YaHei UI", 7.5F, FontStyle.Regular, GraphicsUnit.Point);
        static readonly Font SmallFont = new Font("Microsoft YaHei UI", 8F, FontStyle.Regular, GraphicsUnit.Point);
        static readonly Font TinyFont = new Font("Microsoft YaHei UI", 7.5F, FontStyle.Regular, GraphicsUnit.Point);

        Config cfg;
        string cfgPath;

        // 站点列表
        GlassPanel pnlList;
        ThinScroll scrList;
        List<SiteRow> rows = new List<SiteRow>();
        int selIndex = -1;

        // 详情区
        GlassPanel pnlDetail;
        GlassLabel lblDetailName, lblBalance, lblSub, lblTime, lblDetailStatus;
        TextBox txtName, txtUrl, txtToken, txtUid;
        TextBox numInterval, numLow;
        CheckBox chkShow, chkAuto, chkRefreshOnStartup, chkLow, chkStartup, chkCloseTray;
        // 站点独立设置
        CheckBox chkUseGlobal, chkSiteAuto, chkSiteLow;
        TextBox txtSiteInterval, txtSiteLow;
        GlassLabel lblSiteIntervalTag, lblSiteMin, lblSiteLowTag, lblSiteLowUnit;
        ModeSeg segMode;
        GlassLabel lblHintTxt;
        RoundPanel connectionCard, siteOptions;
        Button moreOptions;
        bool optionsExpanded;
        string optionsSiteId;
        Button btnQuery, btnAdd, btnDel, btnAll, btnSettings;
        GlassPanel pnlSettings;

        NotifyIcon tray;
        System.Windows.Forms.Timer timer;
        bool busy = false, balloonShown = false, exiting = false;
        // 记住每个站点的最近结果（key = Url）
        Dictionary<string, Bal> results = new Dictionary<string, Bal>();

        public MainForm()
        {
            cfgPath = Config.DefaultPath;
            for (int i = 0; i < Environment.GetCommandLineArgs().Length; i++)
                if (Environment.GetCommandLineArgs()[i] == "--config" && i + 1 < Environment.GetCommandLineArgs().Length)
                    cfgPath = Environment.GetCommandLineArgs()[i + 1];
            cfg = Config.Load(cfgPath);
            foreach (Station site in cfg.Sites)
                if (!IsBlank(site) && site.LastBalance != null) results[site.Id] = site.LastBalance;

            BuildUi();
            BuildTray();
            UpdateTrayText();
            // 首次启动或站点被清空时，自动放一个未命名站点，方便直接填写
            if (cfg.Sites.Count == 0)
            {
                Station blank = new Station();
                blank.Id = Guid.NewGuid().ToString("N");
                blank.Name = "";
                blank.Url = "";
                blank.Token = "";
                blank.AuthMode = "auto";
                cfg.Sites.Add(blank);
                cfg.ActiveId = blank.Url;
            }

            // 还原上次选中的站点
            if (cfg.Sites.Count > 0)
            {
                int ai = -1;
                for (int i = 0; i < cfg.Sites.Count; i++)
                    if (cfg.Sites[i].Url == cfg.ActiveId) { ai = i; break; }
                selIndex = ai >= 0 ? ai : 0;
            }
            RefreshList();
            LoadToUi();
            StartTimer();





            if (Array.IndexOf(Environment.GetCommandLineArgs(), "--tray") >= 0)
            {
                Hide();
                HideTaskbarButton();
            }

            StartWakeListener();

        }


        // 监听「唤醒」命名事件：别的实例被启动时会把本实例唤到前台
        void StartWakeListener()
        {
            Thread t = new Thread(delegate()
            {
                EventWaitHandle ev = null;
                try
                {
                    ev = new EventWaitHandle(false, EventResetMode.AutoReset, Program.WakeEventName);
                    while (true)
                    {
                        if (!ev.WaitOne(60000)) continue;    // 1 分钟超时，循环续等
                        try
                        {
                            this.BeginInvoke((MethodInvoker)delegate { ShowMain(); });
                        }
                        catch { }
                    }
                }
                catch { }
                finally { if (ev != null) ev.Dispose(); }
            });
            t.IsBackground = true;
            t.Start();
        }

        // ------- 界面 -------
        void BuildUi()
        {
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.None;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                   | ControlStyles.OptimizedDoubleBuffer
                   | ControlStyles.SupportsTransparentBackColor, true);
            Text = "中转站余额";
            BackColor = Color.FromArgb(92, 74, 132);
            ForeColor = Fg;
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ClientSize = new Size(1000, 856);
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = false;          // 不置顶，避免挡住其它应用
            Icon = MakeIcon();

            // ===== 左侧：站点列表 =====
            GlassPanel left = new GlassPanel();
            left.SetBounds(0, 0, 300, 856);
            left.BackColor = Th.GradB;
            left.ExtraAlpha = 26;
            Controls.Add(left);

            GlassLabel lt = new GlassLabel();
            lt.BackColor = Color.Transparent;
            lt.Text = "我的中转站";
            lt.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold, GraphicsUnit.Point);
            lt.ForeColor = Color.White;
            lt.BackColor = Color.Transparent;      // 透明，露出面板渐变
            lt.SetBounds(20, 20, 260, 26);
            left.Controls.Add(lt);

            GlassLabel lc = new GlassLabel();
            lc.Name = "lblCount";
            lc.Text = "共 0 个";
            lc.ForeColor = Dim;
            lc.SetBounds(20, 48, 260, 20);
            left.Controls.Add(lc);

            pnlList = new GlassPanel();
            pnlList.SetBounds(0, 76, 288, 692);
            pnlList.AutoScroll = false;       // 关闭原生滚动，改用自绘滚动条
            pnlList.BackColor = Th.GradB;
            pnlList.ExtraAlpha = 0;
            left.Controls.Add(pnlList);

            // 自绘细滚动条（覆盖在列表右侧）
            scrList = new ThinScroll();
            scrList.SetBounds(288, 76, 10, 692);
            scrList.Visible = false;
            left.Controls.Add(scrList);
            scrList.Attach(pnlList);
            pnlList.Paint += PaintRows;
            pnlList.MouseDown += ListMouseDown;
            pnlList.MouseMove += ListMouseMove;
            pnlList.MouseUp += ListMouseUp;
            pnlList.MouseLeave += delegate { SetListPointer(null); };
            pnlList.MouseCaptureChanged += delegate {
                if (!pnlList.Capture && pressedRow >= 0) CancelListGesture();
            };

            btnAdd = MakeButton("＋ 添加站点", 18, 788, 128, 40, CardHi, Fg);
            btnAdd.Click += delegate { AddSite(); };
            left.Controls.Add(btnAdd);

            btnDel = MakeButton("删除", 154, 788, 128, 40, CardHi, Bad);
            btnDel.Click += delegate { DeleteSite(); };
            left.Controls.Add(btnDel);

            // ===== 右侧：详情 =====
            pnlDetail = new GlassPanel();
            pnlDetail.SetBounds(300, 0, 700, 856);
            pnlDetail.BackColor = Th.GradB;
            pnlDetail.ExtraAlpha = 0;
            Controls.Add(pnlDetail);

            lblDetailName = new GlassLabel();
            lblDetailName.Text = "";
            lblDetailName.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold, GraphicsUnit.Point);
            lblDetailName.ForeColor = Fg;
            lblDetailName.SetBounds(20, 18, 464, 34);
            pnlDetail.Controls.Add(lblDetailName);

            lblDetailStatus = new GlassLabel();
            lblDetailStatus.Text = "就绪";
            lblDetailStatus.ForeColor = Muted;
            lblDetailStatus.SetBounds(24, 52, 466, 22);
            pnlDetail.Controls.Add(lblDetailStatus);

            moreOptions = MakeButton("更多站点设置", 508, 22, 172, 38, CardHi, Fg);
            moreOptions.Click += delegate { SetOptionsExpanded(!optionsExpanded); };
            pnlDetail.Controls.Add(moreOptions);

            // 余额卡
            Panel card = new RoundPanel();
            card.SetBounds(20, 90, 660, 170);
            card.BackColor = Card;
            pnlDetail.Controls.Add(card);

            GlassLabel l1 = new GlassLabel();
            l1.BackColor = Color.Transparent;
            l1.Text = "当前余额";
            l1.ForeColor = Muted;
            l1.SetBounds(24, 16, 300, 22);
            card.Controls.Add(l1);

            lblBalance = new GlassLabel();
            lblBalance.Text = "— —";
            lblBalance.ForeColor = Accent;
            lblBalance.Font = new Font("Segoe UI", 30F, FontStyle.Bold, GraphicsUnit.Point);
            lblBalance.SetBounds(20, 40, 620, 72);
            card.Controls.Add(lblBalance);

            lblSub = new GlassLabel();
            lblSub.Text = "当前 API 已用 — · 请求 — 次";
            lblSub.ForeColor = Muted;
            lblSub.SetBounds(24, 112, 620, 22);
            card.Controls.Add(lblSub);

            lblTime = new GlassLabel();
            lblTime.Text = "未查询";
            lblTime.ForeColor = Dim;
            lblTime.SetBounds(24, 138, 620, 20);
            card.Controls.Add(lblTime);

            // 设置卡
            RoundPanel set = connectionCard = new RoundPanel();
            set.SetBounds(20, 276, 660, 300);
            set.BackColor = Card;
            pnlDetail.Controls.Add(set);

            MakeLabel(set, "显示名称", 24, 24, 100);
            txtName = MakeText(set, 128, 20, 508);

            MakeLabel(set, "站点地址", 24, 72, 100);
            txtUrl = MakeText(set, 128, 68, 508);

            MakeLabel(set, "认证方式", 24, 120, 100);
            // 分段按钮组取代下拉框
            ModeSeg seg = new ModeSeg();
            seg.SetBounds(128, 114, 508, 38);
            seg.Items = new string[] { "自动识别", "New-API 令牌", "API Key" };
            seg.SetIndexSilent(0);
            seg.SelectionChanged += delegate { UpdateModeHint(); };
            segMode = seg;
            set.Controls.Add(seg);

            MakeLabel(set, "访问令牌", 24, 172, 100);
            txtToken = MakeText(set, 128, 168, 390);
            txtToken.UseSystemPasswordChar = true;
            chkShow = MakeCheck(set, "显示", 528, 170, 80);
            chkShow.CheckedChanged += delegate { txtToken.UseSystemPasswordChar = !chkShow.Checked; };

            MakeLabel(set, "用户 ID", 24, 220, 100);
            txtUid = MakeText(set, 128, 216, 140);
            MakeHint(set, "New-API 站需要（可留空）", 280, 220, 340);

            lblHintTxt = new GlassLabel();
            lblHintTxt.Text = "";
            lblHintTxt.ForeColor = Dim;
            lblHintTxt.SetBounds(24, 264, 612, 30);
            set.Controls.Add(lblHintTxt);

            // ===== 站点独立设置卡 =====
            RoundPanel scard = siteOptions = new RoundPanel();
            scard.SetBounds(20, 584, 660, 186);
            pnlDetail.Controls.Add(scard);

            GlassLabel sct = new GlassLabel();
            sct.BackColor = Color.Transparent;
            sct.Text = "本站点设置";
            sct.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
            sct.ForeColor = Fg;
            sct.SetBounds(24, 14, 200, 24);
            scard.Controls.Add(sct);

            chkUseGlobal = new NiceCheck();
            chkUseGlobal.Text = "统一使用全局设置";
            chkUseGlobal.SetBounds(24, 46, 260, 26);
            chkUseGlobal.Checked = true;
            chkUseGlobal.CheckedChanged += delegate { UpdateSiteSettingsEnabled(); };
            scard.Controls.Add(chkUseGlobal);

            GlassLabel gd = new GlassLabel();
            gd.BackColor = Color.Transparent;
            gd.Text = "取消勾选后，可为该站点单独设置刷新与预警";
            gd.ForeColor = Dim;
            gd.SetBounds(24, 74, 400, 20);
            scard.Controls.Add(gd);

            // 独立项
            chkSiteAuto = new NiceCheck();
            chkSiteAuto.Text = "自动刷新";
            chkSiteAuto.SetBounds(24, 104, 120, 26);
            scard.Controls.Add(chkSiteAuto);

            lblSiteIntervalTag = new GlassLabel();
            lblSiteIntervalTag.Text = "间隔";
            lblSiteIntervalTag.ForeColor = Muted;
            lblSiteIntervalTag.SetBounds(152, 108, 40, 22);
            scard.Controls.Add(lblSiteIntervalTag);

            txtSiteInterval = MakeNum(scard, 194, 102, 70, 1m, 1440m, 0);
            lblSiteMin = new GlassLabel();
            lblSiteMin.Text = "分钟";
            lblSiteMin.ForeColor = Muted;
            lblSiteMin.SetBounds(272, 108, 50, 22);
            scard.Controls.Add(lblSiteMin);

            chkSiteLow = new NiceCheck();
            chkSiteLow.Text = "余额预警";
            chkSiteLow.SetBounds(340, 104, 120, 26);
            scard.Controls.Add(chkSiteLow);

            lblSiteLowTag = new GlassLabel();
            lblSiteLowTag.Text = "阈值";
            lblSiteLowTag.ForeColor = Muted;
            lblSiteLowTag.SetBounds(468, 108, 40, 22);
            scard.Controls.Add(lblSiteLowTag);

            txtSiteLow = MakeNum(scard, 510, 102, 90, 0m, 1000000m, 2);
            lblSiteLowUnit = new GlassLabel();
            lblSiteLowUnit.Text = "$";
            lblSiteLowUnit.ForeColor = Muted;
            lblSiteLowUnit.SetBounds(608, 108, 30, 22);
            scard.Controls.Add(lblSiteLowUnit);

            // 按钮
            btnQuery = MakeButton("查当前", 20, 782, 212, 46, Accent, AccentInk);
            btnQuery.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
            btnQuery.Click += delegate { DoQuery(); };
            pnlDetail.Controls.Add(btnQuery);

            btnAll = MakeButton("全部查询", 244, 782, 212, 46, CardHi, Fg);
            btnAll.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
            btnAll.Click += delegate { DoQueryAll(); };
            pnlDetail.Controls.Add(btnAll);

            btnSettings = MakeButton("设置", 468, 782, 212, 46, CardHi, Fg);
            btnSettings.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
            btnSettings.Click += delegate { ToggleSettings(); };
            pnlDetail.Controls.Add(btnSettings);

            // ===== 设置面板（覆盖在详情区上方，默认隐藏）=====
            BuildSettingsPanel();

            // ===== 空状态提示 =====
            BuildEmptyHint();

            ResumeLayout();

            ApplyDpiScale();
            AnchorStyles stretch = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Bottom;
            left.Anchor = pnlList.Anchor = scrList.Anchor = pnlDetail.Anchor = pnlSettings.Anchor = stretch;
            btnQuery.Anchor = btnAll.Anchor = btnSettings.Anchor = btnAdd.Anchor = btnDel.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;

            // 双重缓冲，消除首帧白块/闪烁
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            UpdateStyles();
        }

        [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyCaptionTheme(Handle);
        }

        static void ApplyCaptionTheme(IntPtr handle)
        {
            if (SystemInformation.HighContrast) return;
            try
            {
                // DWMWA_CAPTION_COLOR 和 DWMWA_TEXT_COLOR 从 Windows 11 开始支持。
                int caption = ColorTranslator.ToWin32(Color.FromArgb(103, 103, 226));
                int text = ColorTranslator.ToWin32(Color.White);
                if (DwmSetWindowAttribute(handle, 35, ref caption, sizeof(int)) == 0)
                    DwmSetWindowAttribute(handle, 36, ref text, sizeof(int));
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }

        // 拦截擦除背景消息，避免系统用黑色刷底
        protected override void WndProc(ref Message m)
        {
            const int WM_ERASEBKGND = 0x0014;
            if (m.Msg == WM_ERASEBKGND)
            {
                m.Result = (IntPtr)1;    // 声称已擦除，阻止系统刷黑
                return;
            }
            base.WndProc(ref m);
        }

        // 窗口被遮挡/切后台恢复时补绘渐变
        protected override void OnResizeEnd(EventArgs e)
        {
            base.OnResizeEnd(e);
            Invalidate();
            Update();
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            Invalidate();
            Update();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Glass.Surface(this, e.Graphics);
        }
        // 首次显示时强制整体重绘一次，避免自绘控件来不及绘制出现白块
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ForceRepaint();
            if (cfg.RefreshOnStartup) QueryAllSites(false);
        }

        // 从最小化/遮挡恢复时也补一次重绘
        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible) ForceRepaint();
        }

        void BuildSettingsPanel()
        {
            pnlSettings = new GlassPanel();
            pnlSettings.SetBounds(300, 0, 700, 856);
            pnlSettings.BackColor = Th.Side;
            pnlSettings.Visible = false;
            Controls.Add(pnlSettings);

            GlassLabel t = new GlassLabel();
            t.BackColor = Color.Transparent;
            t.Text = "设置";
            t.Font = new Font("Microsoft YaHei UI", 15F, FontStyle.Bold, GraphicsUnit.Point);
            t.ForeColor = Fg;
            t.SetBounds(24, 20, 300, 30);
            pnlSettings.Controls.Add(t);

            GlassLabel sub = new GlassLabel();
            sub.BackColor = Color.Transparent;
            sub.Text = "以下选项对所有站点生效";
            sub.ForeColor = Dim;
            sub.SetBounds(24, 52, 400, 20);
            pnlSettings.Controls.Add(sub);

            // ---- 自动刷新 ----
            Panel c1 = new RoundPanel();
            c1.SetBounds(20, 84, 640, 140);
            pnlSettings.Controls.Add(c1);

            chkAuto = MakeCheck(c1, "自动刷新", 26, 16, 220);
            chkAuto.Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold, GraphicsUnit.Point);
            chkAuto.ForeColor = Fg;
            chkRefreshOnStartup = MakeCheck(c1, "启动时刷新全部站点", 286, 16, 310);
            chkRefreshOnStartup.Font = chkAuto.Font;
            chkRefreshOnStartup.ForeColor = Fg;

            GlassLabel d1 = new GlassLabel();
            d1.BackColor = Color.Transparent;
            d1.Text = "按间隔自动查询全部站点，结果更新到列表与托盘。";
            d1.ForeColor = Dim;
            d1.SetBounds(26, 50, 590, 22);
            c1.Controls.Add(d1);

            GlassLabel d1b = new GlassLabel();
            d1b.BackColor = Color.Transparent;
            d1b.Text = "刷新间隔";
            d1b.ForeColor = Muted;
            d1b.SetBounds(26, 88, 84, 24);
            c1.Controls.Add(d1b);

            numInterval = MakeNum(c1, 114, 84, 76, 1m, 1440m, 0);
            GlassLabel d1c = new GlassLabel();
            d1c.BackColor = Color.Transparent;
            d1c.Text = "分钟";
            d1c.ForeColor = Muted;
            d1c.SetBounds(200, 88, 60, 24);
            c1.Controls.Add(d1c);

            // ---- 余额预警 ----
            Panel c2 = new RoundPanel();
            c2.SetBounds(20, 240, 640, 140);
            pnlSettings.Controls.Add(c2);

            chkLow = MakeCheck(c2, "余额预警", 24, 18, 220);
            chkLow.Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold, GraphicsUnit.Point);
            chkLow.ForeColor = Fg;

            GlassLabel d2 = new GlassLabel();
            d2.BackColor = Color.Transparent;
            d2.Text = "任一站点余额低于阈值时，弹出托盘气泡提醒。";
            d2.ForeColor = Dim;
            d2.SetBounds(26, 50, 590, 22);
            c2.Controls.Add(d2);

            GlassLabel d2b = new GlassLabel();
            d2b.BackColor = Color.Transparent;
            d2b.Text = "预警阈值";
            d2b.ForeColor = Muted;
            d2b.SetBounds(26, 88, 84, 24);
            c2.Controls.Add(d2b);

            numLow = MakeNum(c2, 114, 84, 96, 0m, 1000000m, 2);
            GlassLabel d2c = new GlassLabel();
            d2c.BackColor = Color.Transparent;
            d2c.Text = "$";
            d2c.ForeColor = Muted;
            d2c.SetBounds(220, 88, 60, 24);
            c2.Controls.Add(d2c);

            // ---- 开机自启 ----
            Panel c3 = new RoundPanel();
            c3.SetBounds(20, 396, 640, 124);
            pnlSettings.Controls.Add(c3);

            chkStartup = MakeCheck(c3, "开机自启", 24, 18, 220);
            chkStartup.Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold, GraphicsUnit.Point);
            chkStartup.ForeColor = Fg;

            GlassLabel d3 = new GlassLabel();
            d3.BackColor = Color.Transparent;
            d3.Text = "开机后以托盘模式在后台启动，不弹出主窗口。";
            d3.ForeColor = Dim;
            d3.SetBounds(26, 50, 590, 22);
            c3.Controls.Add(d3);

            // ---- 关闭窗口后保持后台运行 ----
            Panel c4 = new RoundPanel();
            c4.SetBounds(20, 532, 640, 124);
            pnlSettings.Controls.Add(c4);

            chkCloseTray = MakeCheck(c4, "关闭窗口后保持后台运行", 24, 18, 380);
            chkCloseTray.Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold, GraphicsUnit.Point);
            chkCloseTray.ForeColor = Fg;

            GlassLabel d4 = new GlassLabel();
            d4.BackColor = Color.Transparent;
            d4.Text = "开启后点右上角 ✕ 会缩到托盘继续监控余额；关闭则直接退出程序。";
            d4.ForeColor = Dim;
            d4.SetBounds(26, 50, 590, 22);
            c4.Controls.Add(d4);

            GlassLabel d4b = new GlassLabel();
            d4b.BackColor = Color.Transparent;
            d4b.Text = "退出方式：右键托盘图标 → 退出";
            d4b.ForeColor = Color.FromArgb(70, 82, 100);
            d4b.SetBounds(26, 78, 590, 20);
            c4.Controls.Add(d4b);

            // ---- 操作按钮 ----
            Button back = MakeButton("返回", 20, 670, 150, 42, CardHi, Fg);
            back.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
            back.Click += delegate { ToggleSettings(); };
            pnlSettings.Controls.Add(back);

            Button save = MakeButton("保存设置", 186, 670, 170, 42, Accent, AccentInk);
            save.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
            save.Click += delegate { SaveFromUi(true); SetDetailStatus("设置已保存", Accent); ToggleSettings(); };
            pnlSettings.Controls.Add(save);
        }

        void ToggleSettings()
        {
            bool show = !pnlSettings.Visible;
            if (show) SaveFromUi(false);          // 进设置前先存当前站点编辑
            pnlSettings.Visible = show;
            pnlDetail.Visible = !show;
            btnSettings.Text = show ? "⚙ 返回" : "⚙ 设置";
            if (show) LoadSettingsToUi();          // 打开时刷新为最新配置
        }

        sealed class SiteRow
        {
            public string TName, TBal, TInfo;
            public Color CBal, CInfo = Color.FromArgb(216, 204, 245);
            public Font FBal;
        }

        Point? listPointer;
        Point pressPoint;
        int pressedRow = -1;

        // Invert the insertion preview: a visible slot maps to an item in the saved order.
        int RowAtSlot(int slot)
        {
            if (!_reordering) return slot;
            if (slot == _dragTo) return _dragFrom;
            if (_dragFrom < _dragTo && slot >= _dragFrom && slot < _dragTo) return slot + 1;
            if (_dragTo < _dragFrom && slot > _dragTo && slot <= _dragFrom) return slot - 1;
            return slot;
        }

        int SlotAt(Point point)
        {
            if (!pnlList.ClientRectangle.Contains(point)) return -1;
            int slot = (point.Y + scrList.ScrollY) / RowH;
            return slot < rows.Count ? slot : -1;
        }

        void PaintRows(object sender, PaintEventArgs e)
        {
            int offset = scrList.ScrollY;
            int first = (offset + e.ClipRectangle.Top) / RowH;
            int end = Math.Min(rows.Count, (offset + e.ClipRectangle.Bottom + RowH - 1) / RowH);
            int hover = listPointer.HasValue ? SlotAt(listPointer.Value) : -1;
            int width = pnlList.ClientSize.Width;
            Graphics g = e.Graphics;
            const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            for (int slot = first; slot < end; slot++)
            {
                int index = RowAtSlot(slot);
                SiteRow row = rows[index];
                int y = slot * RowH - offset;
                bool selected = index == selIndex;
                int alpha = index == _dragFrom ? 76 : selected ? 56 : slot == hover ? 28 : 0;
                if (alpha > 0)
                    Round.Fill(g, new Rectangle(6, y + 4, width - 12, RowH - 8), 8, Color.FromArgb(alpha, Color.White));
                using (Brush grip = new SolidBrush(Color.FromArgb(selected ? 230 : 115, Color.White)))
                {
                    for (int i = 0; i < 3; i++) g.FillRectangle(grip, 7, y + 38 + i * 7, 12, 2);
                }
                TextRenderer.DrawText(g, row.TName, FontRowName, new Rectangle(26, y + 12, width - 36, 22), Color.White, flags);
                TextRenderer.DrawText(g, row.TBal, row.FBal, new Rectangle(26, y + 32, width - 36, 26), row.CBal, flags);
                TextRenderer.DrawText(g, row.TInfo, FontRowInfo, new Rectangle(26, y + 62, width - 36, 20), row.CInfo, flags);
            }
        }

        void SetListPointer(Point? point)
        {
            int before = listPointer.HasValue ? SlotAt(listPointer.Value) : -1;
            listPointer = point;
            int after = point.HasValue ? SlotAt(point.Value) : -1;
            if (before != after) pnlList.Invalidate();
        }

        void ListMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            pressedRow = SlotAt(e.Location);
            if (pressedRow < 0) return;
            pressPoint = e.Location;
            pnlList.Capture = true;
        }

        void ListMouseMove(object sender, MouseEventArgs e)
        {
            SetListPointer(e.Location);
            if (pressedRow < 0) return;
            if (!_reordering && (Math.Abs(e.X - pressPoint.X) > 4 || Math.Abs(e.Y - pressPoint.Y) > 4))
                BeginDrag(pressedRow);
            if (_reordering) UpdateDrag(e);
        }

        void ListMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || pressedRow < 0) return;
            int index = pressedRow;
            pressedRow = -1;
            pnlList.Capture = false;
            pnlList.Cursor = Cursors.Hand;
            if (_reordering) { UpdateDrag(e); EndDrag(); }
            else if (index == SlotAt(e.Location)) SelectSite(index);
        }

        void CancelListGesture()
        {
            pressedRow = _dragFrom = _dragTo = -1;
            _reordering = false;
            pnlList.Capture = false;
            pnlList.Cursor = Cursors.Hand;
            pnlList.Invalidate();
        }

        void RefreshList() { RefreshList(false); }

        void RefreshList(bool querying)
        {
            if (pressedRow >= 0 || _reordering) CancelListGesture();
            rows.Clear();
            for (int i = 0; i < cfg.Sites.Count; i++)
            {
                Station s = cfg.Sites[i];
                SiteRow row = new SiteRow();
                row.TName = s.DisplayName;
                row.TInfo = Station.HostOf(s.Url);
                row.CBal = Color.White;
                row.FBal = FontBig;

                if (IsBlank(s))
                {
                    row.TBal = "未填写";
                    row.CBal = Dim;
                    row.FBal = TinyFont;
                }
                else if (results.ContainsKey(s.Id) && results[s.Id] != null)
                {
                    Bal r = results[s.Id];
                    if (r.Ok)
                    {
                        row.TBal = r.MoneyText;
                        row.CBal = Color.White;
                        row.FBal = FontBig;
                        row.TInfo = "当前 API 已用 " + r.Fmt(r.UsedMoney);
                    }
                    else
                    {
                        row.TBal = s.LastBalance == null ? "查询失败" : s.LastBalance.MoneyText;
                        row.CBal = s.LastBalance == null ? Bad : Warn;
                        row.FBal = s.LastBalance == null ? TinyFont : FontBig;
                        row.TInfo = s.LastBalance == null ? Station.HostOf(s.Url) : "刷新失败 · 上次余额";
                    }
                }
                else if (querying)
                {
                    row.TBal = "查询中…";
                    row.CBal = Warn;
                    row.FBal = TinyFont;
                }
                else
                {
                    row.TBal = "未查询";
                    row.CBal = Dim;
                    row.FBal = TinyFont;
                }

                rows.Add(row);
            }

            GlassLabel lblCount = FindIn(pnlList.Parent, "lblCount") as GlassLabel;
            if (lblCount != null) lblCount.Text = "共 " + cfg.Sites.Count + " 个";

            scrList.ContentHeight = rows.Count * RowH;
            scrList.ScrollTo(scrList.ScrollY);
            pnlList.Invalidate();
            if (tray != null && tray.ContextMenuStrip != null && tray.ContextMenuStrip.Visible)
                UpdateBalanceMenu(tray.ContextMenuStrip);
        }

        static Control FindIn(Control parent, string name)
        {
            if (parent == null) return null;
            foreach (Control c in parent.Controls)
            {
                if (c.Name == name) return c;
                Control r = FindIn(c, name);
                if (r != null) return r;
            }
            return null;
        }

        // ---- 拖动排序状态 ----
        int _dragFrom = -1;
        int _dragTo = -1;
        bool _reordering = false;
        const int RowH = 92;

        void BeginDrag(int idx)
        {
            // 拖动前先把当前正在编辑的内容保存到原选中站点
            SaveFromUi(false);

            _reordering = true;
            _dragFrom = idx;
            _dragTo = idx;
            pnlList.Cursor = Cursors.SizeNS;
            pnlList.Invalidate();
            SetDetailStatus("拖动到目标位置后松开即可排序", Warn);
        }

        void UpdateDrag(MouseEventArgs e)
        {
            if (!_reordering || _dragFrom < 0) return;
            if (rows.Count == 0) return;

            // 鼠标在列表内的绝对 Y（含滚动偏移）
            int target = (e.Y + scrList.ScrollY) / RowH;
            target = Math.Max(0, Math.Min(rows.Count - 1, target));

            if (target == _dragTo) return;
            _dragTo = target;

            pnlList.Invalidate();
        }

        void EndDrag()
        {
            if (!_reordering) return;
            _reordering = false;
            if (_dragFrom >= 0 && _dragTo >= 0 && _dragFrom != _dragTo)
            {
                // 仅调整数组顺序，不调用 SaveFromUi ——
                // 界面此刻显示的仍是拖动前的站点，若此时保存会把它的内容写进新位置。
                Station moved = cfg.Sites[_dragFrom];
                cfg.Sites.RemoveAt(_dragFrom);
                cfg.Sites.Insert(_dragTo, moved);

                selIndex = _dragTo;
                cfg.ActiveId = moved.Url;
                try { cfg.Save(cfgPath); } catch { }      // 只落盘顺序，不回写界面字段
                SetDetailStatus("已调整顺序：" + moved.DisplayName + " → 第 " + (_dragTo + 1) + " 位", Accent);
            }
            _dragFrom = -1;
            _dragTo = -1;
            RefreshList();
            LoadToUi();
        }

        void SelectSite(int idx)
        {
            if (idx < 0 || idx >= cfg.Sites.Count) return;
            if (idx == selIndex) return;           // 已是当前项，无需刷新
            SaveSiteOnly();                        // 只存数据，不重建定时器
            selIndex = idx;
            cfg.ActiveId = cfg.Sites[idx].Url;
            RefreshList();
            LoadToUi();
            SetDetailStatus("已选择：" + cfg.Sites[idx].DisplayName, Muted);
        }

        void AddSite()
        {
            SaveFromUi(false);
            Station s = new Station();
            s.Id = Guid.NewGuid().ToString("N");
            s.Name = "";
            s.Url = "";
            s.Token = "";
            s.AuthMode = "auto";
            s.Divider = 500000m;
            s.Currency = "$";
            cfg.Sites.Add(s);
            selIndex = cfg.Sites.Count - 1;
            cfg.ActiveId = s.Url;
            RefreshList();
            LoadToUi();
            txtUrl.Focus();
            SetDetailStatus("已添加新站点，请填写地址与令牌", Warn);
        }

        void DeleteSite()
        {
            if (selIndex < 0 || selIndex >= cfg.Sites.Count) { SetDetailStatus("请先选择一个站点", Warn); return; }
            Station s = cfg.Sites[selIndex];
            if (!ConfirmDialog.Ask(this, "删除站点",
                    "确定删除「" + s.DisplayName + "」？此操作不可撤销。",
                    "删除", "取消", true)) return;

            int removedIndex = cfg.Sites.IndexOf(s);
            if (removedIndex < 0) return;
            string previousActiveId = cfg.ActiveId;
            cfg.Sites.RemoveAt(removedIndex);
            int nextIndex = Math.Min(removedIndex, cfg.Sites.Count - 1);
            cfg.ActiveId = nextIndex >= 0 ? cfg.Sites[nextIndex].Url : "";
            // 表单仍属于被删站点，此处只保存列表，不能从表单回写。
            try { cfg.Save(cfgPath); }
            catch (Exception ex)
            {
                cfg.Sites.Insert(removedIndex, s);
                cfg.ActiveId = previousActiveId;
                SetDetailStatus("删除未保存：" + ex.Message, Bad);
                return;
            }
            results.Remove(s.Id);
            selIndex = nextIndex;
            RefreshList();
            LoadToUi();
            SetDetailStatus("已删除", Warn);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern int ShowScrollBar(IntPtr hWnd, int wBar, bool bShow);

        // 隐藏 pnlList 的原生滚动条
        void HideNativeScroll()
        {
            if (pnlList == null) return;
            try
            {
                ShowScrollBar(pnlList.Handle, 0, false);   // SB_BOTH
            }
            catch { }
        }

        void ApplyDpiScale()
        {
            float k = 1f;
            try { k = this.DeviceDpi / 96f; } catch { k = 1f; }
            if (k <= 1.001f || k > 4f) return;
            ScaleTree(this, k);
            ClientSize = new Size((int)Math.Round(ClientSize.Width * k), (int)Math.Round(ClientSize.Height * k));
        }

        static void ScaleTree(Control parent, float k)
        {
            foreach (Control c in parent.Controls)
            {
                c.Bounds = new Rectangle(
                    (int)Math.Round(c.Left * k),
                    (int)Math.Round(c.Top * k),
                    (int)Math.Round(c.Width * k),
                    (int)Math.Round(c.Height * k));
                RoundedTextBox field = c as RoundedTextBox;
                if (field != null)
                {
                    Rectangle rect = field.BoxRect;
                    field.BoxRect = new Rectangle((int)Math.Round(rect.X * k), (int)Math.Round(rect.Y * k),
                                                  (int)Math.Round(rect.Width * k), (int)Math.Round(rect.Height * k));
                }
                if (c.Font != null)
                    c.Font = new Font(c.Font.FontFamily, c.Font.Size * k, c.Font.Style, c.Font.Unit);
                if (c.Controls.Count > 0) ScaleTree(c, k);
            }
        }

        Label MakeLabel(Control p, string t, int x, int y, int w)
        {
            GlassLabel l = new GlassLabel();
            l.BackColor = Color.Transparent;
            l.Text = t; l.ForeColor = Muted;
            l.SetBounds(x, y, w, 18);
            p.Controls.Add(l);
            return l;
        }
        Label MakeHint(Control p, string t, int x, int y, int w)
        {
            GlassLabel l = new GlassLabel();
            l.BackColor = Color.Transparent;
            l.Text = t; l.ForeColor = Dim;
            l.SetBounds(x, y, w, 18);
            p.Controls.Add(l);
            return l;
        }
        TextBox MakeText(Control p, int x, int y, int w)
        {
            return MakeField(p, x, y, w, 11);
        }

        TextBox MakeNum(Control p, int x, int y, int w, decimal min, decimal max, int dec)
        {
            return MakeField(p, x, y, w, 12);
        }

        RoundedTextBox MakeField(Control p, int x, int y, int w, int inset)
        {
            RoundedTextBox t = new RoundedTextBox();
            t.BorderStyle = BorderStyle.None;
            t.ForeColor = Color.White;
            t.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            t.BoxRect = new Rectangle(x, y, w, 34);
            t.SetBounds(x + inset, y + 8, w - inset * 2, t.PreferredHeight);
            t.BackColor = Glass.SurfaceColor(p, new Point(x + w / 2, y + 17), 41);
            p.Controls.Add(t);
            RoundPanel panel = p as RoundPanel;
            if (panel != null) panel.AddField(t);
            return t;
        }

        static decimal ReadNum(TextBox t, decimal def, decimal min, decimal max)
        {
            if (t == null) return def;
            string str = (t.Text ?? "").Trim();
            double v;
            if (!double.TryParse(str, out v)) return def;
            decimal d;
            try { d = (decimal)v; } catch { return def; }
            if (d < min) return min;
            if (d > max) return max;
            return d;
        }
        CheckBox MakeCheck(Control p, string t, int x, int y, int w)
        {
            NiceCheck c = new NiceCheck();
            c.Text = t;
            c.SetBounds(x, y, w, 26);
            p.Controls.Add(c);
            return c;
        }
        Button MakeButton(string t, int x, int y, int w, int h, Color back, Color fore)
        {
            RoundButton b = new RoundButton();
            b.Text = t;
            b.SetBounds(x, y, w, h);
            bool primary = back == Accent;
            b.BackNormal = Color.FromArgb(primary ? 240 : 46, Color.White);
            b.BackHover = Color.FromArgb(primary ? 255 : 68, Color.White);
            b.BackDown = Color.FromArgb(primary ? 216 : 32, Color.White);
            b.ForeNormal = fore;
            return b;
        }

        // 优先使用嵌入的 app.ico 资源；缺失时退回代码绘制
        internal static Icon _appIcon;
        internal static Icon AppIcon
        {
            get
            {
                if (_appIcon != null) return _appIcon;
                try
                {
                    System.Reflection.Assembly asm = System.Reflection.Assembly.GetExecutingAssembly();
                    using (Stream st = asm.GetManifestResourceStream("app.ico"))
                    {
                        if (st != null) _appIcon = new Icon(st, 32, 32);
                    }
                    if (_appIcon == null)
                    {
                        string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
                        string ico = Path.Combine(exeDir, "app.ico");
                        if (File.Exists(ico)) _appIcon = new Icon(ico, 32, 32);
                    }
                }
                catch { }
                return _appIcon;
            }
        }

        Icon MakeIcon()
        {
            Icon embedded = AppIcon;
            if (embedded != null) return embedded;

            // 兜底：代码绘制
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                g.Clear(Color.Transparent);
                using (SolidBrush br = new SolidBrush(Accent)) g.FillEllipse(br, 1, 1, 30, 30);
                using (SolidBrush br = new SolidBrush(Th.AccentInk)) g.FillEllipse(br, 5, 5, 22, 22);
                using (SolidBrush br = new SolidBrush(Accent))
                using (Font f = new Font("Segoe UI", 13F, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    StringFormat sf = new StringFormat();
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString("$", f, br, new RectangleF(5, 5, 22, 22), sf);
                }
            }
            return Icon.FromHandle(bmp.GetHicon());
        }

        void BuildTray()
        {
            tray = new NotifyIcon();
            tray.Icon = MakeIcon();
            tray.Text = "中转站余额";
            tray.Visible = true;
            tray.DoubleClick += delegate { ShowMain(); };

            // 主题化托盘菜单
            ThemedMenu m = new TrayMenu();
            m.CornerRadius = 16 * m.DeviceDpi / 96;
            m.Renderer = new TrayRenderer(m);
            m.Padding = new Padding(6);
            int dpi = m.DeviceDpi;
            int width = 360 * dpi / 96;
            ToolStripLabel heading = new TrayHeading { Text = "站点余额" };
            heading.AutoSize = false;
            heading.Size = new Size(width, 52 * dpi / 96);
            heading.TextAlign = ContentAlignment.MiddleLeft;
            heading.Padding = new Padding(16 * dpi / 96, 0, 0, 0);
            heading.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
            m.Items.Add(heading);
            m.Items.Add(new ToolStripSeparator { Margin = Padding.Empty });
            balanceStart = m.Items.Count;
            m.Items.Add(new ToolStripSeparator { Margin = Padding.Empty });
            ToolStripMenuItem choose = new TrayLink { Text = "选择展示站点…" };
            choose.AutoSize = false;
            choose.Size = new Size(width, 42 * dpi / 96);
            choose.Padding = new Padding(12, 5, 0, 5);
            choose.Click += delegate { m.Close(); ChooseTraySites(); };
            m.Items.Add(choose);
            FlowLayoutPanel bar = new TrayActionBar();
            bar.WrapContents = false;
            bar.Size = new Size(width, 46 * dpi / 96);
            string[] actions = { "主界面", "刷新全部", "退出" };
            for (int i = 0; i < actions.Length; i++)
            {
                int action = i;
                TrayActionButton button = new TrayActionButton(action);
                button.Text = actions[i];
                button.AccessibleName = actions[i];
                button.Font = m.Font;
                button.Margin = Padding.Empty;
                button.Size = new Size((i + 1) * width / actions.Length - i * width / actions.Length, bar.Height);
                button.Click += delegate {
                    m.Close();
                    if (action == 0) ShowMain();
                    else if (action == 1) DoQueryAll();
                    else ExitApp();
                };
                bar.Controls.Add(button);
            }
            ToolStripControlHost footer = new ToolStripControlHost(bar);
            footer.Margin = Padding.Empty;
            footer.AutoSize = false;
            footer.Size = bar.Size;
            m.Items.Add(footer);
            m.Opening += delegate { UpdateBalanceMenu(m); };
            tray.ContextMenuStrip = m;
            tray.BalloonTipClicked += delegate { ShowMain(); };
            // 关闭窗口：按设置决定「缩到托盘」还是「直接退出」
            this.FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (!exiting && cfg.CloseToTray)
                {
                    e.Cancel = true;
                    HideToTray();
                    return;
                }
                SaveBalances();
                try { if (timer != null) timer.Stop(); } catch { }
                if (tray != null) { tray.Visible = false; }
            };
        }

        // Each child paints the same slice of the menu background, including hosted controls.
        static void TrayGradient(Graphics graphics, Size menuSize, Point offset, Size size)
        {
            if (menuSize.IsEmpty || size.IsEmpty) return;
            Rectangle entire = new Rectangle(-offset.X, -offset.Y, menuSize.Width, menuSize.Height);
            using (LinearGradientBrush brush = new LinearGradientBrush(entire, Th.GradA, Th.GradC, 45f))
            {
                brush.InterpolationColors = new ColorBlend(3) { Colors = new[] { Th.GradA, Th.GradB, Th.GradC }, Positions = new[] { 0f, .52f, 1f } };
                graphics.FillRectangle(brush, new Rectangle(Point.Empty, size));
            }
        }

        static void TrayChip(Graphics g, Rectangle area, int dpi, bool hot)
        {
            int inset = Math.Max(2, 3 * dpi / 96);
            area.Inflate(-inset, -inset);
            Round.FillBorder(g, area, Math.Min(area.Height / 2, 13 * dpi / 96),
                Color.FromArgb(hot ? 112 : 53, 52, 24, 100), Color.FromArgb(hot ? 160 : 76, Color.White), 1);
        }

        sealed class TrayMenu : ThemedMenu
        {
            protected override void OnLayout(LayoutEventArgs e)
            {
                base.OnLayout(e);
                foreach (ToolStripItem item in Items)
                {
                    if (!item.Available || item is ToolStripSeparator) continue;
                    int left = Math.Max(0, (ClientSize.Width - item.Width) / 2);
                    Point origin = new Point(left, item.Bounds.Top);
                    SetItemLocation(item, origin);
                    // Menu items can shift by the framework's internal check/image gutter.
                    if (item.Bounds.Left != left)
                        SetItemLocation(item, new Point(left + (left - item.Bounds.Left), origin.Y));
                }
            }
        }

        sealed class TrayLink : ToolStripMenuItem
        {
            protected override void OnPaint(PaintEventArgs e)
            {
                TrayGradient(e.Graphics, Owner.ClientSize, Bounds.Location, Size);
                TrayChip(e.Graphics, new Rectangle(Point.Empty, Size), Owner.DeviceDpi, Selected || Pressed);
                int inset = 17 * Owner.DeviceDpi / 96;
                TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(inset, 0, Width - 2 * inset, Height), Th.Fg,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            }
        }

        sealed class TrayRenderer : ThemedRenderer
        {
            public TrayRenderer(ThemedMenu menu) : base(menu) { }
            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            {
                TrayGradient(e.Graphics, e.ToolStrip.ClientSize, Point.Empty, e.ToolStrip.ClientSize);
            }
            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                TrayGradient(e.Graphics, e.ToolStrip.ClientSize, e.Item.Bounds.Location, e.Item.Size);
                TrayChip(e.Graphics, new Rectangle(Point.Empty, e.Item.Size), e.ToolStrip.DeviceDpi, e.Item.Selected || e.Item.Pressed);
            }
            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                TrayGradient(e.Graphics, e.ToolStrip.ClientSize, e.Item.Bounds.Location, e.Item.Size);
            }
        }

        sealed class TrayHeading : ToolStripLabel
        {
            protected override void OnPaint(PaintEventArgs e)
            {
                TrayGradient(e.Graphics, Owner.ClientSize, Bounds.Location, Size);
                Rectangle label = new Rectangle(Padding.Left, 0, Width - Padding.Horizontal, Height);
                TextRenderer.DrawText(e.Graphics, Text, Font, label, Th.Fg, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }
        }

        sealed class TrayActionBar : FlowLayoutPanel
        {
            protected override void OnPaintBackground(PaintEventArgs e)
            {
                if (Parent == null) { base.OnPaintBackground(e); return; }
                TrayGradient(e.Graphics, Parent.ClientSize, Location, ClientSize);
            }
        }

        sealed class TrayActionButton : Button
        {
            readonly int action;
            bool hovered;
            public TrayActionButton(int index)
            {
                action = index;
                FlatStyle = FlatStyle.Flat;
                FlatAppearance.BorderSize = 0;
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            }
            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; Invalidate(); }
            protected override void OnPaint(PaintEventArgs e)
            {
                if (Parent == null || Parent.Parent == null) return;
                Graphics g = e.Graphics;
                TrayGradient(g, Parent.Parent.ClientSize, new Point(Parent.Left + Left, Parent.Top + Top), ClientSize);
                TrayChip(g, ClientRectangle, DeviceDpi, hovered || (Focused && ShowFocusCues));
                float scale = DeviceDpi / 96f;
                int textWidth = TextRenderer.MeasureText(g, Text, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
                int iconCenter = (Width - textWidth - (int)(23 * scale)) / 2 + (int)(8 * scale);
                if (action == 2)
                {
                    GraphicsState state = g.Save();
                    g.TranslateTransform(iconCenter, Height / 2f);
                    g.ScaleTransform(scale, scale);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (Pen pen = new Pen(Th.Fg, 1.6f))
                    {
                        g.DrawLines(pen, new Point[] { new Point(-1, -7), new Point(-7, -7), new Point(-7, 7), new Point(-1, 7) });
                        g.DrawLine(pen, -2, 0, 8, 0);
                        g.DrawLines(pen, new Point[] { new Point(4, -4), new Point(8, 0), new Point(4, 4) });
                    }
                    g.Restore(state);
                }
                else
                {
                    int half = (int)(12 * scale);
                    TextRenderer.DrawText(g, action == 0 ? "\uE737" : "\uE72C", BalanceMenuRow.IconFont,
                        new Rectangle(iconCenter - half, 0, half * 2, Height), Th.Fg, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                int left = iconCenter + (int)(14 * scale);
                TextRenderer.DrawText(g, Text, Font, new Rectangle(left, 0, Width - left, Height), Th.Fg,
                    TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter);
            }
        }

        sealed class BalanceMenuRow : ToolStripMenuItem
        {
            internal static readonly Font IconFont = new Font("Segoe MDL2 Assets", 10F);
            static readonly Font NameFont = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            static readonly Font TimeFont = new Font("Microsoft YaHei UI", 9F);
            static readonly Font MoneyFont = new Font("Segoe UI", 18F, FontStyle.Bold);
            public string StationName, Updated, Amount;
            readonly int dpi;

            public BalanceMenuRow(int menuDpi)
            {
                dpi = menuDpi;
                AutoSize = false;
                Size = new Size(Px(360), Px(73));
            }
            int Px(int value) { return value * dpi / 96; }
            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                TrayGradient(g, Owner.ClientSize, Bounds.Location, Size);
                TrayChip(g, new Rectangle(Point.Empty, Size), dpi, Selected || Pressed);
                int left = Px(17), right = Width - Px(35);
                TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
                int amountWidth = Math.Min(Width - Px(135), Math.Max(Px(112), TextRenderer.MeasureText(g, Amount, MoneyFont, Size.Empty, flags).Width + Px(4)));
                int nameWidth = right - amountWidth - left - Px(8);
                TextRenderer.DrawText(g, StationName, NameFont, new Rectangle(left, Px(9), nameWidth, Px(30)), Th.Fg, flags);
                TextRenderer.DrawText(g, Updated, TimeFont, new Rectangle(left, Px(40), nameWidth, Px(22)), Th.Muted, flags);
                TextRenderer.DrawText(g, Amount, MoneyFont, new Rectangle(right - amountWidth, 0, amountWidth, Height), Th.Accent, flags | TextFormatFlags.Right);
                int x = Width - Px(19), y = Height / 2;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen pen = new Pen(Th.Dim, Math.Max(1, Px(2))))
                    g.DrawLines(pen, new Point[] { new Point(x - Px(2), y - Px(4)), new Point(x + Px(2), y), new Point(x - Px(2), y + Px(4)) });
            }
        }

        int balanceStart;

        void UpdateBalanceMenu(ContextMenuStrip menu)
        {
            menu.SuspendLayout();
            try
            {
                int next = balanceStart;
                foreach (Station site in cfg.Sites)
                {
                    if (next - balanceStart == Config.TrayLimit) break;
                    if (cfg.TraySiteIds != null && !cfg.TraySiteIds.Contains(site.Id)) continue;
                    Bal result;
                    if (IsBlank(site) || !results.TryGetValue(site.Id, out result) || result == null || !result.Ok)
                        continue;

                    BalanceMenuRow item;
                    if (!(menu.Items[next] is BalanceMenuRow))
                    {
                        item = new BalanceMenuRow(menu.DeviceDpi);
                        item.Click += OpenTrayStation;
                        menu.Items.Insert(next, item);
                    }
                    else item = (BalanceMenuRow)menu.Items[next];

                    item.Tag = site.Id;
                    item.StationName = site.DisplayName.Replace('\r', ' ').Replace('\n', ' ');
                    item.Amount = result.MoneyText;
                    item.Updated = "更新于 " + result.QueryTime.ToString(result.QueryTime.Date == DateTime.Today ? "HH:mm" : "MM-dd HH:mm");
                    item.AccessibleName = item.StationName + "，" + item.Amount + "，" + item.Updated;
                    item.Invalidate();
                    next++;
                }
                while (menu.Items[next] is BalanceMenuRow) menu.Items[next].Dispose();
                menu.Items[0].Text = next == balanceStart ? "暂无已查到的余额" : "站点余额";
            }
            finally { menu.ResumeLayout(); }
        }

        sealed class TrayChoiceRow : CheckBox
        {
            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                Glass.Surface(this, g);
                int unit = Math.Max(14, Height * 43 / 100);
                Rectangle box = new Rectangle(unit * 2 / 3, (Height - unit) / 2, unit, unit);
                Color checkFill = Enabled ? Th.Accent : Th.Dim;
                if (Checked) Round.FillBorder(g, ClientRectangle, Height / 3, Color.FromArgb(65, 49, 18, 109), Color.FromArgb(95, Color.White), 1);
                Round.FillBorder(g, box, 4, Checked ? checkFill : Color.FromArgb(35, Color.White), Checked ? checkFill : Th.Muted, 1);
                if (Checked)
                {
                    using (Pen pen = new Pen(Th.AccentInk, unit / 8f))
                        g.DrawLines(pen, new Point[] { new Point(box.Left + unit / 5, box.Top + unit / 2), new Point(box.Left + unit * 2 / 5, box.Top + unit * 7 / 10), new Point(box.Left + unit * 4 / 5, box.Top + unit / 3) });
                }
                Rectangle label = new Rectangle(box.Right + unit / 2, 0, Width - box.Right - unit, Height);
                TextRenderer.DrawText(g, Text, Font, label, Enabled ? Th.Fg : Th.Muted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -2, -2));
            }
        }

        void ChooseTraySites()
        {
            using (Form dialog = new Form())
            {
                dialog.Text = "选择展示站点";
                dialog.Font = new Font("Microsoft YaHei UI", 10F);
                dialog.BackColor = Th.Card;
                dialog.ForeColor = Th.Fg;
                dialog.FormBorderStyle = FormBorderStyle.None;
                dialog.ControlBox = false;
                dialog.ShowInTaskbar = false;
                Action roundWindow = delegate {
                    if (dialog.ClientSize.Width < 1 || dialog.ClientSize.Height < 1) return;
                    using (GraphicsPath outline = Round.Path(dialog.ClientRectangle, 18 * dialog.DeviceDpi / 96))
                        dialog.Region = new Region(outline);
                };
                dialog.HandleCreated += delegate { roundWindow(); };
                dialog.SizeChanged += delegate { if (dialog.IsHandleCreated) roundWindow(); };
                dialog.MaximizeBox = dialog.MinimizeBox = false;
                dialog.StartPosition = FormStartPosition.CenterScreen;
                dialog.AutoScaleDimensions = new SizeF(96, 96);
                dialog.AutoScaleMode = AutoScaleMode.Dpi;
                dialog.ClientSize = new Size(430, 391);
                using (Bitmap backdrop = (Bitmap)Th.GradientBitmap(dialog.ClientSize).Clone())
                {
                    dialog.BackgroundImage = backdrop;
                    dialog.BackgroundImageLayout = ImageLayout.Stretch;
                    try { ShowTrayPicker(dialog); }
                    finally { dialog.BackgroundImage = null; }
                }
            }
        }

        static void EnablePickerDrag(Form dialog, params Control[] surfaces)
        {
            Point grabOffset = Point.Empty;
            Control active = null;
            foreach (Control surface in surfaces)
            {
                surface.MouseDown += delegate(object sender, MouseEventArgs e) {
                    if (e.Button != MouseButtons.Left) return;
                    Point start = surface.PointToScreen(e.Location);
                    grabOffset = new Point(start.X - dialog.Left, start.Y - dialog.Top);
                    active = surface;
                    surface.Capture = true;
                };
                surface.MouseMove += delegate(object sender, MouseEventArgs e) {
                    if (active != surface || !surface.Capture || e.Button != MouseButtons.Left) return;
                    Point cursor = surface.PointToScreen(e.Location);
                    dialog.Location = new Point(cursor.X - grabOffset.X, cursor.Y - grabOffset.Y);
                };
                surface.MouseUp += delegate(object sender, MouseEventArgs e) {
                    if (active == surface && e.Button == MouseButtons.Left) surface.Capture = false;
                };
                surface.MouseCaptureChanged += delegate { if (active == surface && !surface.Capture) active = null; };
            }
        }

        void ShowTrayPicker(Form dialog)
        {
            Func<string, Rectangle, RoundButton> button = delegate(string caption, Rectangle area) {
                RoundButton b = new RoundButton { Text = caption, Bounds = area, Radius = 14 };
                return b;
            };
            RoundPanel modes = new RoundPanel { Radius = 17, Bounds = new Rectangle(20, 15, 390, 38) };
            RoundButton automatic = button("自动展示", new Rectangle(5, 4, 189, 30));
            RoundButton manual = button("手动选择", new Rectangle(196, 4, 189, 30));
            modes.Controls.AddRange(new Control[] { automatic, manual });
            Label title = new Label { Text = "全部站点", BackColor = Color.Transparent, Bounds = new Rectangle(21, 67, 162, 28), TextAlign = ContentAlignment.MiddleLeft };
            Label count = new Label { BackColor = Color.Transparent, ForeColor = Th.Fg, Bounds = new Rectangle(221, 67, 189, 28), TextAlign = ContentAlignment.MiddleRight };
            GlassPanel list = new GlassPanel { AutoScroll = true, Bounds = new Rectangle(20, 104, 390, 186) };
            Label hint = new Label { BackColor = Color.Transparent, ForeColor = Th.Fg, Bounds = new Rectangle(20, 299, 390, 28), TextAlign = ContentAlignment.MiddleLeft };
            RoundButton cancel = button("取消", new Rectangle(230, 349, 80, 32));
            RoundButton ok = button("保存", new Rectangle(320, 349, 90, 32));
            ok.DialogResult = DialogResult.OK;
            cancel.DialogResult = DialogResult.Cancel;
            Action<RoundButton, bool> styleButton = delegate(RoundButton btn, bool prominent) {
                btn.BackNormal = prominent ? Th.Accent : Color.FromArgb(42, Color.White);
                btn.BackHover = prominent ? Color.White : Color.FromArgb(72, Color.White);
                btn.BackDown = prominent ? Th.Accent2 : Color.FromArgb(85, Th.AccentInk);
                btn.ForeNormal = prominent ? Th.AccentInk : Th.Fg;
            };
            styleButton(ok, true);
            styleButton(cancel, false);
            bool autoMode = cfg.TraySiteIds == null;
            HashSet<string> first = new HashSet<string>();
            foreach (Station site in cfg.Sites)
            {
                Bal r;
                if (!IsBlank(site) && results.TryGetValue(site.Id, out r) && r != null && r.Ok) first.Add(site.Id);
                if (first.Count == Config.TrayLimit) break;
            }
            HashSet<string> picked = new HashSet<string>(autoMode ? (IEnumerable<string>)first : cfg.TraySiteIds);
            picked.RemoveWhere(id => !cfg.Sites.Exists(s => s.Id == id));
            Action render = delegate {
                HashSet<string> shown = autoMode ? first : picked;
                styleButton(automatic, autoMode);
                styleButton(manual, !autoMode);
                foreach (TrayChoiceRow row in list.Controls)
                {
                    row.Checked = shown.Contains((string)row.Tag);
                    row.Enabled = !autoMode;
                    row.Invalidate();
                }
                count.Text = (autoMode ? "自动展示 " : "已选 ") + shown.Count + " / " + Config.TrayLimit;
                hint.Text = autoMode ? "按站点顺序展示前 3 个查到余额的站点。" : "查询成功后，余额会出现在托盘菜单中。";
            };
            foreach (Station site in cfg.Sites)
            {
                string host = Station.HostOf(site.Url);
                string name = site.DisplayName;
                TrayChoiceRow row = new TrayChoiceRow { Text = host.Length > 0 && host != name ? name + "  ·  " + host : name, Tag = site.Id, AutoCheck = false, Cursor = Cursors.Hand,
                    Bounds = new Rectangle(0, list.Controls.Count * 46, list.Width - (cfg.Sites.Count > 4 ? SystemInformation.VerticalScrollBarWidth : 0), 40) };
                row.Click += delegate {
                    string id = (string)row.Tag;
                    if (!picked.Remove(id))
                    {
                        if (picked.Count >= Config.TrayLimit) { hint.Text = "已选满 3 个。取消一项后即可更换。"; return; }
                        picked.Add(id);
                    }
                    render();
                };
                list.Controls.Add(row);
            }
            automatic.Click += delegate { autoMode = true; render(); };
            manual.Click += delegate { autoMode = false; render(); };
            render();
            dialog.Controls.AddRange(new Control[] { modes, title, count, list, hint, ok, cancel });
            EnablePickerDrag(dialog, dialog, modes, title, count, list, hint);
            dialog.AcceptButton = ok;
            dialog.CancelButton = cancel;
            if (dialog.ShowDialog() != DialogResult.OK) return;
            List<string> previous = cfg.TraySiteIds;
            cfg.TraySiteIds = autoMode ? null : cfg.Sites.FindAll(site => picked.Contains(site.Id)).ConvertAll(site => site.Id);
            try { cfg.Save(cfgPath); }
            catch (Exception ex)
            {
                cfg.TraySiteIds = previous;
                MessageBox.Show("无法保存托盘选择：" + ex.Message, "选择展示站点", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void OpenTrayStation(object sender, EventArgs e)
        {
            string id = (string)((ToolStripMenuItem)sender).Tag;
            int index = cfg.Sites.FindIndex(delegate(Station site) { return site.Id == id; });
            if (index < 0) return;
            ShowMain();
            if (pnlSettings.Visible) ToggleSettings();
            SelectSite(index);
            int top = index * RowH;
            int height = pnlList.ClientSize.Height;
            if (top < scrList.ScrollY) scrList.ScrollTo(top);
            else if (top + RowH > scrList.ScrollY + height) scrList.ScrollTo(top + RowH - height);
        }

        // 构造统一风格的菜单项
        ToolStripMenuItem MakeMenuItem(string text, EventHandler onClick)
        {
            ToolStripMenuItem it = new ToolStripMenuItem(text);
            it.ForeColor = Th.Fg;
            it.BackColor = Th.GlassCard;
            it.Padding = new Padding(14, 7, 14, 7);
            it.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            if (onClick != null) it.Click += onClick;
            return it;
        }

        string ModeKey()
        {
            switch (segMode.Index)
            {
                case 1: return "newapi";
                case 2: return "api";
                default: return "auto";
            }
        }

        void SetModeKey(string m)
        {
            int idx = (m == "newapi") ? 1 : (m == "api") ? 2 : 0;
            segMode.SetIndexSilent(idx);
            UpdateModeHint();
        }

        void UpdateModeHint()
        {
            string m = ModeKey();
            if (m == "newapi")
            {
                lblHintTxt.Text = "New-API / One-API：后台 → 个人设置 → 访问令牌。报未登录时填用户 ID。";
            }
            else if (m == "api")
            {
                lblHintTxt.Text = "sub2api（如凌风AI）：填 sk- 开头的 API Key，用户 ID 留空即可。";
            }
            else
            {
                lblHintTxt.Text = "自动识别：依次尝试 sub2api 与 New-API 接口，哪种能返回就用哪种。";
            }
        }

        void SetOptionsExpanded(bool expanded)
        {
            optionsExpanded = expanded;
            double scale = connectionCard.Width / 660.0;
            foreach (Control child in connectionCard.Controls)
                if (child.Top >= (int)Math.Round(160 * scale)) child.Visible = expanded;
            connectionCard.Height = (int)Math.Round((expanded ? 300 : 172) * scale);
            siteOptions.Visible = expanded;
            pnlEmpty.Height = (int)Math.Round((expanded ? 760 : 620) * scale);
            Size desired = new Size(ClientSize.Width, (int)Math.Round((expanded ? 856 : 730) * scale));
            if (ClientSize != desired)
            {
                ClientSize = desired;
                Rectangle work = Screen.FromControl(this).WorkingArea;
                if (Visible && Bottom > work.Bottom) Top = Math.Max(work.Top, work.Bottom - Height);
                Invalidate(true);
            }
            moreOptions.Text = expanded ? "收起站点设置  ▴" : "更多站点设置  ▾";
            if (!expanded) chkShow.Checked = false;
            connectionCard.Invalidate(true);
        }

        void LoadToUi()
        {
            Station s = (selIndex >= 0 && selIndex < cfg.Sites.Count) ? cfg.Sites[selIndex] : null;

            bool has = s != null;
            txtName.Enabled = has; txtUrl.Enabled = has; txtToken.Enabled = has;
            txtUid.Enabled = has;
            segMode.Enabled = has;
            btnQuery.Enabled = has; btnDel.Enabled = has; btnAll.Enabled = true;

            if (!has)
            {
                lblDetailName.Text = "未选择站点";
                lblBalance.Text = "— —";
                lblBalance.ForeColor = Accent;
                lblSub.Text = "请添加站点";
                lblTime.Text = "";
                txtName.Text = ""; txtUrl.Text = ""; txtToken.Text = ""; txtUid.Text = "";
                SetModeKey("auto");
                chkShow.Checked = false;
                txtToken.UseSystemPasswordChar = true;
                chkUseGlobal.Checked = true;
                chkSiteAuto.Checked = cfg.AutoRefresh;
                chkSiteLow.Checked = cfg.LowAlert;
                txtSiteInterval.Text = ((int)Clamp(cfg.IntervalMin, 1, 1440)).ToString();
                txtSiteLow.Text = Clamp(cfg.LowThreshold, 0, 1000000).ToString("0.00");
                UpdateSiteSettingsEnabled();
                LoadSettingsToUi();
                ShowEmptyHint(true);
                return;
            }
            ShowEmptyHint(false);
            if (optionsSiteId != s.Id)
            {
                optionsSiteId = s.Id;
                chkShow.Checked = false;
                SetOptionsExpanded(string.IsNullOrWhiteSpace(s.Url) || string.IsNullOrWhiteSpace(s.Token));
            }

            lblDetailName.Text = s.DisplayName;
            txtName.Text = s.Name;
            txtUrl.Text = s.Url;
            txtToken.Text = s.Token;
            txtUid.Text = s.Uid;
            SetModeKey(s.AuthMode);

            // 站点独立设置
            chkUseGlobal.Checked = s.UseGlobal;
            chkSiteAuto.Checked = s.UseGlobal ? cfg.AutoRefresh : s.AutoRefresh;
            chkSiteLow.Checked = s.UseGlobal ? cfg.LowAlert : s.LowAlert;
            txtSiteInterval.Text = ((int)Clamp(s.UseGlobal ? cfg.IntervalMin : s.IntervalMin, 1, 1440)).ToString();
            txtSiteLow.Text = Clamp(s.UseGlobal ? cfg.LowThreshold : s.LowThreshold, 0, 1000000).ToString("0.00");
            UpdateSiteSettingsEnabled();

            LoadSettingsToUi();

            // 已有结果显示
            if (results.ContainsKey(s.Id) && results[s.Id] != null)
            {
                ShowResult(results[s.Id]);
            }
            else
            {
                ResetResultView();
            }
        }

        // 重置为「未查询」的干净状态
        void ResetResultView()
        {
            lblBalance.Text = "— —";
            lblBalance.ForeColor = Accent;
            lblBalance.Font = new Font("Segoe UI", 32F, FontStyle.Bold, GraphicsUnit.Point);
            lblSub.Text = "当前 API 已用 — · 请求 — 次";
            lblTime.Text = "未查询";
        }

        // 无站点时的空状态提示（覆盖详情区，点击即添加站点）
        GlassPanel pnlEmpty;

        void BuildEmptyHint()
        {
            pnlEmpty = new GlassPanel();
            pnlEmpty.SetBounds(300, 0, 700, 760);
            pnlEmpty.BackColor = Th.Side;
            pnlEmpty.Visible = false;
            pnlEmpty.Cursor = Cursors.Hand;
            Controls.Add(pnlEmpty);

            Panel box = new RoundPanel();
            box.SetBounds(150, 280, 400, 200);
            pnlEmpty.Controls.Add(box);

            GlassLabel icon = new GlassLabel();
            icon.BackColor = Color.Transparent;
            icon.Text = "＋";
            icon.Font = new Font("Microsoft YaHei UI", 34F, FontStyle.Bold, GraphicsUnit.Point);
            icon.ForeColor = Accent;
            icon.TextAlign = ContentAlignment.MiddleCenter;
            icon.SetBounds(0, 28, 400, 52);
            box.Controls.Add(icon);

            GlassLabel tt = new GlassLabel();
            tt.BackColor = Color.Transparent;
            tt.Text = "请添加站点";
            tt.Font = new Font("Microsoft YaHei UI", 14F, FontStyle.Bold, GraphicsUnit.Point);
            tt.ForeColor = Fg;
            tt.TextAlign = ContentAlignment.MiddleCenter;
            tt.SetBounds(0, 90, 400, 30);
            box.Controls.Add(tt);

            GlassLabel dd = new GlassLabel();
            dd.BackColor = Color.Transparent;
            dd.Text = "点击任意位置或左下角「＋ 添加站点」开始";
            dd.ForeColor = Muted;
            dd.TextAlign = ContentAlignment.MiddleCenter;
            dd.SetBounds(0, 128, 400, 24);
            box.Controls.Add(dd);

            EventHandler add = delegate { AddSite(); };
            pnlEmpty.Click += add;
            box.Click += add;
            icon.Click += add;
            tt.Click += add;
            dd.Click += add;
        }

        void ShowEmptyHint(bool show)
        {
            if (pnlEmpty == null) return;
            if (show)
            {
                pnlEmpty.Visible = true;
                pnlDetail.Visible = false;
                pnlEmpty.BringToFront();
            }
            else
            {
                pnlEmpty.Visible = false;
                if (pnlSettings == null || !pnlSettings.Visible)
                    pnlDetail.Visible = true;      // 恢复详情区，否则添加站点后右侧空白
            }
        }

        // 根据「统一使用全局设置」切换独立项可用状态
        // 取站点的有效设置（独立 or 全局）
        bool EffAuto(Station s) { return s != null && !s.UseGlobal ? s.AutoRefresh : cfg.AutoRefresh; }
        int EffInterval(Station s) { return s != null && !s.UseGlobal ? s.IntervalMin : cfg.IntervalMin; }
        bool EffLow(Station s) { return s != null && !s.UseGlobal ? s.LowAlert : cfg.LowAlert; }
        decimal EffThreshold(Station s) { return s != null && !s.UseGlobal ? s.LowThreshold : cfg.LowThreshold; }

        void UpdateSiteSettingsEnabled()
        {
            if (chkUseGlobal == null) return;
            bool own = !chkUseGlobal.Checked;
            chkSiteAuto.Enabled = own;
            chkSiteLow.Enabled = own;
            txtSiteInterval.Enabled = own;
            txtSiteLow.Enabled = own;
            lblSiteIntervalTag.Enabled = own;
            lblSiteMin.Enabled = own;
            lblSiteLowTag.Enabled = own;
            lblSiteLowUnit.Enabled = own;

            Color fc = own ? Muted : Color.FromArgb(64, 70, 88);
            lblSiteIntervalTag.ForeColor = fc;
            lblSiteMin.ForeColor = fc;
            lblSiteLowTag.ForeColor = fc;
            lblSiteLowUnit.ForeColor = fc;
        }

        void LoadSettingsToUi()
        {
            numInterval.Text = ((int)Clamp(cfg.IntervalMin, 1, 1440)).ToString();
            numLow.Text = Clamp(cfg.LowThreshold, 0, 1000000).ToString("0.00");
            chkAuto.Checked = cfg.AutoRefresh;
            chkRefreshOnStartup.Checked = cfg.RefreshOnStartup;
            chkLow.Checked = cfg.LowAlert;
            chkStartup.Checked = IsStartup();
            chkCloseTray.Checked = cfg.CloseToTray;
        }

        decimal Clamp(decimal v, decimal min, decimal max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        // 只保存当前站点的编辑内容，不触发定时器/注册表等副作用（切换站点时用）
        void SaveSiteOnly()
        {
            if (selIndex < 0 || selIndex >= cfg.Sites.Count) return;
            Station s = cfg.Sites[selIndex];
            s.Name = txtName.Text.Trim();
            UpdateAccountFromUi(s);
            s.Currency = "$";
            s.AuthMode = ModeKey();
            s.Divider = (s.AuthMode == "newapi") ? 500000m : 1m;
            s.IgnoreSsl = false;
            s.UseGlobal = chkUseGlobal.Checked;
            s.AutoRefresh = chkSiteAuto.Checked;
            s.IntervalMin = (int)ReadNum(txtSiteInterval, s.IntervalMin, 1, 1440);
            s.LowAlert = chkSiteLow.Checked;
            s.LowThreshold = ReadNum(txtSiteLow, s.LowThreshold, 0, 1000000);
            cfg.ActiveId = s.Url;
            try { cfg.Save(cfgPath); } catch { }
        }

        void SaveFromUi(bool notify)
        {
            // 全局项
            cfg.IntervalMin = (int)ReadNum(numInterval, cfg.IntervalMin, 1, 1440);
            cfg.LowAlert = chkLow.Checked;
            cfg.LowThreshold = ReadNum(numLow, cfg.LowThreshold, 0, 1000000);
            cfg.AutoRefresh = chkAuto.Checked;
            cfg.RefreshOnStartup = chkRefreshOnStartup.Checked;
            cfg.CloseToTray = chkCloseTray.Checked;

            // 当前站点
            if (selIndex >= 0 && selIndex < cfg.Sites.Count)
            {
                Station s = cfg.Sites[selIndex];
                string oldUrl = s.Url;
                s.Name = txtName.Text.Trim();
                UpdateAccountFromUi(s);
                s.Currency = "$";              // 币种固定为 $，不再让用户设置
                s.AuthMode = ModeKey();
                // sub2api 的 /v1/usage 直接返回金额（divider=1）；
                // New-API 的 quota 是整数，需要按 500000 换算，否则余额会放大 50 万倍
                s.Divider = (s.AuthMode == "newapi") ? 500000m : 1m;
                s.IgnoreSsl = false;
                s.UseGlobal = chkUseGlobal.Checked;
                s.AutoRefresh = chkSiteAuto.Checked;
                s.IntervalMin = (int)ReadNum(txtSiteInterval, s.IntervalMin, 1, 1440);
                s.LowAlert = chkSiteLow.Checked;
                s.LowThreshold = ReadNum(txtSiteLow, s.LowThreshold, 0, 1000000);

                if (cfg.ActiveId == oldUrl) cfg.ActiveId = s.Url;
            }

            try
            {
                cfg.Save(cfgPath);
                if (notify) SetDetailStatus("配置已保存", Accent);
            }
            catch (Exception ex) { if (notify) SetDetailStatus("保存失败：" + ex.Message, Bad); }

            if (chkStartup.Checked != IsStartup()) SetStartup(chkStartup.Checked);
            StartTimer();
        }

        bool IsStartup()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                    return k != null && k.GetValue("ZhongzhuanBalance") != null;
            }
            catch { return false; }
        }
        void SetStartup(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (on) k.SetValue("ZhongzhuanBalance", "\"" + Application.ExecutablePath + "\" --tray");
                    else if (k.GetValue("ZhongzhuanBalance") != null) k.DeleteValue("ZhongzhuanBalance", false);
                }
            }
            catch { }
        }

        void StartTimer()
        {
            if (timer != null) { timer.Stop(); timer.Dispose(); timer = null; }
            timer = new System.Windows.Forms.Timer();
            timer.Interval = Math.Max(1, cfg.IntervalMin) * 60 * 1000;
            timer.Tick += delegate { DoQueryAll(); };
            if (cfg.AutoRefresh) timer.Start();
        }

        void SetDetailStatus(string s, Color c)
        {
            if (lblDetailStatus.IsDisposed) return;
            lblDetailStatus.Text = s; lblDetailStatus.ForeColor = c;
        }

        bool balanceSavePending;

        Station RecordQuery(Station queried, Bal result)
        {
            Station current = cfg.Sites.Find(s => s.Id == queried.Id);
            if (current == null || current.Url != queried.Url || current.Token != queried.Token || current.Uid != queried.Uid) return null;
            results[current.Id] = result;
            if (result.Ok)
            {
                current.LastBalance = result;
                balanceSavePending = true;
            }
            return current;
        }

        void SaveBalances()
        {
            if (!balanceSavePending) return;
            try { cfg.SaveSnapshots(cfgPath); balanceSavePending = false; }
            catch (Exception e) { SetDetailStatus("余额保存失败：" + e.Message, Warn); }
        }

        void UpdateAccountFromUi(Station site)
        {
            string url = txtUrl.Text.Trim(), token = txtToken.Text.Trim(), uid = txtUid.Text.Trim();
            if (site.Url != url || site.Token != token || site.Uid != uid)
            {
                site.LastBalance = null;
                results.Remove(site.Id);
            }
            site.Url = url;
            site.Token = token;
            site.Uid = uid;
        }

        // 查询当前站点
        void DoQuery()
        {
            if (busy) return;
            if (selIndex < 0 || selIndex >= cfg.Sites.Count) { SetDetailStatus("请先添加或选择站点", Warn); return; }
            SaveFromUi(false);
            Station s = cfg.Sites[selIndex];
            if (IsBlank(s))
            {
                results.Remove(s.Id);       // 清掉旧的失败记录，避免显示「查询失败」
                RefreshList();
                SetDetailStatus("请先填写站点地址和访问令牌", Warn);
                return;
            }

            busy = true;
            btnQuery.Enabled = false;
            btnAll.Enabled = false;
            btnQuery.Text = "查询中…";
            SetDetailStatus("正在查询 " + s.DisplayName, Muted);

            Station copy = s.Clone();
            Thread t = new Thread(delegate()
            {
                Bal r = Api.Query(copy);
                try
                {
                    this.BeginInvoke((MethodInvoker)delegate
                    {
                        Station current = RecordQuery(copy, r);
                        if (current != null && selIndex >= 0 && selIndex < cfg.Sites.Count && cfg.Sites[selIndex] == current)
                        {
                            if (r.Ok) { current.Divider = (decimal)r.Divider; current.Currency = r.Currency; }
                            ShowResult(r);
                        }
                        SaveBalances();
                        RefreshList();
                        busy = false;
                        btnQuery.Enabled = true;
                        btnAll.Enabled = true;
                        btnQuery.Text = "查当前";
                        UpdateTrayText();
                    });
                }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
        }

        // 判断站点是否已填写完整（未填的不参与查询，也不产生失败记录）
        static bool IsBlank(Station s)
        {
            return s == null
                || (s.Url ?? "").Trim().Length == 0
                || (s.Token ?? "").Trim().Length == 0;
        }

        // 查询全部站点
        void DoQueryAll()
        {
            QueryAllSites(true);
        }

        void QueryAllSites(bool saveEdits)
        {
            if (busy || cfg.Sites.Count == 0) return;
            if (saveEdits) SaveFromUi(false);

            // 只查已填写的站点，空白站点直接跳过
            List<Station> targets = new List<Station>();
            foreach (Station s in cfg.Sites)
            {
                if (!IsBlank(s)) targets.Add(s.Clone());
                else
                {
                    // 空白站点清除可能存在的旧失败记录
                    results.Remove(s.Id);
                }
            }

            if (targets.Count == 0)
            {
                if (!saveEdits) return;
                SetDetailStatus("没有可查询的站点，请先填写地址与令牌", Warn);
                RefreshList();
                return;
            }

            busy = true;
            btnQuery.Enabled = false;
            btnAll.Enabled = false;
            btnQuery.Text = "查询中…";

            List<Station> snapshot = targets;
            SetDetailStatus("并发查询 " + snapshot.Count + " 个站点…（0/" + snapshot.Count + "）", Muted);
            RefreshList(true);

            int total = snapshot.Count;
            int done = 0;
            List<Thread> threads = new List<Thread>();

            foreach (Station s in snapshot)
            {
                Station copy = s.Clone();
                Thread t = new Thread(delegate()
                {
                    Bal r = Api.Query(copy);
                    string nm = copy.DisplayName;
                    try
                    {
                        this.BeginInvoke((MethodInvoker)delegate
                        {
                            int cur = ++done;
                            Station current = RecordQuery(copy, r);
                            RefreshList();
                            if (current != null && selIndex >= 0 && selIndex < cfg.Sites.Count && cfg.Sites[selIndex] == current)
                                ShowResult(r);
                            SetDetailStatus("查询中 " + cur + "/" + total + " · 已完成：" + nm, Muted);
                            if (cur >= total) FinishQueryAll();
                        });
                    }
                    catch { }
                });
                t.IsBackground = true;
                threads.Add(t);
            }
            foreach (Thread t in threads) t.Start();
        }

        void FinishQueryAll()
        {
            busy = false;
            btnQuery.Enabled = selIndex >= 0;
            btnAll.Enabled = true;
            btnQuery.Text = "查当前";

            int ok = 0, fail = 0;
            foreach (Station s in cfg.Sites)
            {
                if (results.ContainsKey(s.Id) && results[s.Id] != null)
                {
                    if (results[s.Id].Ok) ok++; else fail++;
                }
            }
            if (fail == 0) SetDetailStatus("全部查询完成：" + ok + " 个站点", Accent);
            else SetDetailStatus("查询完成：" + ok + " 成功 · " + fail + " 失败", Warn);

            UpdateTrayText();
            CheckLowAll();
            SaveBalances();
        }

        void ShowResult(Bal r)
        {
            if (r == null) return;

            if (!r.Ok)
            {
                Bal previous = selIndex >= 0 && selIndex < cfg.Sites.Count ? cfg.Sites[selIndex].LastBalance : null;
                if (previous != null)
                {
                    lblBalance.Text = previous.MoneyText;
                    lblBalance.ForeColor = Warn;
                    lblBalance.Font = new Font("Segoe UI", 32F, FontStyle.Bold, GraphicsUnit.Point);
                    lblSub.Text = "刷新失败 · " + Shorten(r.Error);
                    lblTime.Text = "上次余额更新于 " + previous.QueryTime.ToString("yyyy-MM-dd HH:mm:ss");
                    SetDetailStatus("刷新失败，显示上次余额", Warn);
                    return;
                }
                lblBalance.Text = "查询失败";
                lblBalance.ForeColor = Bad;
                lblBalance.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold, GraphicsUnit.Point);
                lblSub.Text = Shorten(r.Error);
                lblTime.Text = "更新于 " + r.QueryTime.ToString("yyyy-MM-dd HH:mm:ss");
                SetDetailStatus("查询失败", Bad);
                return;
            }

            lblBalance.Font = new Font("Segoe UI", 32F, FontStyle.Bold, GraphicsUnit.Point);
            Station cur = (selIndex >= 0 && selIndex < cfg.Sites.Count) ? cfg.Sites[selIndex] : null;
            bool low = EffLow(cur) && r.Money < (double)EffThreshold(cur);
            lblBalance.ForeColor = low ? Warn : (r.Money <= 0 ? Bad : Accent);
            lblBalance.Text = r.MoneyText;

            lblSub.Text = "当前 API 已用 " + r.Fmt(r.UsedMoney) + (r.Requests > 0 ? "  ·  请求 " + r.Requests + " 次" : "");
            lblTime.Text = "更新于 " + r.QueryTime.ToString("yyyy-MM-dd HH:mm:ss") + (r.Mode.Length > 0 ? "  ·  " + r.Mode : "");
            SetDetailStatus(r.FromDisk ? "已显示上次保存的余额" : (low ? "余额偏低，注意充值" : "查询成功"), low ? Warn : Accent);
        }

        static string Shorten(string e)
        {
            if (string.IsNullOrEmpty(e)) return "未知错误";
            e = e.Replace("\r\n", " · ").Replace("\n", " · ");
            if (e.Length > 90) e = e.Substring(0, 88) + "…";
            return e;
        }

        void CheckLowAll()
        {
            if (balloonShown) return;
            List<string> lows = new List<string>();
            foreach (Station s in cfg.Sites)
            {
                Bal r;
                if (results.ContainsKey(s.Id) && results[s.Id] != null && results[s.Id].Ok)
                {
                    r = results[s.Id];
                    if (EffLow(s) && r.Money < (double)EffThreshold(s)) lows.Add(s.DisplayName + " " + r.MoneyText);
                }
            }
            if (lows.Count == 0) return;
            balloonShown = true;
            tray.BalloonTipTitle = "余额偏低";
            tray.BalloonTipText = string.Join("\n", lows.ToArray());
            tray.ShowBalloonTip(6000);
        }

        void UpdateTrayText()
        {
            // 汇总：成功的站点显示最低余额
            double min = double.MaxValue;
            string minName = "";
            int okCount = 0;
            foreach (Station s in cfg.Sites)
            {
                Bal r;
                if (results.ContainsKey(s.Id) && results[s.Id] != null && results[s.Id].Ok)
                {
                    r = results[s.Id];
                    okCount++;
                    if (r.Money < min) { min = r.Money; minName = s.DisplayName; }
                }
            }
            string tip;
            if (okCount == 0) tip = "中转站余额";
            else tip = "共 " + okCount + " 站 · 最低 " + minName + " " + FormatMoney(min);
            if (tip.Length > 62) tip = tip.Substring(0, 62);
            tray.Text = tip;
        }

        static string FormatMoney(double v)
        {
            if (Math.Abs(v) >= 1000) return v.ToString("N2");
            if (Math.Abs(v) >= 1) return v.ToString("0.00");
            return v.ToString("0.0000");
        }

        // 缩到托盘：不切 ShowInTaskbar（那会重建窗口句柄导致白块），
        // 只隐藏窗口 + 去掉任务栏按钮
        void HideToTray()
        {
            Hide();
            HideTaskbarButton();
            if (!balloonShown)
            {
                balloonShown = true;
                tray.BalloonTipTitle = "中转站余额";
                tray.BalloonTipText = "已最小化到托盘，双击图标可重新打开。";
                tray.ShowBalloonTip(4000);
            }
        }

        void ShowMain()
        {
            Show();
            ShowTaskbarButton();
            WindowState = FormWindowState.Normal;
            BringToFront();
            Activate();

            // 多重保障：立即重绘 + 连续几次延迟重绘（覆盖窗口恢复的异步过程）
            ForceRepaint();
            RepaintTimer();
            RepaintAgain(120);
            RepaintAgain(320);

            // 延迟再补一次：低性能机器上首次重绘可能不完整
            RepaintTimer();
        }

        // 延迟 N 毫秒后再重绘一次（多次叠加，覆盖窗口恢复的各个阶段）
        void RepaintAgain(int delayMs)
        {
            try
            {
                System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
                t.Interval = delayMs;
                t.Tick += delegate
                {
                    t.Stop(); t.Dispose();
                    ForceRepaint();
                };
                t.Start();
            }
            catch { }
        }

        System.Windows.Forms.Timer _repaintTimer;
        void RepaintTimer()
        {
            try
            {
                if (_repaintTimer != null) { _repaintTimer.Stop(); _repaintTimer.Dispose(); }
                _repaintTimer = new System.Windows.Forms.Timer();
                _repaintTimer.Interval = 60;
                _repaintTimer.Tick += delegate
                {
                    _repaintTimer.Stop();
                    _repaintTimer.Dispose();
                    _repaintTimer = null;
                    ForceRepaint();
                };
                _repaintTimer.Start();
            }
            catch { }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern int SetWindowLong(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        // 通过扩展样式增删 WS_EX_APPWINDOW / WS_EX_TOOLWINDOW 控制任务栏按钮，
        // 不触发窗口重建
        const int GWL_EXSTYLE = -20;
        const int WS_EX_APPWINDOW = 0x00040000;
        const int WS_EX_TOOLWINDOW = 0x00000080;

        void HideTaskbarButton()
        {
            try
            {
                if (!IsHandleCreated) return;
                IntPtr ex = GetWindowLongPtr(Handle, GWL_EXSTYLE);
                long v = ex.ToInt64();
                v &= ~(long)WS_EX_APPWINDOW;
                v |= WS_EX_TOOLWINDOW;
                SetWindowLongPtr(Handle, GWL_EXSTYLE, (IntPtr)v);
            }
            catch { }
        }

        void ShowTaskbarButton()
        {
            try
            {
                if (!IsHandleCreated) return;
                IntPtr ex = GetWindowLongPtr(Handle, GWL_EXSTYLE);
                long v = ex.ToInt64();
                v |= WS_EX_APPWINDOW;
                v &= ~(long)WS_EX_TOOLWINDOW;
                SetWindowLongPtr(Handle, GWL_EXSTYLE, (IntPtr)v);
            }
            catch { }
        }

        public void ForceRepaintPublic() { ForceRepaint(); }

        // 从托盘/最小化恢复时强制整窗重绘，避免自绘控件来不及绘制出现白块
        void ForceRepaint()
        {
            try
            {
                SuspendLayout();
                ResumeLayout(true);
                Invalidate(true);
                Update();

                // 递归让自绘子控件也重画
                RepaintTree(this);

                Invalidate(true);
                Update();
                Application.DoEvents();
            }
            catch { }
        }

        static void RepaintTree(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                c.Invalidate();
                if (c.Controls.Count > 0) RepaintTree(c);
            }
        }

        void ExitApp()
        {
            exiting = true;
            try { if (timer != null) timer.Stop(); } catch { }
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            Application.Exit();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            // 最小化时保留任务栏按钮，点任务栏图标即可切回前台。
            // 只有点「托盘」按钮才真正隐藏到托盘。
        }
    }

    // ---------------- 入口 ----------------
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // ---- 单实例：已有一个在运行就把它的窗口拉到前台，然后退出 ----
            bool createdNew;
            Mutex mutex = new Mutex(true, "ZhongzhuanBalance_SingleInstance_v1", out createdNew);
            if (!createdNew)
            {
                ActivateExisting();
                return;
            }

            try
            {
                if (args.Length > 0 && args[0] == "--selftest")
                {
                    try { SelfTest(args); } catch (Exception ex)
                    {
                        try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "zzb_selftest_err.txt"), ex.ToString()); } catch { }
                    }
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                Application.ThreadException += delegate(object es, System.Threading.ThreadExceptionEventArgs ee)
                {
                    try { System.IO.File.WriteAllText(@"C:\Windows\Temp\zzb_err.txt",
                        ee.Exception.ToString()); } catch { }
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object es, UnhandledExceptionEventArgs ee)
                {
                    try { System.IO.File.WriteAllText(@"C:\Windows\Temp\zzb_err2.txt",
                        ee.ExceptionObject.ToString()); } catch { }
                };

                // ---- 启动页：完成初始化后进入主界面 ----
                bool quiet = Array.IndexOf(args, "--tray") >= 0;
                SplashForm splash = null;
                if (!quiet)
                {
                    splash = new SplashForm();
                    splash.Show();
                    splash.Step("正在载入配置…", 18);
                }

                MainForm form = null;
                try
                {
                    if (splash != null) splash.Step("正在读取站点列表…", 42);
                    form = new MainForm();
                    if (splash != null) splash.Step("正在准备界面…", 78);
                }
                catch (Exception ex)
                {
                    if (splash != null) { splash.Step("启动失败：" + ex.Message, 100); System.Threading.Thread.Sleep(1800); }
                    throw;
                }

                if (splash != null)
                {
                    splash.Step("就绪", 100);
                    form.ForceRepaintPublic();
                    System.Threading.Thread.Sleep(120);
                    splash.Close();
                    splash.Dispose();
                }

                Application.Run(form);
            }
            finally
            {
                try { mutex.ReleaseMutex(); } catch { }
                mutex.Dispose();
            }
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool SetForegroundWindow(IntPtr hWnd);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        // 找到已运行的实例并置前
        // 已运行实例的唤醒方式：
        // 程序缩到托盘时窗口被 Hide()，MainWindowHandle 变成 0，无法从外部找到。
        // 因此用「命名事件 + 后台线程监听」来唤醒。
        public const string WakeEventName = "ZhongzhuanBalance_Wake_v1";

        static void ActivateExisting()
        {
            try
            {
                // 1) 先尝试通过命名事件唤醒（最可靠，托盘态也有效）
                EventWaitHandle ev = null;
                if (EventWaitHandle.TryOpenExisting(WakeEventName, out ev))
                {
                    using (ev)
                    {
                        ev.Set();
                        System.Threading.Thread.Sleep(280);
                        return;
                    }
                }

                // 2) 事件不存在时，退回按窗口句柄找
                Process cur = Process.GetCurrentProcess();
                foreach (Process p in Process.GetProcessesByName(cur.ProcessName))
                {
                    if (p.Id == cur.Id) continue;
                    IntPtr h = p.MainWindowHandle;
                    if (h == IntPtr.Zero) continue;
                    ShowWindow(h, 9);
                    SetForegroundWindow(h);
                    break;
                }
            }
            catch { }
        }

        // 无界面自检：--selftest <输出文件> [--config <配置>]
        static void SelfTest(string[] args)
        {
            string outFile = Path.Combine(Path.GetTempPath(), "zzb_selftest.txt");
            string cfgPath = Config.DefaultPath;
            for (int i = 1; i < args.Length; i++)
            {
                if (args[i] == "--config")
                {
                    if (i + 1 < args.Length) cfgPath = args[i + 1];
                    i++;
                }
                else if (!args[i].StartsWith("--"))
                {
                    outFile = args[i];
                }
            }
            Config cf = Config.Load(cfgPath);
            StringBuilder sb = new StringBuilder();

            if (cf.Sites.Count == 0)
            {
                try { File.WriteAllText(outFile, "Ok=False\r\nError=配置里没有站点\r\n", new UTF8Encoding(false)); } catch { }
                return;
            }

            // --all：查询全部站点；否则只查选中/第一个
            bool all = Array.IndexOf(args, "--all") >= 0;
            List<Station> targets = new List<Station>();
            if (all)
            {
                // 跳过未填写的站点，与界面行为保持一致
                foreach (Station st in cf.Sites)
                    if ((st.Url ?? "").Trim().Length > 0 && (st.Token ?? "").Trim().Length > 0)
                        targets.Add(st);
            }
            else
            {
                targets.Add(cf.Active != null ? cf.Active : cf.Sites[0]);
            }

            if (targets.Count == 0)
            {
                try { File.WriteAllText(outFile, "Ok=False\r\nError=没有可查询的站点（地址或令牌为空）\r\n", new UTF8Encoding(false)); } catch { }
                return;
            }

            foreach (Station c in targets)
            {
                Bal r = Api.Query(c);
                if (targets.Count > 1 || all)
                {
                    sb.AppendLine("=== " + c.DisplayName + " ===");
                    sb.AppendLine("Url=" + c.Url);
                }
                sb.AppendLine("Ok=" + r.Ok);
                sb.AppendLine("Mode=" + r.Mode);
                sb.AppendLine("Error=" + r.Error);
                sb.AppendLine("Quota=" + r.Quota);
                sb.AppendLine("Used=" + r.Used);
                sb.AppendLine("Requests=" + r.Requests);
                sb.AppendLine("Group=" + r.Group);
                sb.AppendLine("User=" + r.User);
                sb.AppendLine("Money=" + r.MoneyText);
                if (all) sb.AppendLine();
            }
            try { File.WriteAllText(outFile, sb.ToString(), new UTF8Encoding(false)); } catch { }
        }
    }
}
