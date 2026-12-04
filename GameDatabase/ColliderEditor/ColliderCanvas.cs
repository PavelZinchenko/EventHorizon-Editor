using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EditorDatabase.Geometry;
using EditorDatabase.Model;

namespace GameDatabase.ColliderEditor
{
    // Draws the sprite and the collider shapes, and edits the vertices of the selected shape.
    // Left button: select or drag a vertex, select another shape; double-click an edge to add a vertex there.
    // Wheel: zoom. Middle or right button: pan.
    //
    // Frame: the game sprite faces +x (forward) and spans -0.5..0.5. Database.GetImage returns it rotated by 270°,
    // so on screen the ship faces up: screen x grows with -y, screen y grows with -x.
    public sealed class ColliderCanvas : Control
    {
        public ColliderCanvas()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = Color.FromArgb(40, 40, 48);
        }

        // A click inside another shape selects it.
        public event Action<int> ShapeClicked;
        // A click selected a vertex of the selected shape, or cleared the vertex selection (-1).
        public event Action VertexSelected;
        // A vertex drag moved its first pixel; the vertex has not moved yet.
        public event Action DragStarted;
        // The dragged vertex moved; the canvas has already written it into the shape.
        public event Action VertexMoved;
        // Edge index and the game point on the edge.
        public event Action<int, Vector2> EdgeDoubleClicked;

        // The rotated sprite from Database.GetImage. Drawn only; never modified.
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Image Image
        {
            get => _image;
            set
            {
                _image = value;
                Invalidate();
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IReadOnlyList<EditableShape> Shapes
        {
            get => _shapes;
            set
            {
                _shapes = value ?? Array.Empty<EditableShape>();
                Invalidate();
            }
        }

        // Validation result of each shape, in the order of Shapes.
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IReadOnlyList<IReadOnlyList<ColliderIssue>> Issues
        {
            get => _issues;
            set
            {
                _issues = value ?? Array.Empty<IReadOnlyList<ColliderIssue>>();
                Invalidate();
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectedShape
        {
            get => _selectedShape;
            set
            {
                _selectedShape = value;
                _hoverVertex = _hoverEdge = -1;
                Invalidate();
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SelectedVertex
        {
            get => _selectedVertex;
            set
            {
                _selectedVertex = value;
                Invalidate();
            }
        }

        // Fits the sprite square and all shapes into the view.
        public void FitView()
        {
            var min = new Vector2(-0.5f, -0.5f);
            var max = new Vector2(0.5f, 0.5f);
            foreach (var shape in _shapes)
            foreach (var point in shape.Points)
            {
                min = new Vector2(Math.Min(min.x, point.x - shape.Radius), Math.Min(min.y, point.y - shape.Radius));
                max = new Vector2(Math.Max(max.x, point.x + shape.Radius), Math.Max(max.y, point.y + shape.Radius));
            }

            // Game x runs along screen height, game y along screen width.
            var width = Math.Max(ClientSize.Width - 2 * FitMargin, 1);
            var height = Math.Max(ClientSize.Height - 2 * FitMargin, 1);
            _zoom = Math.Clamp(Math.Min(width / (max.y - min.y), height / (max.x - min.x)), MinZoom, MaxZoom);
            var center = new Vector2((min.x + max.x) / 2, (min.y + max.y) / 2);
            _origin = new PointF(ClientSize.Width / 2f + center.y * _zoom, ClientSize.Height / 2f + center.x * _zoom);
            _fitted = true;
            Invalidate();
        }

        public PointF ToScreen(Vector2 point) => new PointF(_origin.X - point.y * _zoom, _origin.Y - point.x * _zoom);

        public Vector2 ToGame(PointF point) => new Vector2((_origin.Y - point.Y) / _zoom, (_origin.X - point.X) / _zoom);

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (!_fitted && ClientSize.Width > 0 && ClientSize.Height > 0) FitView();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);

            var anchor = ToGame(e.Location);
            var zoom = Math.Clamp(_zoom * (float)Math.Pow(WheelZoomStep, e.Delta / 120.0), MinZoom, MaxZoom);
            if (zoom == _zoom) return;

            // Keep the game point under the cursor in place.
            _zoom = zoom;
            _origin = new PointF(e.X + anchor.y * _zoom, e.Y + anchor.x * _zoom);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();

            if (e.Button == MouseButtons.Middle || e.Button == MouseButtons.Right)
            {
                _panning = true;
                _panStart = e.Location;
                Cursor = Cursors.SizeAll;
                return;
            }

            if (e.Button != MouseButtons.Left) return;

            var vertex = HitVertex(e.Location);
            if (vertex >= 0)
            {
                _selectedVertex = vertex;
                _pressedVertex = vertex;
                _pressPoint = e.Location;
                var screen = ToScreen(Selected.Points[vertex]);
                _grabOffset = new SizeF(screen.X - e.X, screen.Y - e.Y);
                Invalidate();
                VertexSelected?.Invoke();
                return;
            }

            // An edge keeps the selection, so a double-click can follow.
            if (HitEdge(e.Location, out _, out _)) return;

            var shape = HitShape(e.Location);
            if (shape >= 0 && shape != _selectedShape)
            {
                ShapeClicked?.Invoke(shape);
                return;
            }

            if (_selectedVertex >= 0)
            {
                _selectedVertex = -1;
                Invalidate();
                VertexSelected?.Invoke();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (_panning)
            {
                _origin = new PointF(_origin.X + e.X - _panStart.X, _origin.Y + e.Y - _panStart.Y);
                _panStart = e.Location;
                Invalidate();
                return;
            }

            if (_pressedVertex >= 0 && e.Button == MouseButtons.Left)
            {
                if (!_dragging)
                {
                    if (Math.Abs(e.X - _pressPoint.X) + Math.Abs(e.Y - _pressPoint.Y) < DragThreshold) return;
                    _dragging = true;
                    DragStarted?.Invoke();
                }

                Selected.Points[_pressedVertex] = ToGame(new PointF(e.X + _grabOffset.Width, e.Y + _grabOffset.Height));
                VertexMoved?.Invoke();
                Invalidate();
                return;
            }

            UpdateHover(e.Location);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (_panning && (e.Button == MouseButtons.Middle || e.Button == MouseButtons.Right))
            {
                _panning = false;
                Cursor = Cursors.Default;
                UpdateHover(e.Location);
            }

            if (e.Button == MouseButtons.Left)
            {
                _pressedVertex = -1;
                _dragging = false;
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button != MouseButtons.Left || HitVertex(e.Location) >= 0) return;

            if (HitEdge(e.Location, out var edge, out var point))
                EdgeDoubleClicked?.Invoke(edge, point);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverVertex < 0 && _hoverEdge < 0) return;

            _hoverVertex = _hoverEdge = -1;
            Invalidate();
        }

        private void UpdateHover(Point location)
        {
            var vertex = HitVertex(location);
            var edge = vertex < 0 && HitEdge(location, out var hitEdge, out _) ? hitEdge : -1;
            Cursor = vertex >= 0 ? Cursors.Hand : edge >= 0 ? Cursors.Cross : Cursors.Default;
            if (vertex == _hoverVertex && edge == _hoverEdge) return;

            _hoverVertex = vertex;
            _hoverEdge = edge;
            Invalidate();
        }

        // Nearest vertex of the selected shape within HitRadius pixels, or -1.
        private int HitVertex(Point location)
        {
            var shape = Selected;
            if (shape == null) return -1;

            var best = -1;
            var bestDistance = HitRadius * HitRadius;
            for (var i = 0; i < shape.Points.Count; ++i)
            {
                var p = ToScreen(shape.Points[i]);
                var distance = (p.X - location.X) * (p.X - location.X) + (p.Y - location.Y) * (p.Y - location.Y);
                if (distance > bestDistance) continue;

                bestDistance = distance;
                best = i;
            }

            return best;
        }

        // Nearest edge of the selected shape within HitRadius pixels. A capsule has one edge, its segment;
        // a circle has none.
        private bool HitEdge(Point location, out int edge, out Vector2 point)
        {
            edge = -1;
            point = default;
            var shape = Selected;
            if (shape == null) return false;

            var bestDistance = HitRadius * HitRadius;
            for (var i = 0; i < EdgeCount(shape); ++i)
            {
                var a = ToScreen(shape.Points[i]);
                var b = ToScreen(shape.Points[(i + 1) % shape.Points.Count]);
                var nearest = Nearest(a, b, location);
                var distance = (nearest.X - location.X) * (nearest.X - location.X) + (nearest.Y - location.Y) * (nearest.Y - location.Y);
                if (distance > bestDistance) continue;

                bestDistance = distance;
                edge = i;
                point = ToGame(nearest);
            }

            return edge >= 0;
        }

        // The top shape under the cursor; the selected shape wins, so a click inside it keeps it.
        private int HitShape(Point location)
        {
            if (Selected != null && Contains(Selected, location)) return _selectedShape;

            for (var i = _shapes.Count - 1; i >= 0; --i)
                if (Contains(_shapes[i], location))
                    return i;

            return -1;
        }

        private bool Contains(EditableShape shape, Point location)
        {
            if (shape.Points.Count == 0) return false;

            if (shape.IsOutline)
            {
                // Even-odd test in screen space, or near the outline.
                var outline = shape.Points.Select(ToScreen).ToArray();
                var inside = false;
                for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
                {
                    var a = outline[i];
                    var b = outline[j];
                    if (a.Y > location.Y != b.Y > location.Y && location.X < (b.X - a.X) * (location.Y - a.Y) / (b.Y - a.Y) + a.X)
                        inside = !inside;

                    var nearest = Nearest(a, b, location);
                    if (Math.Abs(nearest.X - location.X) + Math.Abs(nearest.Y - location.Y) <= HitRadius) return true;
                }

                return inside;
            }

            var first = ToScreen(shape.Points[0]);
            var last = ToScreen(shape.Points[shape.Points.Count - 1]);
            var p = Nearest(first, last, location);
            var reach = Math.Max(shape.Radius * _zoom, HitRadius);
            return (p.X - location.X) * (p.X - location.X) + (p.Y - location.Y) * (p.Y - location.Y) <= reach * reach;
        }

        private static int EdgeCount(EditableShape shape) => shape.IsOutline ? shape.Points.Count : shape.IsCapsule ? 1 : 0;

        // Nearest point of the segment a-b to p.
        private static PointF Nearest(PointF a, PointF b, PointF p)
        {
            var dx = b.X - a.X;
            var dy = b.Y - a.Y;
            var lengthSquared = dx * dx + dy * dy;
            if (lengthSquared <= 0) return a;

            var t = Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / lengthSquared, 0f, 1f);
            return new PointF(a.X + t * dx, a.Y + t * dy);
        }

        private EditableShape Selected => _selectedShape >= 0 && _selectedShape < _shapes.Count ? _shapes[_selectedShape] : null;

        private IReadOnlyList<ColliderIssue> IssuesOf(int shape) => shape < _issues.Count ? _issues[shape] : Array.Empty<ColliderIssue>();

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);

            DrawSprite(g);
            DrawGrid(g);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (var i = 0; i < _shapes.Count; ++i)
                if (i != _selectedShape)
                    DrawShape(g, _shapes[i], IssuesOf(i), false);

            if (Selected != null)
                DrawShape(g, Selected, IssuesOf(_selectedShape), true);
        }

        private void DrawSprite(Graphics g)
        {
            if (_image == null) return;

            // The sprite square: game (0.5, 0.5) is the top left corner on screen.
            var topLeft = ToScreen(new Vector2(0.5f, 0.5f));
            var target = new RectangleF(topLeft.X, topLeft.Y, _zoom, _zoom);

            // Sharp pixels when zoomed in, so the outline can follow them.
            var magnified = _zoom > _image.Width;
            g.InterpolationMode = magnified ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = magnified ? PixelOffsetMode.Half : PixelOffsetMode.Default;
            g.DrawImage(_image, target);
            g.PixelOffsetMode = PixelOffsetMode.Default;
        }

        private void DrawGrid(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.None;

            var step = GridStep;
            while (step * _zoom < MinGridPixels) step *= 2;

            var corner1 = ToGame(new PointF(0, 0));
            var corner2 = ToGame(new PointF(ClientSize.Width, ClientSize.Height));
            using (var gridPen = new Pen(Color.FromArgb(28, 255, 255, 255)))
            {
                for (var x = Math.Ceiling(corner2.x / step) * step; x <= corner1.x; x += step)
                {
                    var y = ToScreen(new Vector2((float)x, 0)).Y;
                    g.DrawLine(gridPen, 0, y, ClientSize.Width, y);
                }

                for (var y = Math.Ceiling(corner2.y / step) * step; y <= corner1.y; y += step)
                {
                    var x = ToScreen(new Vector2(0, (float)y)).X;
                    g.DrawLine(gridPen, x, 0, x, ClientSize.Height);
                }
            }

            var origin = ToScreen(new Vector2(0, 0));
            using (var axisPen = new Pen(Color.FromArgb(90, 255, 255, 255)))
            {
                g.DrawLine(axisPen, 0, origin.Y, ClientSize.Width, origin.Y);
                g.DrawLine(axisPen, origin.X, 0, origin.X, ClientSize.Height);
            }

            using (var borderPen = new Pen(Color.FromArgb(110, 255, 255, 255)) { DashStyle = DashStyle.Dash })
            {
                var topLeft = ToScreen(new Vector2(0.5f, 0.5f));
                g.DrawRectangle(borderPen, topLeft.X, topLeft.Y, _zoom, _zoom);
            }

            // Forward is game +x: up on screen.
            using var brush = new SolidBrush(Color.FromArgb(160, 255, 255, 255));
            var forward = ToScreen(new Vector2(0.5f, 0));
            g.DrawString("+x forward", Font, brush, forward.X + 4, forward.Y - Font.Height - 2);
        }

        private void DrawShape(Graphics g, EditableShape shape, IReadOnlyList<ColliderIssue> issues, bool selected)
        {
            if (shape.Points.Count == 0) return;

            var outline = Outline(shape);
            var invalid = issues.Any(issue => issue.IsError);
            var color = invalid ? ErrorColor : selected ? SelectedColor : InactiveColor;

            if (selected && outline.Length >= 3)
            {
                using var fill = new SolidBrush(Color.FromArgb(50, color));
                g.FillPolygon(fill, outline);
            }

            using (var pen = new Pen(color, selected ? 2f : 1f))
            {
                if (outline.Length >= 2) g.DrawPolygon(pen, outline);
            }

            if (!selected) return;

            // The core of a capsule.
            if (shape.IsCapsule)
            {
                using var core = new Pen(Color.FromArgb(160, color)) { DashStyle = DashStyle.Dash };
                g.DrawLine(core, ToScreen(shape.Points[0]), ToScreen(shape.Points[1]));
            }

            // Edges and vertices at fault, then the hovered edge.
            foreach (var issue in issues)
            {
                var issueColor = issue.IsError ? ErrorColor : WarningColor;
                using var pen = new Pen(issueColor, 4f);
                DrawEdge(g, pen, shape, issue.Edge);
                DrawEdge(g, pen, shape, issue.OtherEdge);
            }

            if (_hoverEdge >= 0)
            {
                using var hoverPen = new Pen(HoverColor, 3f);
                DrawEdge(g, hoverPen, shape, _hoverEdge);
            }

            using var vertexBrush = new SolidBrush(color);
            using var faultBrush = new SolidBrush(ErrorColor);
            using var warningBrush = new SolidBrush(WarningColor);
            using var highlightBrush = new SolidBrush(HoverColor);
            for (var i = 0; i < shape.Points.Count; ++i)
            {
                var brush = vertexBrush;
                foreach (var issue in issues)
                    if (issue.Vertex == i)
                        brush = issue.IsError ? faultBrush : warningBrush;

                var size = VertexSize;
                if (i == _selectedVertex || i == _hoverVertex)
                {
                    size += 4;
                    if (i == _hoverVertex) brush = highlightBrush;
                }

                var p = ToScreen(shape.Points[i]);
                g.FillRectangle(brush, p.X - size / 2f, p.Y - size / 2f, size, size);
                if (i == _selectedVertex)
                    g.DrawRectangle(Pens.White, p.X - size / 2f - 2, p.Y - size / 2f - 2, size + 4, size + 4);
            }
        }

        private void DrawEdge(Graphics g, Pen pen, EditableShape shape, int edge)
        {
            if (edge < 0 || edge >= EdgeCount(shape)) return;
            g.DrawLine(pen, ToScreen(shape.Points[edge]), ToScreen(shape.Points[(edge + 1) % shape.Points.Count]));
        }

        // Screen outline of a shape: the polygon, or a circle or capsule sampled into segments.
        private PointF[] Outline(EditableShape shape)
        {
            if (shape.IsOutline)
                return shape.Points.Select(ToScreen).ToArray();

            var radius = Math.Max(shape.Radius, 0f);
            var first = shape.Points[0];
            var last = shape.Points[shape.Points.Count - 1];
            var axis = new Vector2(last.x - first.x, last.y - first.y);
            var length = (float)Math.Sqrt(axis.x * axis.x + axis.y * axis.y);
            var angle = length > 0 ? Math.Atan2(axis.y, axis.x) : 0.0;

            // Half circle around 'last' facing along the axis, then half circle around 'first' facing back.
            var points = new List<PointF>(2 * (ArcSegments + 1));
            for (var i = 0; i <= ArcSegments; ++i)
                points.Add(ArcPoint(last, radius, angle - Math.PI / 2 + Math.PI * i / ArcSegments));
            for (var i = 0; i <= ArcSegments; ++i)
                points.Add(ArcPoint(first, radius, angle + Math.PI / 2 + Math.PI * i / ArcSegments));

            return points.ToArray();
        }

        private PointF ArcPoint(Vector2 center, float radius, double angle) =>
            ToScreen(new Vector2(center.x + radius * (float)Math.Cos(angle), center.y + radius * (float)Math.Sin(angle)));

        private static readonly Color SelectedColor = Color.FromArgb(255, 80, 220, 255);
        private static readonly Color InactiveColor = Color.FromArgb(200, 140, 200, 140);
        private static readonly Color ErrorColor = Color.FromArgb(255, 255, 60, 60);
        private static readonly Color WarningColor = Color.FromArgb(255, 255, 170, 0);
        private static readonly Color HoverColor = Color.White;

        private const float FitMargin = 24f;
        private const float MinZoom = 10f;
        private const float MaxZoom = 50000f;
        private const float WheelZoomStep = 1.2f;
        private const double GridStep = 0.05;
        private const double MinGridPixels = 12;
        private const int ArcSegments = 16;
        private const float VertexSize = 7f;
        private const float HitRadius = 6f;
        private const int DragThreshold = 3;

        private Image _image;
        private IReadOnlyList<EditableShape> _shapes = Array.Empty<EditableShape>();
        private IReadOnlyList<IReadOnlyList<ColliderIssue>> _issues = Array.Empty<IReadOnlyList<ColliderIssue>>();
        private int _selectedShape = -1;
        private int _selectedVertex = -1;
        private int _hoverVertex = -1;
        private int _hoverEdge = -1;
        private float _zoom = 400f;
        private PointF _origin;
        private bool _fitted;
        private bool _panning;
        private Point _panStart;
        private int _pressedVertex = -1;
        private bool _dragging;
        private Point _pressPoint;
        private SizeF _grabOffset;
    }
}
