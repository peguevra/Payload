
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Payload;

public partial class MainWindow : Window
{
    private readonly PayloadOptions _options;
    private TextFileWatcher? _fileWatcher;
    private readonly DispatcherTimer _refreshTimer;

    private const int WM_MOUSEACTIVATE = 0x0021;
    private const int WM_WINDOWPOSCHANGING = 0x0046;

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    private static readonly IntPtr HWND_BOTTOM = new(1);
    private static readonly IntPtr MA_NOACTIVATE = new(3);

    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOACTIVATE = 0x0010;

    [StructLayout(LayoutKind.Sequential)]
    private struct WINDOWPOS
    {
        public IntPtr hwnd;
        public IntPtr hwndInsertAfter;
        public int x;
        public int y;
        public int cx;
        public int cy;
        public uint flags;
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr64(
        IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong32(
        IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr64(
        IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong32(
        IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int X,
        int Y,
        int cx,
        int cy,
        uint uFlags);

    private static IntPtr GetWindowLongPtr(
        IntPtr hWnd, int index)
    {
        return IntPtr.Size == 8
            ? GetWindowLongPtr64(hWnd, index)
            : new IntPtr(GetWindowLong32(hWnd, index));
    }

    private static void SetWindowLongPtr(
        IntPtr hWnd, int index, IntPtr value)
    {
        if (IntPtr.Size == 8)
        {
            SetWindowLongPtr64(hWnd, index, value);
        }
        else
        {
            SetWindowLong32(hWnd, index, value.ToInt32());
        }
    }

    public MainWindow(PayloadOptions options)
    {
        InitializeComponent();

        _options = options;

        ShowActivated = false;

        _refreshTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };

        _refreshTimer.Tick += RefreshTimer_Tick;

        ApplyOptions();

        if (_options.FilePath is not null)
        {
            StartWatching(_options.FilePath);
        }

        Loaded += MainWindow_Loaded;
        Closed += MainWindow_Closed;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        if (!_options.Bottom)
        {
            return;
        }

        IntPtr hwnd = new WindowInteropHelper(this).Handle;

        IntPtr exStyle = GetWindowLongPtr(hwnd, GWL_EXSTYLE);

        SetWindowLongPtr(
            hwnd,
            GWL_EXSTYLE,
            new IntPtr(exStyle.ToInt64() | WS_EX_NOACTIVATE));

        var source = (HwndSource)PresentationSource.FromVisual(this)!;
        source.AddHook(WindowHook);
    }

    private void MainWindow_Loaded(
        object sender,
        RoutedEventArgs e)
    {
        if (_options.Bottom)
        {
            MoveToBottom();
        }

        if (_options.FilePath is not null)
        {
            ContentTextBox.UpdateLayout();
            ContentTextBox.ScrollToEnd();
        }
    }

    private IntPtr WindowHook(
        IntPtr hwnd,
        int msg,
        IntPtr wParam,
        IntPtr lParam,
        ref bool handled)
    {
        if (!_options.Bottom)
        {
            return IntPtr.Zero;
        }

        if (msg == WM_MOUSEACTIVATE)
        {
            handled = true;
            return MA_NOACTIVATE;
        }

        if (msg == WM_WINDOWPOSCHANGING)
        {
            var position = Marshal.PtrToStructure<WINDOWPOS>(lParam);

            position.hwndInsertAfter = HWND_BOTTOM;
            position.flags |= SWP_NOACTIVATE;

            Marshal.StructureToPtr(position, lParam, false);
        }

        return IntPtr.Zero;
    }

    private void MoveToBottom()
    {
        SetWindowPos(
            new WindowInteropHelper(this).Handle,
            HWND_BOTTOM,
            0,
            0,
            0,
            0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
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

    private void StartWatching(string filePath)
    {
        try
        {
            _fileWatcher = new TextFileWatcher(
                filePath,
                _options.EncodingName);

            _fileWatcher.Changed += FileWatcher_Changed;

            ContentTextBox.Text = _fileWatcher.ReadCurrentTail();
            ContentTextBox.ScrollToEnd();

            // 変更通知とは別に、定期的な確認を開始
            _refreshTimer.Start();
        }
        catch (Exception ex) when (
            ex is IOException ||
            ex is UnauthorizedAccessException ||
            ex is ArgumentException)
        {
            ContentTextBox.Text =
                $"ファイルを読み込めませんでした。\n\n{ex.Message}";
        }
    }

    private void FileWatcher_Changed(
        object? sender,
        EventArgs e)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            // ファイル変更通知が来た場合は早めに再確認
            _refreshTimer.Stop();
            _refreshTimer.Start();
        }));
    }

    private void RefreshTimer_Tick(
        object? sender,
        EventArgs e)
    {
        if (_fileWatcher is null)
        {
            return;
        }

        try
        {
            string newContent = _fileWatcher.ReadCurrentTail();

            // 内容が同じなら画面を更新しない
            if (newContent == ContentTextBox.Text)
            {
                return;
            }

            bool wasAtBottom =
                ContentTextBox.GetLastVisibleLineIndex()
                >= ContentTextBox.LineCount - 1;

            int firstVisibleLine =
                ContentTextBox.GetFirstVisibleLineIndex();

            ContentTextBox.Text = newContent;

            if (wasAtBottom)
            {
                ContentTextBox.ScrollToEnd();
            }
            else
            {
                ContentTextBox.ScrollToLine(
                    Math.Max(0, firstVisibleLine));
            }
        }
        catch (IOException)
        {
            // 次回の定期確認で再試行
        }
        catch (UnauthorizedAccessException)
        {
            // 次回の定期確認で再試行
        }
    }

    private void MainWindow_Closed(
        object? sender,
        EventArgs e)
    {
        _refreshTimer.Stop();

        if (_fileWatcher is not null)
        {
            _fileWatcher.Changed -= FileWatcher_Changed;
            _fileWatcher.Dispose();
            _fileWatcher = null;
        }
    }

    private void Header_MouseLeftButtonDown(
        object sender,
        MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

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
