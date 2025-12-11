using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using Svg;

namespace WeatherGUI
{
    public static class SvgRegionLoader
    {
        //public static Renderer Attach(Panel targetPanel, string svgFilePath,
        //                      IDictionary<string, string>? svgToBom,
        //                      BOMfunctions bomFunctions)
        //{
        //    return new Renderer(targetPanel, svgFilePath, svgToBom, bomFunctions);
        //}

        public static Renderer Attach(Panel targetPanel,
                              string svgFilePath,
                              IDictionary<string, string>? svgToBom,
                              Func<string, bool>? isRegionGoodForFishing)
        {
            return new Renderer(targetPanel, svgFilePath, svgToBom, isRegionGoodForFishing);
        }

        public sealed class Renderer : IDisposable
        {
            //private readonly BOMfunctions _bomFunctions;
            private readonly Func<string, bool>? _isRegionGoodForFishing;

            private readonly Panel _panel;
            private readonly string _filePath;
            private readonly IDictionary<string, string> _svgToBom;

            private List<RegionModel> _regions = new();
            private Matrix _fitTransform = new();
            private float _fitScale = 1f;
            public IReadOnlyList<RegionModel> Regions => _regions;

            public event Action<RegionModel?>? HoverRegionChanged;
            public event Action<string, RegionModel?>? RegionClicked;

            private RegionModel? _hoverRegion = null;

            public void RequestRepaint() => _panel.Invalidate();

            public Renderer(Panel panel,
                string filePath,
                IDictionary<string, string>? svgToBom,
                Func<string, bool>? isRegionGoodForFishing)
            {
                _panel = panel ?? throw new ArgumentNullException(nameof(panel));
                _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
                _svgToBom = svgToBom ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                _isRegionGoodForFishing = isRegionGoodForFishing;

                // Defaults so Form1 doesn't need to.
                _panel.BackColor = Color.White;
                _panel.BorderStyle = BorderStyle.FixedSingle;

                // Wire events
                _panel.Paint += Panel_Paint;
                _panel.Resize += Panel_Resize;
                _panel.MouseMove += Panel_MouseMove;
                _panel.MouseLeave += Panel_MouseLeave;
                _panel.MouseClick += Panel_MouseClick;

                // Load once and render
                LoadSvgRegions();
                ComputeFitTransform();
                _panel.Invalidate();
            }



            private string ResolveBomName(RegionModel r)
            {
                // Prefer explicit map
                if (_svgToBom.TryGetValue(r.Id, out var name)) return name;
                if (_svgToBom.TryGetValue(r.Name, out name)) return name;

                // Fallback: normalize underscores/hyphens -> spaces
                var norm = r.Name.Replace("_", " ").Replace("-", " ").Trim();
                return norm;
            }

            private void Panel_MouseClick(object? sender, MouseEventArgs e)
            {
                using var inv = _fitTransform.Clone();
                inv.Invert();
                var pts = new[] { new PointF(e.X, e.Y) };
                inv.TransformPoints(pts);
                var svgPoint = pts[0];

                var hit = _regions.FirstOrDefault(r => r.Path.IsVisible(svgPoint));
                if (hit != null)
                {
                    string bomName = ResolveBomName(hit);
                    RegionClicked?.Invoke(bomName, hit);

                }
            }

            private void Panel_MouseLeave(object? sender, EventArgs e)
            {
                if (_hoverRegion != null)
                {
                    _hoverRegion = null;
                    _panel.Cursor = Cursors.Default; // <— add
                    HoverRegionChanged?.Invoke(null);
                    _panel.Invalidate();
                }
            }

            private void Panel_MouseMove(object? sender, MouseEventArgs e)
            {
                using var inv = _fitTransform.Clone();
                inv.Invert();
                var pts = new[] { new PointF(e.X, e.Y) };
                inv.TransformPoints(pts);
                var svgPoint = pts[0];

                var hit = _regions.FirstOrDefault(r => r.Path.IsVisible(svgPoint));
                if (!ReferenceEquals(hit, _hoverRegion))
                {
                    _hoverRegion = hit;
                    _panel.Cursor = (_hoverRegion != null) ? Cursors.Hand : Cursors.Default; // <— add
                    HoverRegionChanged?.Invoke(_hoverRegion);
                    _panel.Invalidate();
                }
            }

            private void Panel_Resize(object? sender, EventArgs e)
            {
                ComputeFitTransform();
                _panel.Invalidate();
            }

            private void Panel_Paint(object? sender, PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.White);

                if (_regions.Count > 0)
                {
                    using var xform = _fitTransform.Clone();
                    g.Transform = xform;

                    foreach (var r in _regions)
                    {
                        Color baseColor;

                        // Use the same resolver as clicks
                        string bomName = ResolveBomName(r);
                        bool isGood = _isRegionGoodForFishing?.Invoke(bomName) ?? true;

                        baseColor = isGood
                            ? Color.FromArgb(40, 0, 120, 215)
                            : Color.FromArgb(120, 200, 0, 0);

                        if (r == _hoverRegion)
                            baseColor = isGood
                                ? Color.FromArgb(120, 0, 120, 215)
                                : Color.FromArgb(200, 200, 0, 0);

                        using var fill = new SolidBrush(baseColor);
                        using var pen = new Pen(Color.Black, 1f / Math.Max(0.0001f, _fitScale));
                        g.FillPath(fill, r.Path);
                        g.DrawPath(pen, r.Path);
                    }

                    g.ResetTransform();
                }

                // HUD text
                float y = 6;
                g.DrawString($"Regions: {_regions.Count}  Panel: {_panel.ClientSize.Width}x{_panel.ClientSize.Height}",
                             _panel.Font, Brushes.Black, 6, y);
                y += _panel.Font.GetHeight(g) + 2;

                if (_hoverRegion != null)
                {
                    string bomName = ResolveBomName(_hoverRegion);
                    g.DrawString($"Hover: {bomName}", _panel.Font, Brushes.Black, 6, y);
                }
            }



            private void LoadSvgRegions()
            {
                _regions = LoadRegionsFromSvg(_filePath) ?? new List<RegionModel>();
            }

            private void ComputeFitTransform()
            {
                _fitTransform?.Dispose();
                _fitTransform = new Matrix();

                if (_regions.Count == 0)
                {
                    _fitScale = 1f;
                    return;
                }

                // Union of all path bounds
                var bounds = _regions[0].Bounds;
                for (int i = 1; i < _regions.Count; i++)
                    bounds = RectangleF.Union(bounds, _regions[i].Bounds);

                float pad = 12f;
                float w = Math.Max(1, _panel.ClientSize.Width - 2 * pad);
                float h = Math.Max(1, _panel.ClientSize.Height - 2 * pad);

                float sx = w / bounds.Width;
                float sy = h / bounds.Height;
                _fitScale = Math.Min(sx, sy);

                // Move bbox to origin -> scale -> center with padding
                _fitTransform.Translate(-bounds.Left, -bounds.Top, MatrixOrder.Append);
                _fitTransform.Scale(_fitScale, _fitScale, MatrixOrder.Append);

                float dx = pad + (w - bounds.Width * _fitScale) / 2f;
                float dy = pad + (h - bounds.Height * _fitScale) / 2f;
                _fitTransform.Translate(dx, dy, MatrixOrder.Append);
            }

            public void Dispose()
            {
                _panel.Paint -= Panel_Paint;
                _panel.Resize -= Panel_Resize;
                _panel.MouseMove -= Panel_MouseMove;
                _panel.MouseLeave -= Panel_MouseLeave;
                _panel.MouseClick -= Panel_MouseClick;

                if (_regions != null)
                {
                    foreach (var r in _regions)
                        r.Path?.Dispose();
                    _regions.Clear();
                }

                _fitTransform?.Dispose();
            }
        }

        /// <summary>Loads regions from an SVG file into a list of RegionModel objects.</summary>
        public static List<RegionModel> LoadRegionsFromSvg(string filePath)
        {
            var doc = SvgDocument.Open(filePath);
            var regions = new List<RegionModel>();

            // Prefer <path> elements; add others if needed later.
            foreach (var pathEl in doc.Descendants().OfType<SvgPath>())
            {
                // Most compatible way to get a GraphicsPath across Svg.NET versions:
                GraphicsPath? gp = pathEl.Path(null);
                if (gp == null || gp.PointCount == 0) continue;

                string id = pathEl.ID ?? "";
                string name = pathEl.Children.OfType<SvgTitle>().FirstOrDefault()?.Content ?? id;

                regions.Add(new RegionModel
                {
                    Id = id,
                    Name = name,
                    Path = gp // owned by RegionModel; disposed in Renderer.Dispose()
                });
            }

            return regions;
        }

        /// <summary>Simple container for a region shape.</summary>
        public sealed class RegionModel
        {
            public string Id { get; set; } = "";
            public string Name { get; set; } = "";
            public GraphicsPath Path { get; set; } = new GraphicsPath();
            public RectangleF Bounds => Path?.GetBounds() ?? RectangleF.Empty;
        }
    }
}