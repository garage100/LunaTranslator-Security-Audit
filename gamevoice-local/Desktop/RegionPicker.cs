// SPDX-License-Identifier: GPL-3.0-only
namespace GameVoice.Desktop;

internal sealed class RegionPicker : Form
{
    private readonly Canvas canvas;
    public GameVoice.Region? Selected => canvas.Selected;

    public RegionPicker(Bitmap snapshot, string label)
    {
        Text = $"GameVoice Local — Select {label} region";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(920, 590);
        MinimumSize = new Size(400, 300);
        BackColor = Color.FromArgb(23, 29, 38);
        ForeColor = Color.WhiteSmoke;
        var confirm = new Button { Text = "Use region", DialogResult = DialogResult.OK, AutoSize = true, Enabled = false };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        canvas = new Canvas(snapshot) { Dock = DockStyle.Fill };
        canvas.SelectionChanged += () => confirm.Enabled = canvas.Selected is not null;
        var footer = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(8) };
        footer.Controls.AddRange([confirm, cancel]);
        var help = new Label
        {
            Text = "Drag around the text or portrait. Leave a small margin and exclude unrelated UI.",
            Dock = DockStyle.Top, Height = 34, Padding = new Padding(8)
        };
        Controls.AddRange([canvas, help, footer]);
        AcceptButton = confirm;
        CancelButton = cancel;
    }

    private sealed class Canvas : Control
    {
        private readonly Bitmap snapshot;
        private Point? start;
        private Point end;
        private GameVoice.Region? selected;

        public Canvas(Bitmap snapshot)
        {
            this.snapshot = snapshot;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(14, 18, 25);
            Cursor = Cursors.Cross;
        }
        public event Action? SelectionChanged;
        public GameVoice.Region? Selected => selected;

        private Rectangle View
        {
            get
            {
                var scale = Math.Min((double)Width / snapshot.Width, (double)Height / snapshot.Height);
                var size = new Size(Math.Max(1, (int)(snapshot.Width * scale)), Math.Max(1, (int)(snapshot.Height * scale)));
                return new Rectangle((Width - size.Width) / 2, (Height - size.Height) / 2, size.Width, size.Height);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var view = View;
            e.Graphics.DrawImage(snapshot, view);
            var region = start is { } origin ? GetRegion(origin, end) : selected;
            if (region is null) return;
            var area = new RectangleF(view.X + (float)(region.X * view.Width),
                view.Y + (float)(region.Y * view.Height), (float)(region.Width * view.Width),
                (float)(region.Height * view.Height));
            using var shade = new SolidBrush(Color.FromArgb(45, 101, 215, 212));
            using var edge = new Pen(Color.FromArgb(101, 215, 212), 2);
            e.Graphics.FillRectangle(shade, area);
            e.Graphics.DrawRectangle(edge, area.X, area.Y, area.Width, area.Height);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !View.Contains(e.Location)) return;
            start = end = e.Location;
            Capture = true;
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (start is null) return;
            end = e.Location;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (start is not { } origin || e.Button != MouseButtons.Left) return;
            selected = GetRegion(origin, e.Location);
            start = null;
            Capture = false;
            SelectionChanged?.Invoke();
            Invalidate();
        }

        private GameVoice.Region? GetRegion(Point first, Point second)
        {
            var view = View;
            var right = Math.Clamp(Math.Max(first.X, second.X), view.Left, view.Right);
            var left = Math.Clamp(Math.Min(first.X, second.X), view.Left, view.Right);
            var bottom = Math.Clamp(Math.Max(first.Y, second.Y), view.Top, view.Bottom);
            var top = Math.Clamp(Math.Min(first.Y, second.Y), view.Top, view.Bottom);
            if (right - left < 4 || bottom - top < 4) return null;
            return new GameVoice.Region((double)(left - view.X) / view.Width, (double)(top - view.Y) / view.Height,
                (double)(right - left) / view.Width, (double)(bottom - top) / view.Height);
        }
    }
}
