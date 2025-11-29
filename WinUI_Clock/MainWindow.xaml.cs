using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Microsoft.UI.Windowing;
using Microsoft.UI;
using Windows.Graphics;
using Microsoft.UI.Dispatching;
using WinRT.Interop;
using System.Runtime.InteropServices;
using global::Windows.UI;
using Windows.Foundation;
using System.Diagnostics;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Markup;

namespace WinUI_Clock
{
    /// <summary>
    /// An empty window that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        private DispatcherTimer? _timer;

        // SystemMetrics indices
        private const int SM_CXSCREEN = 0;
        private const int SM_CYSCREEN = 1;
        private const int SM_CYCAPTION = 4; // caption height

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        public MainWindow()
        {
            this.InitializeComponent();

            // Set window title once; TextBlock is bound to Title so UI updates automatically
            this.Title = "时钟";

            SetupClock();
            InitializeCustomTitleBar();
            // DrawClockFace should run after layout; hook Loaded on root element to ensure ActualWidth/Height are valid
            var root = this.Content as FrameworkElement;
            if (root != null)
            {
                root.Loaded += MainWindow_Loaded;
            }
        }

        private void MainWindow_Loaded(object? sender, RoutedEventArgs e)
        {
            DrawClockFace();
            // Also handle canvas size changes to redraw if resized
            var root = this.Content as FrameworkElement;
            var canvas = root?.FindName("ClockCanvas") as Canvas;
            if (canvas != null)
            {
                canvas.SizeChanged += (s, ev) => DrawClockFace();
            }
        }

        private void DrawClockFace()
        {
            // Get canvas by name from the Window content's namescope
            var root = this.Content as FrameworkElement;
            var canvas = root?.FindName("ClockCanvas") as Canvas;
            if (canvas == null)
                return;

            // Clear existing children so redraw is clean
            canvas.Children.Clear();

            // Use ActualWidth/Height for real size after layout
            double centerX = canvas.ActualWidth / 2.0;
            double centerY = canvas.ActualHeight / 2.0;
            Debug.WriteLine($"ClockCanvas size: {canvas.ActualWidth}x{canvas.ActualHeight}, center=({centerX},{centerY})");
            if (double.IsNaN(centerX) || double.IsNaN(centerY) || centerX <= 0 || centerY <= 0)
                return;

            double radius = Math.Min(centerX, centerY) - 6; // inset a bit

            // Draw minute ticks
            for (int m = 0; m < 60; m++)
            {
                double angle = m * 6 * Math.PI / 180.0; // radians
                double tickLen = (m % 5 == 0) ? 8 : 4;
                double tickThickness = (m % 5 == 0) ? 2 : 1;
                double start = radius - tickLen;
                double end = radius;
                double x1 = centerX + start * Math.Sin(angle);
                double y1 = centerY - start * Math.Cos(angle);
                double x2 = centerX + end * Math.Sin(angle);
                double y2 = centerY - end * Math.Cos(angle);
                var line = new Line
                {
                    X1 = x1,
                    Y1 = y1,
                    X2 = x2,
                    Y2 = y2,
                    Stroke = new SolidColorBrush(Color.FromArgb(0xFF, 0x88, 0x88, 0x88)),
                    StrokeThickness = tickThickness
                };
                canvas.Children.Add(line);
            }

            // Draw hour numbers and slightly longer hour ticks
            for (int h = 1; h <= 12; h++)
            {
                double angle = (h % 12) * 30 * Math.PI / 180.0; // radians

                //小时刻度与圆心的距离
                double tickStart = radius - 0; // inner
                double tickEnd = radius - 10;    // outer

                double x1 = centerX + tickStart * Math.Sin(angle);
                double y1 = centerY - tickStart * Math.Cos(angle);
                double x2 = centerX + tickEnd * Math.Sin(angle);
                double y2 = centerY - tickEnd * Math.Cos(angle);

                var hourLine = new Line()
                {
                    X1 = x1,
                    Y1 = y1,
                    X2 = x2,
                    Y2 = y2,
                    Stroke = new SolidColorBrush(Color.FromArgb(0xFF, 0xA0, 0xA0, 0xA0)),
                    StrokeThickness = 3
                };
                canvas.Children.Add(hourLine);

                // Number label position slightly inside tick
                double labelRadius = radius - 25; //小时数字与圆心的距离
                double lx = centerX + labelRadius * Math.Sin(angle);
                double ly = centerY - labelRadius * Math.Cos(angle);

                var tb = new TextBlock()
                {
                    Text = h.ToString(),
                    Foreground = new SolidColorBrush(Color.FromArgb(0xFF, 0xA0, 0xA0, 0xA0)),
                    FontSize = Math.Max(12, radius * 0.12),
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                    FontFamily = new FontFamily("Google Sans Code, Consolas, Noto Sans CJK SC, 微软雅黑, sans-serif")
                };
                canvas.Children.Add(tb);
                // center text roughly by its measured size
                tb.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var measured = tb.DesiredSize;
                Canvas.SetLeft(tb, lx - measured.Width / 2.0);
                Canvas.SetTop(tb, ly - measured.Height / 2.0);
            }
        }

        private void InitializeCustomTitleBar()
        {
            // Extend content into title bar and set our draggable region
            var hwnd = WindowNative.GetWindowHandle(this);
            var windowId = Win32Interop.GetWindowIdFromWindow(hwnd);
            var appWindow = AppWindow.GetFromWindowId(windowId);
            // set desired window size (pixels)
            var defaultdWidth = 1200;
            var defaultHeight = 1000;
            appWindow.Resize(new SizeInt32(defaultdWidth, defaultHeight));

            // Center the window on the primary screen
            try
            {
                int screenW = GetSystemMetrics(SM_CXSCREEN);
                int screenH = GetSystemMetrics(SM_CYSCREEN);
                int x = Math.Max(0, (screenW - defaultdWidth) / 2);
                int y = Math.Max(0, (screenH - defaultHeight) / 2);
                appWindow.Move(new PointInt32(x, y));
            }
            catch
            {
                // ignore if native call fails
            }

            appWindow.TitleBar.ExtendsContentIntoTitleBar = true;

            // If possible, set the XAML draggable region as the title bar
            try
            {
                this.ExtendsContentIntoTitleBar = true;
                this.SetTitleBar(TitleBarDrag);
            }
            catch { /* ignore if APIs not present */ }

            // Try to align the XAML title row and draggable region with the system caption height
            try
            {
                int captionHeight = GetSystemMetrics(SM_CYCAPTION);
                if (captionHeight > 0)
                {
                    // root is the top-level Grid in MainWindow.xaml
                    if (this.Content is Grid rootGrid && rootGrid.RowDefinitions.Count > 0)
                    {
                        // set the first row (title row) height to system caption height (pixels)
                        rootGrid.RowDefinitions[0].Height = new GridLength(captionHeight, GridUnitType.Pixel);
                    }

                    // ensure TitleBarDrag element height matches
                    var tbElement = (this.Content as FrameworkElement)?.FindName("TitleBarDrag") as FrameworkElement;
                    if (tbElement != null)
                    {
                        tbElement.Height = captionHeight;
                        tbElement.VerticalAlignment = VerticalAlignment.Top;
                    }
                }
            }
            catch
            {
                // ignore if unable to adjust
            }

            // Synchronize AppWindow title with Window.Title so taskbar/alt+tab show same text
            try
            {
                appWindow.Title = this.Title;
            }
            catch
            {
                // ignore if property not available
            }

            // Customize title bar colors to dark using AppWindow.TitleBar color properties if available
            var titleBar = appWindow.TitleBar;
            titleBar.BackgroundColor = Windows.UI.Color.FromArgb(0xFF, 0x30, 0x30, 0x30);
            // Use Windows.UI.Color for color values
            titleBar.ButtonBackgroundColor = Windows.UI.Color.FromArgb(0x00, 0x10, 0x10, 0x10); // transparent dark
            titleBar.ButtonForegroundColor = Windows.UI.Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF);
            titleBar.ButtonHoverBackgroundColor = Windows.UI.Color.FromArgb(0x33, 0x60, 0x60, 0x60);
            titleBar.ButtonHoverForegroundColor = Windows.UI.Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF);
            titleBar.ButtonPressedBackgroundColor = Windows.UI.Color.FromArgb(0x44, 0x30, 0x30, 0x30);
            titleBar.ButtonPressedForegroundColor = Windows.UI.Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF);

            // Title bar inactive colors (darker)
            titleBar.ButtonInactiveBackgroundColor = Windows.UI.Color.FromArgb(0x00, 0x10, 0x10, 0x10);
            titleBar.ButtonInactiveForegroundColor = Windows.UI.Color.FromArgb(0x99, 0xCC, 0xCC, 0xCC);
        }

        private async void SetupClock()
        {
            // Stop old timer if present
            if (_timer != null)
            {
                _timer.Stop();
                _timer.Tick -= Timer_Tick;
                _timer = null;
            }

            // Update display immediately
            UpdateTime(DateTime.Now);

            // Align first tick to next whole second
            var now = DateTime.Now;
            int msToNextSecond = 1000 - now.Millisecond;
            if (msToNextSecond <= 0) msToNextSecond = 1000;

            try
            {
                await Task.Delay(msToNextSecond);
            }
            catch (TaskCanceledException) { return; }

            // Create periodic timer aligned to whole seconds
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _timer.Tick += Timer_Tick;
            _timer.Start();

            // Ensure display is correct on the aligned boundary
            UpdateTime(DateTime.Now);
        }

        private void Timer_Tick(object? sender, object e)
        {
            UpdateTime(DateTime.Now);
        }

        private Run? GetRun(string name)
        {
            var root = this.Content as FrameworkElement;
            return root?.FindName(name) as Run;
        }

        private void UpdateTime(DateTime now)
        {
            // Time parts
            var hour = now.ToString("HH");
            var minute = now.ToString("mm");
            var second = now.ToString("ss");

            var root = this.Content as FrameworkElement;
            var hourTb = root?.FindName("HourText") as TextBlock;
            var minuteTb = root?.FindName("MinuteText") as TextBlock;
            var secondTb = root?.FindName("SecondText") as TextBlock;
            var colon1Tb = root?.FindName("Colon1Text") as TextBlock;
            var colon2Tb = root?.FindName("Colon2Text") as TextBlock;

            if (hourTb != null || minuteTb != null || secondTb != null)
            {
                hourTb?.Text = hour;
                minuteTb?.Text = minute;
                secondTb?.Text = second;
                colon1Tb?.Text = ":";
                colon2Tb?.Text = ":";
            }

            // Also update clock hands rotation
            try
            {
                // Include seconds into hour calculation for better precision
                double hourValue = now.Hour % 12 + (now.Minute + now.Second / 60.0) / 60.0;
                double minuteValue = now.Minute + now.Second / 60.0;
                // Use whole seconds so the second hand snaps to each second boundary
                double secondValue = now.Second;

                HourRotate.Angle = hourValue * 30; // 360/12
                MinuteRotate.Angle = minuteValue * 6; // 360/60
                SecondRotate.Angle = secondValue * 6;
            }
            catch { }

            // Date parts - update TextBlocks in DatePanel
            var yearTb = root?.FindName("YearText") as TextBlock;
            var monthTb = root?.FindName("MonthText") as TextBlock;
            var dayTb = root?.FindName("DayText") as TextBlock;
            var weekdayTb = root?.FindName("WeekdayText") as TextBlock;

            yearTb?.Text = now.ToString("yyyy");
            monthTb?.Text = now.ToString("MM");
            dayTb?.Text = now.ToString("dd");

            // Weekday mapping to Chinese short form (周一..周日)
            var dayOfWeek = now.DayOfWeek;
            string weekdayText = dayOfWeek switch
            {
                DayOfWeek.Monday => "周一",
                DayOfWeek.Tuesday => "周二",
                DayOfWeek.Wednesday => "周三",
                DayOfWeek.Thursday => "周四",
                DayOfWeek.Friday => "周五",
                DayOfWeek.Saturday => "周六",
                DayOfWeek.Sunday => "周日",
                _ => dayOfWeek.ToString()
            };
            weekdayTb?.Text = weekdayText;
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Exit();
        }

        private async void About_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Prepare a TitleTemplate that shows the app icon and the title text
                var dtXaml =
                    "<DataTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">" +
                    "<StackPanel Orientation=\"Horizontal\">" +
                    "<Image Width=\"20\" Height=\"20\" Margin=\"0,0,8,0\" Source=\"ms-appx:///Assets/Clock.ico\" />" +
                    "<TextBlock Text=\"关于\" VerticalAlignment=\"Center\" />" +
                    "</StackPanel>" +
                    "</DataTemplate>";

                DataTemplate? titleTemplate = null;
                try
                {
                    titleTemplate = (DataTemplate)XamlReader.Load(dtXaml);
                }
                catch
                {
                    // ignore if template load fails
                }

                var dialog = new ContentDialog
                {
                    Title = "关于",
                    Content = "时钟示例 - 深色模式，基于 WinUI",
                    CloseButtonText = "关闭",
                    DefaultButton = ContentDialogButton.Close,
                    XamlRoot = (this.Content as FrameworkElement)?.XamlRoot
                };

                if (titleTemplate != null)
                {
                    dialog.TitleTemplate = titleTemplate;
                }

                await dialog.ShowAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"About dialog failed: {ex}");
            }
        }

        private void AnalogToggle_Click(object sender, RoutedEventArgs e)
        {
            if (AnalogGrid.Visibility == Visibility.Visible)
                AnalogGrid.Visibility = Visibility.Collapsed;
            else
                AnalogGrid.Visibility = Visibility.Visible;
        }
    }
}
