using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using EditorDatabase.DataModel;
using EditorDatabase.Geometry;
using EditorDatabase.Model;

namespace GameDatabase.ColliderEditor
{
    // Visual editor for a ColliderShape list (Ship.Collider, GameObjectPrefab.Collider). Works on a copy; the caller
    // reads Result after OK. Docs: "Collider Editor" in docs/database/editor.md of the game repo.
    //
    // The shape type follows the vertex count: 1 point is a circle, 2 a capsule, 3 or more an outline. Outlines have
    // radius 0; circles and capsules need a radius above 0. Invalid shapes are marked in red, but OK stays enabled:
    // the game skips an invalid shape and logs a warning.
    public sealed class ColliderEditorDialog : Form
    {
        public ColliderEditorDialog(ColliderShape[] shapes, Image sprite, float tolerance, string fieldTooltip)
        {
            _shapes = (shapes ?? Array.Empty<ColliderShape>()).Where(shape => shape != null).Select(EditableShape.From).ToList();
            _tolerance = tolerance;
            _original = _shapes.Select(shape => shape.Clone()).ToList();
            _selected = _shapes.Count > 0 ? 0 : -1;

            BuildLayout(fieldTooltip);
            _canvas.Image = sprite;
            _buildButton.Enabled = _alphaThreshold.Enabled = sprite != null;
            _canvas.Shapes = _shapes;
            AfterChange();
        }

        // The edited shapes. Valid after OK.
        public ColliderShape[] Result => _shapes.Select(shape => shape.ToColliderShape()).ToArray();

        // The window close button asks whether to keep the changes; Cancel in that question keeps the dialog open.
        // OK, Cancel and Esc do not ask.
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.Cancel || DialogResult == DialogResult.OK || _cancelClicked) return;

            // Reading Value commits a number that is still being typed.
            _ = _radius.Value + _vertexX.Value + _vertexY.Value;
            if (!HasChanges) return;

            var answer = MessageBox.Show(this, "Save the collider changes?", Text, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (answer == DialogResult.Cancel)
            {
                e.Cancel = true;
                DialogResult = DialogResult.None;
                return;
            }

            DialogResult = answer == DialogResult.Yes ? DialogResult.OK : DialogResult.Cancel;
        }

        private bool HasChanges => _shapes.Count != _original.Count || _shapes.Zip(_original).Any(pair => !pair.First.SameAs(pair.Second));

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.Z:
                    Undo();
                    return true;
                case Keys.Control | Keys.Y:
                case Keys.Control | Keys.Shift | Keys.Z:
                    Redo();
                    return true;
                case Keys.Delete when _canvas.Focused:
                    DeleteVertex();
                    return true;
                // Enter commits a numeric field instead of pressing OK.
                case Keys.Enter when _radius.ContainsFocus || _vertexX.ContainsFocus || _vertexY.ContainsFocus || _alphaThreshold.ContainsFocus:
                    _canvas.Focus();
                    return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void BuildLayout(string fieldTooltip)
        {
            Text = "Collider editor";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(900, 700);
            MinimumSize = new Size(640, 480);

            var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
            _previousButton = AddButton(toolbar, "◀", "Previous shape", (_, _) => SelectShape(_selected - 1));
            _shapeLabel = new ToolStripLabel { AutoSize = false, Width = 190, TextAlign = ContentAlignment.MiddleCenter };
            toolbar.Items.Add(_shapeLabel);
            _nextButton = AddButton(toolbar, "▶", "Next shape", (_, _) => SelectShape(_selected + 1));
            toolbar.Items.Add(new ToolStripSeparator());
            AddButton(toolbar, "Add shape", "Add a circle at the centre", (_, _) => AddShape());
            _deleteShapeButton = AddButton(toolbar, "Delete shape", "Delete the selected shape", (_, _) => DeleteShape());
            toolbar.Items.Add(new ToolStripSeparator());
            _addVertexButton = AddButton(toolbar, "Add vertex", "Insert a vertex after the selected one (or after the last one)", (_, _) => AddVertex());
            _deleteVertexButton = AddButton(toolbar, "Delete vertex", "Delete the selected vertex (Delete)", (_, _) => DeleteVertex());
            toolbar.Items.Add(new ToolStripSeparator());
            toolbar.Items.Add(new ToolStripLabel("Radius"));
            _radius = CreateNumeric(0, (decimal)new ColliderShape().Radius.Max);
            _radius.ValueChanged += OnRadiusChanged;
            toolbar.Items.Add(new ToolStripControlHost(_radius));
            toolbar.Items.Add(new ToolStripSeparator());
            _undoButton = AddButton(toolbar, "Undo", "Undo (Ctrl+Z)", (_, _) => Undo());
            _redoButton = AddButton(toolbar, "Redo", "Redo (Ctrl+Y)", (_, _) => Redo());
            toolbar.Items.Add(new ToolStripSeparator());
            _buildButton = AddButton(toolbar, "Build from sprite", "Replace all shapes with the outlines of the sprite pixels at or above the alpha threshold", (_, _) => BuildFromSprite());
            toolbar.Items.Add(new ToolStripLabel("Alpha"));
            _alphaThreshold = new NumericUpDown { DecimalPlaces = 2, Increment = 0.05m, Width = 55, Minimum = 0.01m, Maximum = 1, Value = 0.5m };
            toolbar.Items.Add(new ToolStripControlHost(_alphaThreshold));
            toolbar.Items.Add(new ToolStripSeparator());
            AddButton(toolbar, "Fit", "Fit the sprite and all shapes into the view", (_, _) => _canvas.FitView());

            _canvas = new ColliderCanvas { Dock = DockStyle.Fill };
            _canvas.ShapeClicked += SelectShape;
            _canvas.VertexSelected += OnCanvasVertexSelected;
            _canvas.DragStarted += BeginEdit;
            _canvas.VertexMoved += AfterChange;
            _canvas.EdgeDoubleClicked += (edge, point) => InsertVertex(edge + 1, point);

            var bottom = new TableLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, ColumnCount = 6, RowCount = 2, Padding = new Padding(4) };
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var tooltip = new Label { Text = fieldTooltip ?? string.Empty, AutoSize = true, ForeColor = SystemColors.GrayText, Margin = new Padding(3, 3, 3, 6) };
            bottom.Controls.Add(tooltip, 0, 0);
            bottom.SetColumnSpan(tooltip, 6);
            tooltip.Visible = !string.IsNullOrEmpty(fieldTooltip);

            bottom.Controls.Add(new Label { Text = "Vertex x, y", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
            _vertexX = CreateNumeric(-1000, 1000);
            _vertexY = CreateNumeric(-1000, 1000);
            _vertexX.ValueChanged += OnVertexFieldChanged;
            _vertexY.ValueChanged += OnVertexFieldChanged;
            bottom.Controls.Add(_vertexX, 1, 1);
            bottom.Controls.Add(_vertexY, 2, 1);
            _status = new Label { AutoSize = false, AutoEllipsis = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            bottom.Controls.Add(_status, 3, 1);

            var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Anchor = AnchorStyles.Right };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Right };
            bottom.Controls.Add(ok, 4, 1);
            bottom.Controls.Add(cancel, 5, 1);
            AcceptButton = ok;
            CancelButton = cancel;
            cancel.Click += (_, _) => _cancelClicked = true;

            Controls.Add(_canvas);
            Controls.Add(bottom);
            Controls.Add(toolbar);
        }

        private static ToolStripButton AddButton(ToolStrip toolbar, string text, string tooltip, EventHandler onClick)
        {
            var button = new ToolStripButton(text) { ToolTipText = tooltip, DisplayStyle = ToolStripItemDisplayStyle.Text };
            if (onClick != null) button.Click += onClick;
            toolbar.Items.Add(button);
            return button;
        }

        // A numeric edit is one undo step from the first change until the field loses focus (Enter moves it away).
        private NumericUpDown CreateNumeric(decimal min, decimal max)
        {
            var numeric = new NumericUpDown { DecimalPlaces = 4, Increment = 0.01m, Width = 80, Minimum = min, Maximum = max };
            numeric.Leave += (_, _) => _numericEditOpen = false;
            return numeric;
        }

        private void SelectShape(int index)
        {
            _selected = _shapes.Count == 0 ? -1 : Math.Clamp(index, 0, _shapes.Count - 1);
            _vertex = -1;
            _numericEditOpen = false;
            UpdateControls();
        }

        private void OnCanvasVertexSelected()
        {
            _vertex = _canvas.SelectedVertex;
            _numericEditOpen = false;
            UpdateControls();
        }

        private void AddShape()
        {
            BeginEdit();
            _shapes.Add(new EditableShape(new[] { Vector2.Zero }, DefaultRadius));
            _selected = _shapes.Count - 1;
            _vertex = -1;
            AfterChange();
        }

        private void DeleteShape()
        {
            if (SelectedShape == null) return;

            BeginEdit();
            _shapes.RemoveAt(_selected);
            _selected = Math.Min(_selected, _shapes.Count - 1);
            _vertex = -1;
            AfterChange();
        }

        // Inserts after the selected vertex, or after the last one. A circle grows forward by its radius into a
        // capsule; a capsule gets a vertex beside its middle and becomes a triangle; an outline gets the middle of
        // the edge.
        private void AddVertex()
        {
            var shape = SelectedShape;
            if (shape == null || shape.Points.Count == 0) return;

            var index = _vertex >= 0 ? _vertex : shape.Points.Count - 1;
            var a = shape.Points[index];
            var b = shape.Points[(index + 1) % shape.Points.Count];
            var offset = shape.Radius > 0 ? shape.Radius : TypeChangeRadius;

            Vector2 point;
            if (shape.IsCircle)
            {
                point = new Vector2(a.x + offset, a.y);
            }
            else if (shape.IsCapsule)
            {
                var dx = b.x - a.x;
                var dy = b.y - a.y;
                var length = (float)Math.Sqrt(dx * dx + dy * dy);
                var side = length > 0 ? new Vector2(-dy / length * offset, dx / length * offset) : new Vector2(0, offset);
                point = new Vector2((a.x + b.x) / 2 + side.x, (a.y + b.y) / 2 + side.y);
            }
            else
            {
                point = new Vector2((a.x + b.x) / 2, (a.y + b.y) / 2);
            }

            InsertVertex(index + 1, point);
        }

        private void InsertVertex(int index, Vector2 point)
        {
            var shape = SelectedShape;
            if (shape == null) return;

            BeginEdit();
            shape.Points.Insert(index, point);
            FixRadius(shape);
            _vertex = index;
            AfterChange();
        }

        // The last vertex of a shape stays; delete the shape instead.
        private void DeleteVertex()
        {
            var shape = SelectedShape;
            if (shape == null || _vertex < 0 || shape.Points.Count < 2) return;

            BeginEdit();
            shape.Points.RemoveAt(_vertex);
            FixRadius(shape);
            _vertex = Math.Min(_vertex, shape.Points.Count - 1);
            AfterChange();
        }

        // The radius follows the shape type after the vertex count changes.
        private static void FixRadius(EditableShape shape)
        {
            if (shape.IsOutline)
                shape.Radius = 0;
            else if (!(shape.Radius > 0))
                shape.Radius = TypeChangeRadius;
        }

        private void OnRadiusChanged(object sender, EventArgs e)
        {
            if (_ignoreEvents || SelectedShape is not { HasRadius: true } shape) return;

            BeginNumericEdit();
            shape.Radius = (float)_radius.Value;
            AfterChange();
        }

        private void OnVertexFieldChanged(object sender, EventArgs e)
        {
            var shape = SelectedShape;
            if (_ignoreEvents || shape == null || _vertex < 0 || _vertex >= shape.Points.Count) return;

            BeginNumericEdit();
            shape.Points[_vertex] = new Vector2((float)_vertexX.Value, (float)_vertexY.Value);
            AfterChange();
        }

        // Call before every change: the undo stack keeps the state before it.
        private void BeginEdit()
        {
            _notice = null;
            _numericEditOpen = false;
            _undo.Push(TakeSnapshot());
            _redo.Clear();
        }

        private void BeginNumericEdit()
        {
            if (_numericEditOpen) return;

            BeginEdit();
            _numericEditOpen = true;
        }

        private void Undo() => Step(_undo, _redo);

        private void Redo() => Step(_redo, _undo);

        private void Step(Stack<Snapshot> from, Stack<Snapshot> to)
        {
            // Commits a numeric field that is still being typed in; its change becomes its own undo step.
            _canvas.Focus();
            _numericEditOpen = false;
            if (from.Count == 0) return;

            to.Push(TakeSnapshot());
            var snapshot = from.Pop();
            _shapes.Clear();
            _shapes.AddRange(snapshot.Shapes.Select(shape => shape.Clone()));
            _selected = snapshot.Shape;
            _vertex = snapshot.Vertex;
            AfterChange();
        }

        private Snapshot TakeSnapshot() => new Snapshot(_shapes.Select(shape => shape.Clone()).ToList(), _selected, _vertex);

        private void AfterChange()
        {
            _issues = _shapes
                .Select(shape => (IReadOnlyList<ColliderIssue>)ColliderValidator.Validate(shape.Points.Select(p => new Vec2(p.x, p.y)).ToArray(), shape.Radius))
                .ToList();
            _canvas.Issues = _issues;
            UpdateControls();
        }

        private void UpdateControls()
        {
            _ignoreEvents = true;

            var shape = SelectedShape;
            if (shape == null || _vertex >= shape.Points.Count) _vertex = -1;

            _shapeLabel.Text = shape == null ? "No shapes" : $"Shape {_selected + 1} of {_shapes.Count}: {shape.Description}";
            _previousButton.Enabled = _selected > 0;
            _nextButton.Enabled = _selected >= 0 && _selected < _shapes.Count - 1;
            _deleteShapeButton.Enabled = shape != null;
            _addVertexButton.Enabled = shape is { Points.Count: > 0 };
            _deleteVertexButton.Enabled = shape is { Points.Count: > 1 } && _vertex >= 0;
            _undoButton.Enabled = _undo.Count > 0;
            _redoButton.Enabled = _redo.Count > 0;

            // Outlines have radius 0, as the game requires (HullShape).
            _radius.Enabled = shape is { HasRadius: true };
            if (!_radius.ContainsFocus)
                _radius.Value = shape == null ? 0 : Math.Clamp((decimal)shape.Radius, _radius.Minimum, _radius.Maximum);

            var hasVertex = shape != null && _vertex >= 0;
            _vertexX.Enabled = _vertexY.Enabled = hasVertex;
            if (hasVertex && !_vertexX.ContainsFocus && !_vertexY.ContainsFocus)
            {
                var point = shape.Points[_vertex];
                _vertexX.Value = Math.Clamp((decimal)point.x, _vertexX.Minimum, _vertexX.Maximum);
                _vertexY.Value = Math.Clamp((decimal)point.y, _vertexY.Minimum, _vertexY.Maximum);
            }

            UpdateStatus();

            _canvas.SelectedShape = _selected;
            _canvas.SelectedVertex = _vertex;
            _ignoreEvents = false;
        }

        // Problems of the selected shape, then the numbers of the other invalid shapes.
        // Replaces all shapes with the outlines of the sprite (SpriteOutline), as one undo step.
        private void BuildFromSprite()
        {
            var sprite = _canvas.Image;
            if (sprite == null) return;

            // A copy, so the cached image of the database is never locked.
            using var bitmap = new Bitmap(sprite);
            var width = bitmap.Width;
            var height = bitmap.Height;
            var data = bitmap.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var bytes = new byte[data.Stride * height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            bitmap.UnlockBits(data);

            var threshold = (float)_alphaThreshold.Value * 255f;
            var solid = new bool[width * height];
            for (var j = 0; j < height; ++j)
            for (var i = 0; i < width; ++i)
                solid[j * width + i] = bytes[j * data.Stride + 4 * i + 3] >= threshold;

            // The image is rotated (ColliderCanvas, frame): game x grows up the image, game y to the left.
            var outlines = SpriteOutline.Build(solid, width, height, p => new Vec2(0.5f - p.Y / height, 0.5f - p.X / width), _tolerance);
            if (outlines.Count == 0)
            {
                _notice = $"No outline: no sprite pixel has alpha {_alphaThreshold.Value} or more.";
                UpdateStatus();
                return;
            }

            BeginEdit();
            _shapes.Clear();
            _shapes.AddRange(outlines.Select(outline => new EditableShape(outline.Select(p => new Vector2(p.X, p.Y)), 0f)));
            _selected = 0;
            _vertex = -1;
            _notice = $"Built {outlines.Count} outline{(outlines.Count == 1 ? "" : "s")} from the sprite (tolerance {_tolerance:G3}).";
            AfterChange();
        }

        private void UpdateStatus()
        {
            var own = _selected >= 0 && _selected < _issues.Count ? _issues[_selected] : Array.Empty<ColliderIssue>();
            var others = Enumerable.Range(0, _issues.Count)
                .Where(i => i != _selected && _issues[i].Any(issue => issue.IsError))
                .Select(i => (i + 1).ToString())
                .ToList();

            var parts = own.Select(issue => issue.Message).ToList();
            if (others.Count > 0) parts.Add($"Invalid shapes: {string.Join(", ", others)}.");
            if (_notice != null) parts.Insert(0, _notice);

            if (parts.Count == 0)
            {
                _status.ForeColor = SystemColors.GrayText;
                _status.Text = Hint;
            }
            else
            {
                _status.ForeColor = own.Any(issue => issue.IsError) || others.Count > 0 ? Color.Firebrick
                    : own.Count > 0 ? Color.DarkOrange : SystemColors.ControlText;
                _status.Text = string.Join(" ", parts);
            }
        }

        private EditableShape SelectedShape => _selected >= 0 && _selected < _shapes.Count ? _shapes[_selected] : null;

        private sealed record Snapshot(List<EditableShape> Shapes, int Shape, int Vertex);

        private const float DefaultRadius = 0.25f;
        // Radius of a circle or capsule made from another shape by adding or deleting a vertex.
        private const float TypeChangeRadius = 0.1f;
        private const string Hint = "Drag a vertex to move it. Double-click an edge to add a vertex. Wheel: zoom. Right or middle drag: pan.";

        private readonly List<EditableShape> _shapes;
        // Douglas–Peucker tolerance for "Build from sprite".
        private readonly float _tolerance;
        private readonly Stack<Snapshot> _undo = new();
        private readonly Stack<Snapshot> _redo = new();
        private IReadOnlyList<IReadOnlyList<ColliderIssue>> _issues = Array.Empty<IReadOnlyList<ColliderIssue>>();
        private int _selected;
        private int _vertex = -1;
        private bool _ignoreEvents;
        private bool _numericEditOpen;
        private bool _cancelClicked;
        // Result of the last "Build from sprite"; cleared by the next edit.
        private string _notice;
        private readonly List<EditableShape> _original;

        private ColliderCanvas _canvas;
        private ToolStripButton _previousButton;
        private ToolStripButton _nextButton;
        private ToolStripLabel _shapeLabel;
        private ToolStripButton _deleteShapeButton;
        private ToolStripButton _addVertexButton;
        private ToolStripButton _deleteVertexButton;
        private ToolStripButton _undoButton;
        private ToolStripButton _redoButton;
        private ToolStripButton _buildButton;
        private NumericUpDown _radius;
        private NumericUpDown _alphaThreshold;
        private NumericUpDown _vertexX;
        private NumericUpDown _vertexY;
        private Label _status;
    }
}
