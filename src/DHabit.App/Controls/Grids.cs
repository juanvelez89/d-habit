using System.Collections;
using System.Windows.Input;
using DHabit.Core.Domain;

namespace DHabit.App.Controls;

/// <summary>Cuadrícula de 7 columnas con DayDots: tira de semana, semana editable y calendario mensual.</summary>
public sealed class DayGrid : ContentView
{
    public static readonly BindableProperty CellsProperty = BindableProperty.Create(nameof(Cells), typeof(IReadOnlyList<DayCellVm?>), typeof(DayGrid), null,
        propertyChanged: (b, _, _) => ((DayGrid)b).Rebuild());
    public static readonly BindableProperty HeadersProperty = BindableProperty.Create(nameof(Headers), typeof(IReadOnlyList<string>), typeof(DayGrid), null,
        propertyChanged: (b, _, _) => ((DayGrid)b).Rebuild());
    public static readonly BindableProperty CompactProperty = BindableProperty.Create(nameof(Compact), typeof(bool), typeof(DayGrid), false,
        propertyChanged: (b, _, _) => ((DayGrid)b).Rebuild());
    public static readonly BindableProperty ShowNumbersProperty = BindableProperty.Create(nameof(ShowNumbers), typeof(bool), typeof(DayGrid), false,
        propertyChanged: (b, _, _) => ((DayGrid)b).Rebuild());
    public static readonly BindableProperty CommandProperty = BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(DayGrid), null,
        propertyChanged: (b, _, _) => ((DayGrid)b).Rebuild());

    public IReadOnlyList<DayCellVm?>? Cells { get => (IReadOnlyList<DayCellVm?>?)GetValue(CellsProperty); set => SetValue(CellsProperty, value); }
    public IReadOnlyList<string>? Headers { get => (IReadOnlyList<string>?)GetValue(HeadersProperty); set => SetValue(HeadersProperty, value); }
    public bool Compact { get => (bool)GetValue(CompactProperty); set => SetValue(CompactProperty, value); }
    public bool ShowNumbers { get => (bool)GetValue(ShowNumbersProperty); set => SetValue(ShowNumbersProperty, value); }
    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }

    void Rebuild()
    {
        var cells = Cells;
        if (cells is null || cells.Count == 0) { Content = null; return; }

        var grid = new Grid { ColumnSpacing = 0, RowSpacing = Compact ? 0 : 2 };
        for (int c = 0; c < 7; c++) grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        int row = 0;
        if (Headers is { Count: 7 } headers && !Compact)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (int c = 0; c < 7; c++)
            {
                var l = new Label { Text = headers[c], Style = (Style)Application.Current!.Resources["Caption"], HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 4) };
                SemanticProperties.SetDescription(l, headers[c]);
                grid.Add(l, c, 0);
            }
            row = 1;
        }

        int rows = (int)Math.Ceiling(cells.Count / 7.0);
        for (int r = 0; r < rows; r++) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        for (int i = 0; i < cells.Count; i++)
        {
            var cell = cells[i];
            if (cell is null) continue;
            var dot = new DayDot
            {
                State = cell.State, ColorKey = cell.ColorKey,
                Size = Compact ? DayDotSize.Sm : DayDotSize.Md,
                Tappable = cell.Tappable && !Compact,
                Description = cell.Description,
                Command = Command, CommandParameter = cell
            };
            View view = dot;
            if (ShowNumbers && !Compact)
            {
                var num = new Label { Text = cell.Number, Style = (Style)Application.Current!.Resources["Numeral"], FontSize = 11, HorizontalTextAlignment = TextAlignment.Center,
                    TextColor = Tokens.InkMuted, InputTransparent = true, Margin = new Thickness(0, 4, 0, -4) };
                view = new VerticalStackLayout { Spacing = 0, Children = { num, dot } };
            }
            grid.Add(view, i % 7, row + i / 7);
        }
        Content = grid;
    }
}

public sealed class HeatmapView : GraphicsView
{
    public static readonly BindableProperty CellsProperty = BindableProperty.Create(nameof(Cells), typeof(IReadOnlyList<DayCellVm?>), typeof(HeatmapView), null,
        propertyChanged: (b, _, _) => ((HeatmapView)b).Invalidate());

    /// <summary>Columna = semana (más antigua primero), 7 celdas por semana en orden de días.</summary>
    public IReadOnlyList<DayCellVm?>? Cells { get => (IReadOnlyList<DayCellVm?>?)GetValue(CellsProperty); set => SetValue(CellsProperty, value); }

    public HeatmapView()
    {
        Drawable = new HeatmapDrawable(this);
        HeightRequest = 7 * 22 + 8;
        if (Application.Current is { } app) app.RequestedThemeChanged += (_, _) => Invalidate();
        SemanticProperties.SetDescription(this, Loc.T("heatmap"));
    }

    sealed class HeatmapDrawable(HeatmapView owner) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            var cells = owner.Cells;
            if (cells is null || cells.Count == 0) return;
            int weeks = (int)Math.Ceiling(cells.Count / 7.0);
            float cell = Math.Min(rect.Width / weeks, (rect.Height - 4) / 7f);
            float left = rect.X + (rect.Width - cell * weeks) / 2f;
            for (int i = 0; i < cells.Count; i++)
            {
                var c = cells[i];
                if (c is null) continue;
                int w = i / 7, d = i % 7;
                var r = new RectF(left + w * cell, rect.Y + 2 + d * cell, cell, cell);
                DayDotPainter.Draw(canvas, r, c.State, c.ColorKey, 1f, false, Math.Min(cell - 3, 18));
            }
        }
    }
}

public sealed class BarChartView : GraphicsView
{
    public static readonly BindableProperty ValuesProperty = BindableProperty.Create(nameof(Values), typeof(IReadOnlyList<double?>), typeof(BarChartView), null,
        propertyChanged: (b, _, _) => ((BarChartView)b).Invalidate());
    public static readonly BindableProperty LabelsProperty = BindableProperty.Create(nameof(Labels), typeof(IReadOnlyList<string>), typeof(BarChartView), null,
        propertyChanged: (b, _, _) => ((BarChartView)b).Invalidate());
    public static readonly BindableProperty ColorKeyProperty = BindableProperty.Create(nameof(ColorKey), typeof(string), typeof(BarChartView), "moss",
        propertyChanged: (b, _, _) => ((BarChartView)b).Invalidate());

    public IReadOnlyList<double?>? Values { get => (IReadOnlyList<double?>?)GetValue(ValuesProperty); set => SetValue(ValuesProperty, value); }
    public IReadOnlyList<string>? Labels { get => (IReadOnlyList<string>?)GetValue(LabelsProperty); set => SetValue(LabelsProperty, value); }
    public string ColorKey { get => (string)GetValue(ColorKeyProperty); set => SetValue(ColorKeyProperty, value); }

    public BarChartView()
    {
        Drawable = new BarDrawable(this);
        HeightRequest = 140;
        if (Application.Current is { } app) app.RequestedThemeChanged += (_, _) => Invalidate();
    }

    sealed class BarDrawable(BarChartView o) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            var v = o.Values; var l = o.Labels;
            if (v is null || v.Count == 0) return;
            float labelH = 18, top = 4, h = rect.Height - labelH - top;
            float slot = rect.Width / v.Count, bar = Math.Min(slot * 0.55f, 28);
            canvas.StrokeColor = Tokens.Line; canvas.StrokeSize = 1;
            canvas.DrawLine(rect.X, rect.Y + top + h, rect.Right, rect.Y + top + h);
            for (int i = 0; i < v.Count; i++)
            {
                float cx = rect.X + slot * (i + 0.5f);
                canvas.FillColor = Tokens.MossSoft;
                canvas.FillRoundedRectangle(cx - bar / 2, rect.Y + top, bar, h, 6);
                if (v[i] is double p)
                {
                    float bh = Math.Max(3f, (float)(h * p / 100.0));
                    canvas.FillColor = Tokens.Habit(o.ColorKey);
                    canvas.FillRoundedRectangle(cx - bar / 2, rect.Y + top + h - bh, bar, bh, 6);
                }
                if (l is not null && i < l.Count)
                {
                    canvas.FontColor = Tokens.InkMuted; canvas.FontSize = 12;
                    canvas.DrawString(l[i], cx - slot / 2, rect.Y + top + h + 2, slot, labelH, HorizontalAlignment.Center, VerticalAlignment.Center);
                }
            }
        }
    }
}

public sealed class LineChartView : GraphicsView
{
    public static readonly BindableProperty ValuesProperty = BindableProperty.Create(nameof(Values), typeof(IReadOnlyList<double?>), typeof(LineChartView), null,
        propertyChanged: (b, _, _) => ((LineChartView)b).Invalidate());
    public static readonly BindableProperty ColorKeyProperty = BindableProperty.Create(nameof(ColorKey), typeof(string), typeof(LineChartView), "moss",
        propertyChanged: (b, _, _) => ((LineChartView)b).Invalidate());

    public IReadOnlyList<double?>? Values { get => (IReadOnlyList<double?>?)GetValue(ValuesProperty); set => SetValue(ValuesProperty, value); }
    public string ColorKey { get => (string)GetValue(ColorKeyProperty); set => SetValue(ColorKeyProperty, value); }

    public LineChartView()
    {
        Drawable = new LineDrawable(this);
        HeightRequest = 120;
        if (Application.Current is { } app) app.RequestedThemeChanged += (_, _) => Invalidate();
    }

    sealed class LineDrawable(LineChartView o) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            var v = o.Values;
            if (v is null || v.Count < 2) return;
            float pad = 8, w = rect.Width - pad * 2, h = rect.Height - pad * 2;
            canvas.StrokeColor = Tokens.Line; canvas.StrokeSize = 1;
            foreach (var g in new[] { 0f, 0.5f, 1f })
            {
                float y = rect.Y + pad + h * g;
                canvas.DrawLine(rect.X + pad, y, rect.Right - pad, y);
            }
            var color = Tokens.Habit(o.ColorKey);
            PathF? path = null;
            var pts = new List<PointF>();
            for (int i = 0; i < v.Count; i++)
            {
                if (v[i] is not double p) { path = null; continue; }
                var pt = new PointF(rect.X + pad + w * i / (v.Count - 1), rect.Y + pad + h * (1f - (float)(p / 100.0)));
                pts.Add(pt);
                if (path is null) { path = new PathF(); path.MoveTo(pt); canvas.StrokeColor = color; }
                else path.LineTo(pt);
                if (i == v.Count - 1 || v[i + 1] is null)
                {
                    canvas.StrokeColor = color; canvas.StrokeSize = 2.5f; canvas.StrokeLineJoin = LineJoin.Round; canvas.StrokeLineCap = LineCap.Round;
                    canvas.DrawPath(path);
                    path = null;
                }
            }
            canvas.FillColor = color;
            foreach (var pt in pts) canvas.FillCircle(pt, 3.5f);
        }
    }
}

/// <summary>El mark de D-Habit: una D hecha de semana (tallo + 7 puntos, el �ltimo es hoy).</summary>
public sealed class MarkView : GraphicsView
{
    static readonly (float X, float Y, float R)[] Dots =
    {
        (25.18f, 9.83f, 3.6f), (32.97f, 15.03f, 3.6f), (38.17f, 22.82f, 3.6f), (40.0f, 32.0f, 3.6f),
        (38.17f, 41.18f, 3.6f), (32.97f, 48.97f, 3.6f), (25.18f, 54.17f, 4.2f)
    };

    public MarkView()
    {
        Drawable = new MarkDrawable();
        WidthRequest = 64; HeightRequest = 64;
        if (Application.Current is { } app) app.RequestedThemeChanged += (_, _) => Invalidate();
        SemanticProperties.SetDescription(this, "D-Habit");
    }

    sealed class MarkDrawable : IDrawable
    {
        public void Draw(ICanvas canvas, RectF rect)
        {
            float s = Math.Min(rect.Width, rect.Height) / 64f;
            float ox = rect.X + (rect.Width - 64 * s) / 2f, oy = rect.Y + (rect.Height - 64 * s) / 2f;
            var main = Tokens.IsDark ? Color.FromArgb("#F5F2EA") : Color.FromArgb("#2E6A4D");
            canvas.FillColor = main;
            canvas.FillRoundedRectangle(ox + 12 * s, oy + 8 * s, 8 * s, 48 * s, 4 * s);
            for (int i = 0; i < Dots.Length; i++)
            {
                var (x, y, r) = Dots[i];
                canvas.FillColor = i == Dots.Length - 1 ? Tokens.Ember : main;
                canvas.FillCircle(ox + x * s, oy + y * s, r * s);
            }
        }
    }
}



public static class PageLayout
{
    public const double MaxContentWidth = 640;

    /// <summary>En pantallas anchas (tablet, ventana de escritorio) centra el contenido con un ancho máximo.</summary>
    public static void ConstrainWidth(this ContentPage page)
    {
        page.SizeChanged += (_, _) =>
        {
            if (page.Content is not View v || page.Width <= 0) return;
            v.HorizontalOptions = LayoutOptions.Center;
            double target = Math.Min(page.Width, MaxContentWidth);
            if (Math.Abs(v.WidthRequest - target) > 0.5) v.WidthRequest = target;
        };
    }
}

public sealed class ProgressTrack : GraphicsView
{
    public static readonly BindableProperty ValueProperty = BindableProperty.Create(nameof(Value), typeof(double), typeof(ProgressTrack), 0.0,
        propertyChanged: (b, _, _) => ((ProgressTrack)b).Invalidate());

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    public ProgressTrack()
    {
        Drawable = new TrackDrawable(this);
        HeightRequest = 8;
        if (Application.Current is { } app) app.RequestedThemeChanged += (_, _) => Invalidate();
    }

    sealed class TrackDrawable(ProgressTrack o) : IDrawable
    {
        public void Draw(ICanvas canvas, RectF r)
        {
            float h = Math.Min(r.Height, 8), y = r.Y + (r.Height - h) / 2f;
            canvas.FillColor = Tokens.MossSoft;
            canvas.FillRoundedRectangle(r.X, y, r.Width, h, h / 2f);
            float w = (float)(r.Width * Math.Clamp(o.Value, 0, 1));
            if (w <= 0) return;
            canvas.FillColor = Tokens.Moss;
            canvas.FillRoundedRectangle(r.X, y, Math.Max(w, h), h, h / 2f);
        }
    }
}
