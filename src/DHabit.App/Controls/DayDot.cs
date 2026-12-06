using DHabit.Core.Domain;
using System.Windows.Input;

namespace DHabit.App.Controls;

/// <summary>Una celda de día para cuadrículas, tiras de semana y calendario.</summary>
public sealed class DayCellVm(DateOnly date, DayState state, string colorKey, bool tappable, string description)
{
    public DateOnly Date { get; } = date;
    public DayState State { get; set; } = state;
    public string ColorKey { get; } = colorKey;
    public bool Tappable { get; } = tappable;
    public string Description { get; } = description;
    public string Number => Date.Day.ToString();
}

public static class DayDotPainter
{
    public static void Draw(ICanvas canvas, RectF rect, DayState state, string colorKey, float progress = 1f, bool small = false, float? diameter = null)
    {
        float size = Math.Min(rect.Width, rect.Height);
        float d = diameter ?? (small ? Math.Min(size, 12) : Math.Min(size, rect.Width >= 46 ? 40 : 28));
        float cx = rect.Center.X, cy = rect.Center.Y, r = d / 2f - 1f;
        var habit = Tokens.Habit(colorKey);

        switch (state)
        {
            case DayState.Done:
                Fill(canvas, cx, cy, r, habit, progress);
                if (!small) Check(canvas, cx, cy, d, Tokens.On(habit), progress);
                break;
            case DayState.TodayDone:
                Fill(canvas, cx, cy, r, Tokens.Ember, progress);
                if (!small) Check(canvas, cx, cy, d, Tokens.OnEmber, progress);
                break;
            case DayState.TodayPending:
                canvas.StrokeColor = Tokens.Ember;
                canvas.StrokeSize = 2;
                canvas.StrokeDashPattern = null;
                canvas.DrawCircle(cx, cy, r - 1);
                break;
            case DayState.Missed:
                canvas.StrokeColor = Tokens.LineStrong;
                canvas.StrokeSize = 1.5f;
                canvas.StrokeDashPattern = small ? new float[] { 1.5f, 1.5f } : new float[] { 2.5f, 2.5f };
                canvas.DrawCircle(cx, cy, r - 0.75f);
                canvas.StrokeDashPattern = null;
                break;
            case DayState.Rest:
                canvas.FillColor = Tokens.HabitSoft(colorKey);
                canvas.FillCircle(cx, cy, r);
                break;
            case DayState.Extra:
                canvas.FillColor = Tokens.HabitSoft(colorKey);
                canvas.FillCircle(cx, cy, r);
                if (!small) Check(canvas, cx, cy, d, habit, 1f);
                break;
            case DayState.Future:
                canvas.StrokeColor = Tokens.Line;
                canvas.StrokeSize = 1.5f;
                canvas.StrokeDashPattern = null;
                canvas.DrawCircle(cx, cy, r - 0.75f);
                break;
            default:
                canvas.FillColor = Tokens.Line.WithAlpha(0.6f);
                canvas.FillCircle(cx, cy, Math.Max(1.5f, r * 0.18f));
                break;
        }
    }

    static void Fill(ICanvas canvas, float cx, float cy, float r, Color color, float progress)
    {
        canvas.FillColor = color;
        canvas.FillCircle(cx, cy, Math.Max(0.5f, r * Math.Clamp(progress, 0f, 1f)));
    }

    static void Check(ICanvas canvas, float cx, float cy, float d, Color color, float progress)
    {
        if (progress < 0.6f) return;
        var p = new PathF();
        float x0 = cx - d / 2f, y0 = cy - d / 2f;
        p.MoveTo(x0 + d * 0.29f, y0 + d * 0.52f);
        p.LineTo(x0 + d * 0.44f, y0 + d * 0.67f);
        p.LineTo(x0 + d * 0.72f, y0 + d * 0.35f);
        canvas.StrokeColor = color;
        canvas.StrokeSize = Math.Max(1.8f, d * 0.075f);
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.StrokeDashPattern = null;
        canvas.DrawPath(p);
    }
}

public sealed class DayDotDrawable(DayDot owner) : IDrawable
{
    public void Draw(ICanvas canvas, RectF dirtyRect) =>
        DayDotPainter.Draw(canvas, dirtyRect, owner.State, owner.ColorKey, owner.Progress, owner.Size == DayDotSize.Sm);
}

public enum DayDotSize { Sm, Md, Lg }

public sealed class DayDot : GraphicsView
{
    public static readonly BindableProperty StateProperty = BindableProperty.Create(nameof(State), typeof(DayState), typeof(DayDot), DayState.NotScheduled, propertyChanged: OnStateChanged);
    public static readonly BindableProperty ColorKeyProperty = BindableProperty.Create(nameof(ColorKey), typeof(string), typeof(DayDot), "moss", propertyChanged: (b, _, _) => ((DayDot)b).Invalidate());
    public static readonly BindableProperty SizeProperty = BindableProperty.Create(nameof(Size), typeof(DayDotSize), typeof(DayDot), DayDotSize.Md, propertyChanged: (b, _, _) => ((DayDot)b).ApplySize());
    public static readonly BindableProperty CommandProperty = BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(DayDot));
    public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(nameof(CommandParameter), typeof(object), typeof(DayDot));
    public static readonly BindableProperty TappableProperty = BindableProperty.Create(nameof(Tappable), typeof(bool), typeof(DayDot), true);
    public static readonly BindableProperty DescriptionProperty = BindableProperty.Create(nameof(Description), typeof(string), typeof(DayDot), null,
        propertyChanged: (b, _, n) => SemanticProperties.SetDescription((DayDot)b, n as string));

    public DayState State { get => (DayState)GetValue(StateProperty); set => SetValue(StateProperty, value); }
    public string ColorKey { get => (string)GetValue(ColorKeyProperty); set => SetValue(ColorKeyProperty, value); }
    public DayDotSize Size { get => (DayDotSize)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }
    public ICommand? Command { get => (ICommand?)GetValue(CommandProperty); set => SetValue(CommandProperty, value); }
    public object? CommandParameter { get => GetValue(CommandParameterProperty); set => SetValue(CommandParameterProperty, value); }
    public bool Tappable { get => (bool)GetValue(TappableProperty); set => SetValue(TappableProperty, value); }
    public string? Description { get => (string?)GetValue(DescriptionProperty); set => SetValue(DescriptionProperty, value); }

    public float Progress { get; private set; } = 1f;

    public DayDot()
    {
        Drawable = new DayDotDrawable(this);
        ApplySize();
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            if (!Tappable) return;
            var cmd = Command;
            if (cmd?.CanExecute(CommandParameter) == true) cmd.Execute(CommandParameter);
        };
        GestureRecognizers.Add(tap);
        if (Application.Current is { } app) app.RequestedThemeChanged += OnThemeChanged;
    }

    void OnThemeChanged(object? s, AppThemeChangedEventArgs e) => Invalidate();

    void ApplySize()
    {
        double px = Size switch { DayDotSize.Sm => 12, DayDotSize.Md => 44, _ => 48 };
        WidthRequest = px; HeightRequest = px;
        HorizontalOptions = LayoutOptions.Center; VerticalOptions = LayoutOptions.Center;
    }

    static void OnStateChanged(BindableObject b, object oldV, object newV)
    {
        var dot = (DayDot)b;
        var was = (DayState)oldV; var now = (DayState)newV;
        bool filled(DayState s) => s is DayState.Done or DayState.TodayDone;
        if (filled(now) && !filled(was) && dot.IsLoaded && dot.Size != DayDotSize.Sm && AnimationsAllowed())
        {
            dot.AbortAnimation("fill");
            dot.Animate("fill", v => { dot.Progress = (float)v; dot.Invalidate(); }, 0.15, 1, 16, 150, Easing.CubicOut,
                (_, _) => { dot.Progress = 1f; dot.Invalidate(); });
        }
        else
        {
            dot.Progress = 1f;
            dot.Invalidate();
        }
    }

    static bool AnimationsAllowed()
    {
#if ANDROID
        try
        {
            return Android.Provider.Settings.Global.GetFloat(
                Android.App.Application.Context.ContentResolver, Android.Provider.Settings.Global.AnimatorDurationScale, 1f) > 0f;
        }
        catch { return true; }
#else
        return true;
#endif
    }
}

