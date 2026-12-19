
using System;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Payload;

public partial class MainWindow : Window
{
    private readonly PayloadOptions _options;

    public MainWindow(PayloadOptions options)
    {
        InitializeComponent();

        _options = options;

        ApplyOptions();
    }

    private void ApplyOptions()
    {
        Title = _options.Title;

        Left = _options.X;
        Top = _options.Y;

        Width = _options.Width;
        Height = _options.Height;

        Topmost = _options.Topmost;

        ContentTextBox.FontSize = _options.FontSize;

        byte alpha = (byte)Math.Round(
            _options.Opacity * 255 / 100);

        WindowBorder.Background = new SolidColorBrush(
            Color.FromArgb(alpha, 0, 0, 0));
    }

    // ヘッダーをドラッグして移動
    private void Header_MouseLeftButtonDown(
        object sender,
        MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    // 右下のハンドルでサイズ変更
    private void ResizeThumb_DragDelta(
        object sender,
        DragDeltaEventArgs e)
    {
        Width = Math.Max(
            MinWidth,
            Width + e.HorizontalChange);

        Height = Math.Max(
            MinHeight,
            Height + e.VerticalChange);
    }
}
