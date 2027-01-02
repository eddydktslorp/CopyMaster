using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using Drawing = System.Drawing;

namespace CopyMaster
{
    public sealed class CopyMasterWindow : Window
    {
        private readonly AppController _app;
        private readonly Grid _root;
        private Border _searchContainer;
        private TextBox _searchBox;
        private TextBlock _searchPlaceholder;
        private Border _modeBadge;
        private Border _pauseBadge;
        private Grid _clipViewport;
        private Canvas _clipCanvas;
        private TranslateTransform _clipTranslate;
        private WrapPanel _clipPanel;
        private double _clipOffset;
        private bool _pendingReflow;
        private StackPanel _emptyPanel;
        private TextBlock _emptyTitle;
        private TextBlock _emptySubtitle;
        private TextBlock _emptyHint;
        private readonly Border _footer;
        private Border _resizeRow;
        private readonly Grid _settingsHost;
        private readonly SettingsView _settingsView;
        private readonly Grid _confirmHost;
        private readonly Border _toast;
        private readonly TextBlock _toastText;
        private readonly DispatcherTimer _toastTimer;
        private readonly DispatcherTimer _geometryTimer;
        private Action _confirmAction;
        private Popup _openPopup;
        private bool _suppressSearch;
        private bool _loaded;
        private bool _applyingMode;
        private bool _hasAppliedMode;
        private WindowMode _appliedMode;
        private bool _resizing;
        private double _resizeStartScreenY;
        private double _resizeStartHeight;
        private double _normalLeft;
        private double _normalTop;
        private bool _hasNormalPosition;
        private bool _forceClose;
        private string _queuedToast;
        private string _queuedTone;
        private const double ExpandedHeight = 188;
        private const double SettingsWidth = 700;
        private const double SettingsHeight = 680;
        private const double CardHeight = 110;
        private const double CardGap = 6;
        private const double ScrollStep = CardHeight + CardGap;

        private static readonly SolidColorBrush DeleteNormal = Frozen(Color.FromArgb(214, 220, 38, 38));
        private static readonly SolidColorBrush DeleteHover = Frozen(Color.FromRgb(239, 68, 68));

        public CopyMasterWindow(AppController app)
        {
            _app = app;
            Title = "CopyMaster";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;
            ShowInTaskbar = true;
            ShowActivated = true;
            WindowStartupLocation = WindowStartupLocation.Manual;
            AllowsTransparency = false;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            FontFamily = UiKit.UiFont;
            SetResourceReference(Window.BackgroundProperty, "WindowBg");

            try
            {
                using (Drawing.Icon icon = Drawing.Icon.ExtractAssociatedIcon(Process.GetCurrentProcess().MainModule.FileName))
                {
                    if (icon != null)
                    {
                        Icon = Imaging.CreateBitmapSourceFromHIcon(
                            icon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()
                        );
                    }
                }
            }
            catch { }

            WindowChrome chrome = new WindowChrome();
            chrome.CaptionHeight = 0;
            chrome.ResizeBorderThickness = new Thickness(5);
            chrome.GlassFrameThickness = new Thickness(0);
            chrome.CornerRadius = new CornerRadius(0);
            chrome.UseAeroCaptionButtons = false;
            WindowChrome.SetWindowChrome(this, chrome);

            _root = new Grid();
            _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            _root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Content = _root;

            Border header = BuildHeader();
            Grid.SetRow(header, 0);
            _root.Children.Add(header);
            BuildBody();

            _footer = new Border();
            _footer.BorderThickness = new Thickness(0, 1, 0, 0);
            _footer.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
            _footer.Padding = new Thickness(11, 5, 11, 6);
            _footer.Visibility = Visibility.Collapsed;
            Grid.SetRow(_footer, 2);
            _root.Children.Add(_footer);

            _resizeRow = BuildResizeRow();
            Grid.SetRow(_resizeRow, 3);
            _root.Children.Add(_resizeRow);

            _settingsHost = new Grid();
            _settingsHost.SetResourceReference(Panel.BackgroundProperty, "OverlayBackdrop");
            _settingsHost.Visibility = Visibility.Collapsed;
            _settingsHost.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.OriginalSource == _settingsHost && !_app.IsPasting) _app.CloseSettings();
            };
            Grid.SetRowSpan(_settingsHost, 4);
            Panel.SetZIndex(_settingsHost, 50);
            _settingsView = new SettingsView(_app);
            _settingsHost.Children.Add(_settingsView);
            _root.Children.Add(_settingsHost);

            _confirmHost = new Grid();
            _confirmHost.SetResourceReference(Panel.BackgroundProperty, "OverlayBackdrop");
            _confirmHost.Visibility = Visibility.Collapsed;
            _confirmHost.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.OriginalSource == _confirmHost) HideConfirm();
            };
            Grid.SetRowSpan(_confirmHost, 4);
            Panel.SetZIndex(_confirmHost, 60);
            _root.Children.Add(_confirmHost);

            _toast = new Border();
            _toast.CornerRadius = new CornerRadius(StudioProvider.Radius("Panel"));
            _toast.Padding = new Thickness(13, 7, 13, 7);
            _toast.HorizontalAlignment = HorizontalAlignment.Center;
            _toast.VerticalAlignment = VerticalAlignment.Bottom;
            _toast.Margin = new Thickness(0, 0, 0, 8);
            _toast.Visibility = Visibility.Collapsed;
            _toast.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
            _toast.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 12, ShadowDepth = 3, Opacity = 0.35, Color = Colors.Black
            };
            _toastText = UiKit.Text(string.Empty, 11, "AccentForeground", true, true);
            _toast.Child = _toastText;
            Grid.SetRowSpan(_toast, 4);
            Panel.SetZIndex(_toast, 70);
            _root.Children.Add(_toast);

            _toastTimer = new DispatcherTimer();
            _toastTimer.Interval = TimeSpan.FromMilliseconds(3800);
            _toastTimer.Tick += delegate { _toastTimer.Stop(); _toast.Visibility = Visibility.Collapsed; };

            _geometryTimer = new DispatcherTimer();
            _geometryTimer.Interval = TimeSpan.FromMilliseconds(350);
            _geometryTimer.Tick += delegate
            {
                SaveGeometryNow();
                if (_pendingReflow)
                {
                    _pendingReflow = false;
                    if (_app.IsExpanded && !_app.IsSettingsOpen) RefreshClips();
                }
            };

            SourceInitialized += delegate
            {
                IntPtr handle = new WindowInteropHelper(this).Handle;
                HwndSource source = HwndSource.FromHwnd(handle);
                if (source != null) _app.OnSourceInitialized(handle, source);
            };
            Loaded += OnLoaded;
            Closing += OnClosing;
            LocationChanged += OnLocationChanged;
            SizeChanged += OnSizeChanged;
            PreviewMouseWheel += OnWindowMouseWheel;
            Deactivated += delegate { _app.CaptureExternalForeground(); };
        }

        private static SolidColorBrush Frozen(Color color)
        {
            SolidColorBrush brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        public void EnsureHandle()
        {
            new WindowInteropHelper(this).EnsureHandle();
        }

        public void SetWindowOpacity(double value)
        {
            Opacity = Math.Max(0.84, Math.Min(1.0, value));
        }

        public void EnsureTopmost()
        {
            IntPtr handle = new WindowInteropHelper(this).Handle;
            if (handle == IntPtr.Zero) return;
            // HWND_TOPMOST con SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE.
            NativeMethods.SetWindowPos(handle, new IntPtr(-1), 0, 0, 0, 0, 0x0013);
        }

        public void ForceClose()
        {
            _forceClose = true;
            Close();
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _loaded = true;
            if (!_hasNormalPosition)
            {
                _normalLeft = Left;
                _normalTop = Top;
                _hasNormalPosition = true;
            }
            if (!_hasAppliedMode) ApplyMode();
            if (_queuedToast != null)
            {
                string message = _queuedToast;
                string tone = _queuedTone;
                _queuedToast = null;
                _queuedTone = null;
                ShowToast(message, tone);
            }
        }

        private void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_forceClose) return;
            e.Cancel = true;
            _app.HideToTrayFromClose();
        }

        private void OnLocationChanged(object sender, EventArgs e)
        {
            if (!_loaded || _applyingMode || _app.Mode == WindowMode.Settings || WindowState != WindowState.Normal)
                return;
            _normalLeft = Left;
            _normalTop = Top;
            _app.WindowBounds.X = (int)Math.Round(Left);
            _app.WindowBounds.Y = (int)Math.Round(Top);
            _geometryTimer.Stop();
            _geometryTimer.Start();
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (!_loaded || _applyingMode || _resizing || _app.Mode == WindowMode.Settings || WindowState != WindowState.Normal)
                return;
            if (e.WidthChanged && ActualWidth >= 500 && ActualWidth <= 1200)
            {
                _app.WindowBounds.Width = ActualWidth;
                _pendingReflow = true;
            }
            if (e.HeightChanged && _app.Mode == WindowMode.Collapsed)
            {
                _app.WindowBounds.Height = Math.Max(64, Math.Min(360, ActualHeight));
            }
            _geometryTimer.Stop();
            _geometryTimer.Start();
        }

        private void SaveGeometryNow()
        {
            _geometryTimer.Stop();
            _app.WindowBounds.X = (int)Math.Round(_normalLeft);
            _app.WindowBounds.Y = (int)Math.Round(_normalTop);
            _app.SaveLayout();
        }

        private static double Clamp(double value, double min, double max)
        {
            return Math.Max(min, Math.Min(max, value));
        }

        public void ApplyMode()
        {
            WindowMode mode = _app.Mode;
            if (_applyingMode) return;
            if (_hasAppliedMode && _appliedMode == mode) return;

            _applyingMode = true;
            try
            {
                Rect workArea = SystemParameters.WorkArea;
                double baseWidth = Clamp(_app.WindowBounds.Width, 500, Math.Min(1200, workArea.Width));
                double baseHeight = Clamp(_app.WindowBounds.Height, 64, Math.Min(360, workArea.Height));
                if (!_hasNormalPosition)
                {
                    double initialLeft = _app.WindowBounds.X.HasValue
                        ? _app.WindowBounds.X.Value
                        : workArea.Left + (workArea.Width - baseWidth) / 2.0;
                    double initialTop = _app.WindowBounds.Y.HasValue
                        ? _app.WindowBounds.Y.Value
                        : workArea.Top + 24;
                    _normalLeft = Clamp(initialLeft, workArea.Left, workArea.Left + Math.Max(0, workArea.Width - baseWidth));
                    _normalTop = Clamp(initialTop, workArea.Top, workArea.Top + Math.Max(0, workArea.Height - baseHeight));
                    _hasNormalPosition = true;
                }

                double targetWidth = baseWidth;
                double targetHeight = baseHeight;
                double targetLeft = _normalLeft;
                double targetTop = _normalTop;
                double maxWidth = Math.Min(1200, workArea.Width);

                if (mode == WindowMode.Settings)
                {
                    targetWidth = Math.Min(Math.Max(baseWidth, SettingsWidth), workArea.Width);
                    targetHeight = Math.Min(Math.Max(baseHeight, SettingsHeight), workArea.Height);
                    targetLeft = Clamp(_normalLeft - (targetWidth - baseWidth) / 2.0,
                        workArea.Left, workArea.Left + Math.Max(0, workArea.Width - targetWidth));
                    targetTop = Clamp(_normalTop, workArea.Top, workArea.Top + Math.Max(0, workArea.Height - targetHeight));
                    MinWidth = targetWidth;
                    MaxWidth = targetWidth;
                    MinHeight = targetHeight;
                    MaxHeight = targetHeight;
                }
                else if (mode == WindowMode.Expanded)
                {
                    targetHeight = Math.Min(Math.Max(baseHeight, ExpandedHeight), workArea.Height);
                    targetLeft = Clamp(_normalLeft, workArea.Left, workArea.Left + Math.Max(0, workArea.Width - baseWidth));
                    targetTop = Clamp(_normalTop, workArea.Top, workArea.Top + Math.Max(0, workArea.Height - targetHeight));
                    MinWidth = 500;
                    MaxWidth = maxWidth;
                    MinHeight = targetHeight;
                    MaxHeight = targetHeight;
                }
                else
                {
                    targetLeft = Clamp(_normalLeft, workArea.Left, workArea.Left + Math.Max(0, workArea.Width - baseWidth));
                    targetTop = Clamp(_normalTop, workArea.Top, workArea.Top + Math.Max(0, workArea.Height - baseHeight));
                    MinWidth = 500;
                    MaxWidth = maxWidth;
                    MinHeight = 64;
                    MaxHeight = Math.Min(360, workArea.Height);
                }

                Width = targetWidth;
                Height = targetHeight;
                Left = targetLeft;
                Top = targetTop;
                _appliedMode = mode;
                _hasAppliedMode = true;
            }
            finally
            {
                _applyingMode = false;
            }
        }

        private void StartWindowDrag(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;
            try { DragMove(); } catch { }
        }

        private Border BuildHeader()
        {
            Border header = new Border();
            header.Height = 36;
            header.BorderThickness = new Thickness(0, 0, 0, 1);
            header.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
            header.Padding = new Thickness(10, 0, 10, 0);
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel brand = new StackPanel();
            brand.Orientation = Orientation.Horizontal;
            brand.VerticalAlignment = VerticalAlignment.Center;
            brand.Cursor = Cursors.SizeAll;
            brand.Background = Brushes.Transparent;
            brand.MouseLeftButtonDown += StartWindowDrag;
            Grid logo = new Grid();
            logo.Width = 16;
            logo.Height = 16;
            Border logoBack = new Border();
            logoBack.Width = 12;
            logoBack.Height = 12;
            logoBack.CornerRadius = new CornerRadius(4);
            logoBack.HorizontalAlignment = HorizontalAlignment.Left;
            logoBack.VerticalAlignment = VerticalAlignment.Top;
            logoBack.BorderThickness = new Thickness(1);
            logoBack.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
            logoBack.Opacity = 0.65;
            Border logoFront = new Border();
            logoFront.Width = 12;
            logoFront.Height = 12;
            logoFront.CornerRadius = new CornerRadius(4);
            logoFront.HorizontalAlignment = HorizontalAlignment.Right;
            logoFront.VerticalAlignment = VerticalAlignment.Bottom;
            logoFront.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
            logo.Children.Add(logoBack);
            logo.Children.Add(logoFront);
            brand.Children.Add(logo);
            TextBlock title = UiKit.Text("CopyMaster", 11.5, "TextPrimary", true);
            title.Margin = new Thickness(6, 0, 0, 0);
            title.VerticalAlignment = VerticalAlignment.Center;
            brand.Children.Add(title);
            grid.Children.Add(brand);

            StackPanel menus = new StackPanel();
            menus.Orientation = Orientation.Horizontal;
            menus.VerticalAlignment = VerticalAlignment.Center;
            menus.Margin = new Thickness(7, 0, 0, 0);
            string[] names = new string[] { "Archivo", "Editar", "Vista" };
            foreach (string name in names)
            {
                string fixedName = name;
                Button menu = UiKit.GhostButton(name);
                menu.Padding = new Thickness(7, 3, 7, 3);
                menu.FontSize = 11;
                menu.Click += delegate { OpenMainMenu(menu, fixedName); };
                menus.Children.Add(menu);
            }
            Grid.SetColumn(menus, 1);
            grid.Children.Add(menus);

            Border spacer = new Border();
            spacer.Background = Brushes.Transparent;
            spacer.Cursor = Cursors.SizeAll;
            spacer.MouseLeftButtonDown += StartWindowDrag;
            Grid.SetColumn(spacer, 2);
            grid.Children.Add(spacer);

            _searchContainer = new Border();
            _searchContainer.Width = 136;
            _searchContainer.Height = 24;
            _searchContainer.CornerRadius = new CornerRadius(8);
            _searchContainer.BorderThickness = new Thickness(1);
            _searchContainer.SetResourceReference(Border.BackgroundProperty, "SearchBg");
            _searchContainer.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
            _searchContainer.Padding = new Thickness(7, 0, 7, 0);
            _searchContainer.VerticalAlignment = VerticalAlignment.Center;
            _searchContainer.Margin = new Thickness(0, 0, 8, 0);
            _searchContainer.Visibility = Visibility.Collapsed;
            Grid searchGrid = new Grid();
            _searchPlaceholder = UiKit.Text("Buscar en el historial…", 10, "TextSecondary");
            _searchPlaceholder.VerticalAlignment = VerticalAlignment.Center;
            _searchPlaceholder.IsHitTestVisible = false;
            _searchBox = new TextBox();
            _searchBox.FontFamily = UiKit.UiFont;
            _searchBox.FontSize = 10.5;
            _searchBox.Background = Brushes.Transparent;
            _searchBox.BorderThickness = new Thickness(0);
            _searchBox.Padding = new Thickness(0);
            _searchBox.VerticalContentAlignment = VerticalAlignment.Center;
            _searchBox.SetResourceReference(Control.ForegroundProperty, "TextPrimary");
            _searchBox.SetResourceReference(TextBoxBase.CaretBrushProperty, "TextPrimary");
            _searchBox.SetResourceReference(TextBox.SelectionBrushProperty, "AccentBrush");
            _searchBox.ToolTip = "Buscar en el historial";
            AutomationProperties.SetName(_searchBox, "Buscar en el historial");
            _searchBox.TextChanged += delegate
            {
                UpdateSearchPlaceholder();
                if (_suppressSearch) return;
                _app.SetSearch(_searchBox.Text);
                ResetClipScroll();
                RefreshClips();
                RefreshFooter();
            };
            _searchBox.GotKeyboardFocus += delegate { UpdateSearchPlaceholder(); };
            _searchBox.LostKeyboardFocus += delegate { UpdateSearchPlaceholder(); };
            searchGrid.Children.Add(_searchPlaceholder);
            searchGrid.Children.Add(_searchBox);
            _searchContainer.Child = searchGrid;
            Grid.SetColumn(_searchContainer, 3);
            grid.Children.Add(_searchContainer);

            StackPanel badges = new StackPanel();
            badges.Orientation = Orientation.Horizontal;
            badges.VerticalAlignment = VerticalAlignment.Center;
            _modeBadge = UiKit.Border(
                UiKit.TextBlock("Modo elegir", 9, "AccentForeground", FontWeights.SemiBold, false),
                "AccentBrush", null, 10, new Thickness(7, 2, 7, 2)
            );
            _modeBadge.Margin = new Thickness(0, 0, 5, 0);
            _modeBadge.Visibility = Visibility.Collapsed;
            badges.Children.Add(_modeBadge);
            _pauseBadge = UiKit.Border(
                UiKit.TextBlock("Captura pausada", 9, "TextSecondary", FontWeights.SemiBold, false),
                "CardBg", "BorderBrushSoft", 10, new Thickness(7, 2, 7, 2)
            );
            _pauseBadge.Visibility = Visibility.Collapsed;
            badges.Children.Add(_pauseBadge);
            Grid.SetColumn(badges, 4);
            grid.Children.Add(badges);

            StackPanel controls = new StackPanel();
            controls.Orientation = Orientation.Horizontal;
            controls.VerticalAlignment = VerticalAlignment.Center;
            controls.Margin = new Thickness(9, 0, 0, 0);
            Border minimize = MakeDotButton(Color.FromRgb(251, 191, 36), Color.FromRgb(245, 158, 11),
                delegate { WindowState = WindowState.Minimized; }, "Minimizar");
            minimize.Margin = new Thickness(0, 0, 5, 0);
            Border hide = MakeDotButton(Color.FromRgb(248, 113, 113), Color.FromRgb(239, 68, 68),
                delegate { _app.HideToTrayFromClose(); }, "Ocultar en la bandeja");
            controls.Children.Add(minimize);
            controls.Children.Add(hide);
            Grid.SetColumn(controls, 5);
            grid.Children.Add(controls);

            header.Child = grid;
            return header;
        }

        private static Border MakeDotButton(Color normal, Color hover, Action onClick, string tip)
        {
            Border dot = new Border();
            dot.Width = 12;
            dot.Height = 12;
            dot.CornerRadius = new CornerRadius(6);
            SolidColorBrush normalBrush = Frozen(normal);
            SolidColorBrush hoverBrush = Frozen(hover);
            dot.Background = normalBrush;
            dot.Cursor = Cursors.Hand;
            dot.ToolTip = tip;
            dot.MouseEnter += delegate { dot.Background = hoverBrush; };
            dot.MouseLeave += delegate { dot.Background = normalBrush; };
            dot.MouseLeftButtonUp += delegate { onClick(); };
            return dot;
        }

        private void BuildBody()
        {
            Grid body = new Grid();
            Grid.SetRow(body, 1);
            _clipViewport = new Grid();
            _clipViewport.ClipToBounds = true;
            _clipViewport.Margin = new Thickness(8, 5, 8, 2);
            _clipViewport.Background = Brushes.Transparent;
            _clipViewport.ToolTip = "Rueda del ratón para recorrer el historial.";
            // El Canvas mide el WrapPanel con altura ilimitada. Sin esto, WPF aplica
            // un clip de layout a las filas que quedan fuera del viewport y nunca
            // se dibujan al desplazarse.
            _clipCanvas = new Canvas();
            _clipCanvas.HorizontalAlignment = HorizontalAlignment.Stretch;
            _clipCanvas.VerticalAlignment = VerticalAlignment.Stretch;
            _clipViewport.Children.Add(_clipCanvas);
            _clipPanel = new WrapPanel();
            _clipPanel.Orientation = Orientation.Horizontal;
            _clipPanel.HorizontalAlignment = HorizontalAlignment.Left;
            _clipPanel.VerticalAlignment = VerticalAlignment.Top;
            _clipTranslate = new TranslateTransform();
            _clipPanel.RenderTransform = _clipTranslate;
            _clipCanvas.Children.Add(_clipPanel);
            body.Children.Add(_clipViewport);

            _emptyPanel = new StackPanel();
            _emptyPanel.VerticalAlignment = VerticalAlignment.Center;
            _emptyPanel.HorizontalAlignment = HorizontalAlignment.Center;
            _emptyPanel.Margin = new Thickness(24, 0, 24, 0);
            _emptyPanel.Visibility = Visibility.Collapsed;
            _emptyTitle = UiKit.Text("Tu portapapeles está listo", 12.5, "TextPrimary", true);
            _emptyTitle.HorizontalAlignment = HorizontalAlignment.Center;
            _emptySubtitle = UiKit.Text("Copia texto o una imagen y aparecerá aquí.", 10, "TextSecondary");
            _emptySubtitle.HorizontalAlignment = HorizontalAlignment.Center;
            _emptySubtitle.Margin = new Thickness(0, 3, 0, 0);
            _emptyHint = UiKit.Text(string.Empty, 10, "TextSecondary", false, true);
            _emptyHint.HorizontalAlignment = HorizontalAlignment.Center;
            _emptyHint.TextAlignment = TextAlignment.Center;
            _emptyHint.Margin = new Thickness(0, 5, 0, 0);
            _emptyPanel.Children.Add(_emptyTitle);
            _emptyPanel.Children.Add(_emptySubtitle);
            _emptyPanel.Children.Add(_emptyHint);
            body.Children.Add(_emptyPanel);
            _root.Children.Add(body);
        }

        private void OnWindowMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (_app.IsSettingsOpen || _confirmHost.Visibility == Visibility.Visible || !_app.IsExpanded) return;
            double max = Math.Max(0, _clipPanel.ActualHeight - _clipViewport.ActualHeight);
            if (max <= 0) return;
            // Un giro normal mueve ~40 px: nunca salta una fila completa de golpe.
            double delta = Math.Max(-ScrollStep, Math.Min(ScrollStep, -e.Delta / 3.0));
            double target = Math.Max(0, Math.Min(max, _clipOffset + delta));
            if (Math.Abs(target - _clipOffset) > 0.05)
            {
                _clipOffset = target;
                DoubleAnimation animation = new DoubleAnimation(
                    _clipTranslate.Y, -_clipOffset, TimeSpan.FromMilliseconds(150)
                );
                animation.EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut };
                animation.FillBehavior = FillBehavior.HoldEnd;
                _clipTranslate.BeginAnimation(TranslateTransform.YProperty, animation);
            }
            e.Handled = true;
        }

        private Border BuildResizeRow()
        {
            Border row = new Border();
            row.Height = 6;
            row.Background = Brushes.Transparent;
            row.Cursor = Cursors.SizeNS;
            row.ToolTip = "Arrastra para cambiar la altura de la barra";
            Border grip = new Border();
            grip.Width = 32;
            grip.Height = 3;
            grip.CornerRadius = new CornerRadius(2);
            grip.HorizontalAlignment = HorizontalAlignment.Center;
            grip.VerticalAlignment = VerticalAlignment.Center;
            grip.SetResourceReference(Border.BackgroundProperty, "BorderBrushSoft");
            row.Child = grip;
            row.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (_app.Mode != WindowMode.Collapsed) return;
                _resizing = true;
                _resizeStartScreenY = row.PointToScreen(e.GetPosition(row)).Y;
                _resizeStartHeight = Height;
                row.CaptureMouse();
                e.Handled = true;
            };
            row.MouseMove += delegate(object sender, MouseEventArgs e)
            {
                if (!_resizing) return;
                double currentY = row.PointToScreen(e.GetPosition(row)).Y;
                DpiScale dpi = VisualTreeHelper.GetDpi(this);
                double delta = (currentY - _resizeStartScreenY) / dpi.DpiScaleY;
                double target = Clamp(_resizeStartHeight + delta, 64, Math.Min(360, SystemParameters.WorkArea.Height));
                Height = target;
                _app.WindowBounds.Height = target;
            };
            row.MouseLeftButtonUp += delegate
            {
                if (!_resizing) return;
                _resizing = false;
                row.ReleaseMouseCapture();
                _app.WindowBounds.Height = Height;
                SaveGeometryNow();
            };
            row.LostMouseCapture += delegate { _resizing = false; };
            return row;
        }

        private void UpdateHeaderState()
        {
            bool showSearch = _app.IsExpanded && _app.Settings.SearchEnabled && !_app.IsSettingsOpen;
            _searchContainer.Visibility = showSearch ? Visibility.Visible : Visibility.Collapsed;
            _modeBadge.Visibility = _app.IsChooseMode ? Visibility.Visible : Visibility.Collapsed;
            _pauseBadge.Visibility = _app.IsCapturePaused ? Visibility.Visible : Visibility.Collapsed;
            string targetText = _app.SearchText ?? string.Empty;
            if (!string.Equals(_searchBox.Text, targetText, StringComparison.Ordinal))
            {
                _suppressSearch = true;
                _searchBox.Text = targetText;
                _suppressSearch = false;
            }
            UpdateSearchPlaceholder();
        }

        private void UpdateSearchPlaceholder()
        {
            bool empty = string.IsNullOrEmpty(_searchBox.Text);
            _searchPlaceholder.Visibility = empty && !_searchBox.IsKeyboardFocused
                ? Visibility.Visible : Visibility.Collapsed;
        }

        private void OpenMainMenu(Button anchor, string name)
        {
            if (_openPopup != null) _openPopup.IsOpen = false;
            List<MenuEntry> entries = new List<MenuEntry>();
            if (name == "Archivo")
            {
                entries.Add(new MenuEntry("Ajustes…", delegate { _app.OpenSettings(); }));
                entries.Add(new MenuEntry("Ocultar ventana", delegate { _app.HideWindow(); }));
                entries.Add(MenuEntry.Separator());
                entries.Add(new MenuEntry("Salir", delegate { _app.Exit(); }));
            }
            else if (name == "Editar")
            {
                bool hasClips = _app.Clips.Count > 0;
                entries.Add(new MenuEntry(
                    (_app.IsChooseMode ? "✓ " : string.Empty) + "Elegir varios…",
                    delegate { _app.SetChooseMode(!_app.IsChooseMode); },
                    !hasClips
                ));
                entries.Add(new MenuEntry("Borrar todo…", delegate { _app.RequestClearHistory(); }, !hasClips));
                entries.Add(MenuEntry.Separator());
                entries.Add(new MenuEntry(
                    (_app.IsCapturePaused ? "✓ " : string.Empty) + "Pausar captura",
                    delegate { _app.ToggleCapturePaused(); }
                ));
            }
            else
            {
                entries.Add(new MenuEntry(
                    _app.IsExpanded ? "Contraer barra" : "Expandir barra",
                    delegate { _app.ToggleExpanded(); }
                ));
                entries.Add(MenuEntry.Separator());
                entries.Add(new MenuEntry("Ocultar paleta", delegate { _app.HideWindow(); }));
            }
            ShowMenu(anchor, entries);
        }

        private void ShowMenu(Button anchor, List<MenuEntry> entries)
        {
            Popup popup = new Popup();
            popup.AllowsTransparency = true;
            popup.StaysOpen = false;
            popup.PlacementTarget = anchor;
            popup.Placement = PlacementMode.Bottom;
            popup.HorizontalOffset = -5;
            popup.VerticalOffset = 2;
            popup.PopupAnimation = PopupAnimation.Fade;

            Border panel = new Border();
            panel.CornerRadius = new CornerRadius(StudioProvider.Radius("Card"));
            panel.BorderThickness = new Thickness(1);
            panel.Padding = new Thickness(4);
            panel.Margin = new Thickness(5);
            panel.MinWidth = 186;
            panel.SetResourceReference(Border.BackgroundProperty, "CardBg");
            panel.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
            panel.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 18, ShadowDepth = 5, Opacity = 0.4, Color = Colors.Black
            };
            StackPanel stack = new StackPanel();
            foreach (MenuEntry entry in entries)
            {
                if (entry.IsSeparator)
                {
                    Border line = new Border();
                    line.Height = 1;
                    line.Margin = new Thickness(4, 4, 4, 4);
                    line.SetResourceReference(Border.BackgroundProperty, "BorderBrushSoft");
                    stack.Children.Add(line);
                    continue;
                }
                MenuEntry fixedEntry = entry;
                Button item = UiKit.GhostButton(
                    (entry.Checked ? "✓ " : string.Empty) + entry.Label,
                    entry.Disabled ? "TextSecondary" : "TextPrimary"
                );
                item.HorizontalContentAlignment = HorizontalAlignment.Left;
                item.Width = 184;
                item.Padding = new Thickness(9, 6, 9, 6);
                item.IsEnabled = !entry.Disabled;
                item.Click += delegate
                {
                    popup.IsOpen = false;
                    if (fixedEntry.Action != null) fixedEntry.Action();
                };
                stack.Children.Add(item);
            }
            panel.Child = stack;
            popup.Child = panel;
            popup.Closed += delegate { if (_openPopup == popup) _openPopup = null; };
            _openPopup = popup;
            popup.IsOpen = true;
        }

        private sealed class MenuEntry
        {
            public string Label;
            public Action Action;
            public bool Disabled;
            public bool Checked;
            public bool IsSeparator;

            public MenuEntry(string label, Action action)
                : this(label, action, false)
            {
            }

            public MenuEntry(string label, Action action, bool disabled)
            {
                Label = label;
                Action = action;
                Disabled = disabled;
                Checked = false;
                IsSeparator = false;
            }

            public static MenuEntry Separator()
            {
                MenuEntry entry = new MenuEntry(string.Empty, null, true);
                entry.IsSeparator = true;
                return entry;
            }
        }

        public void RefreshState()
        {
            ApplyMode();
            if (IsVisible)
            {
                Topmost = true;
                EnsureTopmost();
            }
            UpdateHeaderState();
            _settingsHost.Visibility = _app.IsSettingsOpen ? Visibility.Visible : Visibility.Collapsed;
            _resizeRow.Visibility = _app.Mode == WindowMode.Collapsed ? Visibility.Visible : Visibility.Collapsed;
            RefreshClips();
            RefreshFooter();
            if (_app.IsSettingsOpen) _settingsView.RefreshFromModel();
        }

        public void RefreshThemeState()
        {
            if (_settingsView != null) _settingsView.RefreshFromModel();
        }

        private void RefreshClips()
        {
            List<ClipModel> visible = _app.GetVisibleClips();
            _clipPanel.Children.Clear();
            bool empty = visible.Count == 0;
            _clipViewport.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
            _emptyPanel.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            if (empty)
            {
                if (_app.Clips.Count == 0)
                {
                    _emptyTitle.Text = "Tu portapapeles está listo";
                    _emptySubtitle.Text = "Copia texto o una imagen y aparecerá aquí.";
                    _emptyHint.Text = "Pulsa " + HotkeySpec.FormatDisplay(_app.Settings.ShortcutToggle) +
                        " desde cualquier aplicación para abrir el overlay.";
                    _emptyHint.Visibility = Visibility.Visible;
                }
                else
                {
                    string query = _app.SearchText ?? string.Empty;
                    _emptyTitle.Text = "Sin resultados para «" + QueryForDisplay(query) + "»";
                    _emptySubtitle.Text = "Prueba con otro texto o limpia la búsqueda.";
                    _emptyHint.Visibility = Visibility.Collapsed;
                }
                return;
            }

            double viewportWidth = _clipViewport.ActualWidth;
            if (viewportWidth < 100) viewportWidth = Math.Max(320, _app.WindowBounds.Width - 16);
            _clipPanel.Width = viewportWidth;
            double usable = Math.Max(100, viewportWidth - 1.5);
            int columns = Math.Max(3, Math.Min(8, (int)Math.Round(usable / 138.0)));
            // Cada tarjeta ocupa su ancho más CardGap (también la última de la fila).
            double cardWidth = Math.Floor(usable / columns) - CardGap;
            for (int i = 0; i < visible.Count; i++)
            {
                FrameworkElement card = BuildClipCard(visible[i], cardWidth, CardHeight);
                _clipPanel.Children.Add(card);
            }
            Dispatcher.BeginInvoke(new Action(ClampClipScroll), DispatcherPriority.Loaded);
        }

        private void ResetClipScroll()
        {
            _clipOffset = 0;
            if (_clipTranslate == null) return;
            _clipTranslate.BeginAnimation(TranslateTransform.YProperty, null);
            _clipTranslate.Y = 0;
        }

        private void ClampClipScroll()
        {
            if (_clipViewport == null || _clipPanel == null || _clipTranslate == null) return;
            double max = Math.Max(0, _clipPanel.ActualHeight - _clipViewport.ActualHeight);
            _clipOffset = Math.Max(0, Math.Min(max, _clipOffset));
            _clipTranslate.BeginAnimation(TranslateTransform.YProperty, null);
            _clipTranslate.Y = -_clipOffset;
        }

        private static string QueryForDisplay(string query)
        {
            if (query == null) return string.Empty;
            if (query.Length <= 34) return query;
            return query.Substring(0, 34) + "…";
        }

        private static string RowPreview(ClipModel clip)
        {
            if (clip.IsImage)
            {
                if (clip.Width <= 0 || clip.Height <= 0) return "Imagen";
                return "Imagen · " + clip.Width + " × " + clip.Height;
            }
            string raw = clip.Preview ?? string.Empty;
            string[] parts = raw.Split(new char[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            string text = string.Join(" ", parts);
            if (text.Length == 0) return "(texto vacío)";
            if (text.Length > 170) text = text.Substring(0, 170) + "…";
            return text;
        }

        private FrameworkElement BuildClipCard(ClipModel clip, double cardWidth, double cardHeight)
        {
            bool choose = _app.IsChooseMode;
            bool selected = choose && _app.IsSelected(clip.Id);
            ClipCard card = new ClipCard();
            card.Width = cardWidth;
            card.Height = cardHeight;
            card.Margin = new Thickness(0, 0, CardGap, CardGap);
            card.CornerRadius = new CornerRadius(StudioProvider.Radius("Card"));
            card.BorderThickness = new Thickness(1);
            card.ClipToBounds = true;
            card.Cursor = Cursors.Hand;
            card.Focusable = true;
            card.FocusVisualStyle = null;
            if (selected)
            {
                card.SetResourceReference(Border.BackgroundProperty, "SelectedBg");
                card.SetResourceReference(Border.BorderBrushProperty, "BorderSelected");
            }
            else
            {
                card.SetResourceReference(Border.BackgroundProperty, "CardBg");
                card.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
                card.MouseEnter += delegate
                {
                    card.SetResourceReference(Border.BackgroundProperty, "CardHoverBg");
                    card.SetResourceReference(Border.BorderBrushProperty, "BorderSelected");
                };
                card.MouseLeave += delegate
                {
                    card.SetResourceReference(Border.BackgroundProperty, "CardBg");
                    card.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
                };
            }

            string actionLabel = choose
                ? (selected ? "Quitar del orden de pegado" : "Añadir al orden de pegado")
                : "Pegar en la última aplicación";
            card.ToolTip = choose ? actionLabel : actionLabel + " · Ctrl+clic para copiar";
            AutomationProperties.SetName(card,
                (clip.IsImage ? "Imagen" : "Texto") + ": " +
                (clip.IsImage ? "captura" : clip.Preview) + ". " + actionLabel);

            Grid cardGrid = new Grid();
            cardGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(20) });
            cardGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            cardGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(20) });

            Grid top = new Grid();
            if (choose)
            {
                Border badge = new Border();
                badge.Width = 16;
                badge.Height = 16;
                badge.CornerRadius = new CornerRadius(8);
                badge.BorderThickness = new Thickness(1);
                badge.HorizontalAlignment = HorizontalAlignment.Left;
                badge.VerticalAlignment = VerticalAlignment.Center;
                badge.Margin = new Thickness(5, 0, 0, 0);
                TextBlock badgeText;
                if (selected)
                {
                    badge.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
                    badge.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
                    badgeText = UiKit.TextBlock((_app.SelectionOrder(clip.Id) + 1).ToString(), 8.5,
                        "AccentForeground", FontWeights.Bold, false);
                }
                else
                {
                    badge.SetResourceReference(Border.BackgroundProperty, "ControlBg");
                    badge.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
                    badgeText = UiKit.TextBlock("+", 10, "TextSecondary", FontWeights.SemiBold, false);
                }
                badgeText.HorizontalAlignment = HorizontalAlignment.Center;
                badgeText.VerticalAlignment = VerticalAlignment.Center;
                badge.Child = badgeText;
                top.Children.Add(badge);
            }

            Border deleteControl = null;
            if (!_app.IsPasting)
            {
                Border delete = new Border();
                delete.Width = 16;
                delete.Height = 16;
                delete.CornerRadius = new CornerRadius(8);
                delete.Background = DeleteNormal;
                delete.HorizontalAlignment = HorizontalAlignment.Right;
                delete.VerticalAlignment = VerticalAlignment.Center;
                delete.Margin = new Thickness(0, 0, 4, 0);
                delete.Cursor = Cursors.Hand;
                delete.ToolTip = "Eliminar fragmento";
                delete.Opacity = 0;
                TextBlock x = UiKit.TextBlock("×", 9, "OnStatusText", FontWeights.Bold, false);
                x.HorizontalAlignment = HorizontalAlignment.Center;
                x.VerticalAlignment = VerticalAlignment.Center;
                delete.Child = x;
                delete.MouseEnter += delegate { delete.Background = DeleteHover; };
                delete.MouseLeave += delegate { delete.Background = DeleteNormal; };
                delete.MouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs e)
                {
                    e.Handled = true;
                    _app.RemoveClip(clip.Id);
                };
                top.Children.Add(delete);
                deleteControl = delete;
            }
            Grid.SetRow(top, 0);
            cardGrid.Children.Add(top);

            if (clip.IsImage)
            {
                Border imageHost = new Border();
                imageHost.ClipToBounds = true;
                imageHost.Background = new SolidColorBrush(Color.FromArgb(28, 0, 0, 0));
                imageHost.Margin = new Thickness(5, 0, 5, 4);
                Image image = new Image();
                image.Source = clip.ImageSource;
                image.Stretch = Stretch.Uniform;
                image.Margin = new Thickness(1);
                RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
                imageHost.Child = image;
                Grid.SetRow(imageHost, 1);
                cardGrid.Children.Add(imageHost);
            }
            else
            {
                TextBlock preview = UiKit.TextBlock(RowPreview(clip), 10, "TextPrimary", FontWeights.Normal, true);
                preview.TextTrimming = TextTrimming.CharacterEllipsis;
                preview.LineHeight = 13;
                preview.Margin = new Thickness(6, 0, 6, 3);
                preview.MaxHeight = Math.Max(40, cardHeight - 44);
                preview.VerticalAlignment = VerticalAlignment.Top;
                Grid.SetRow(preview, 1);
                cardGrid.Children.Add(preview);
            }

            Border footer = new Border();
            footer.BorderThickness = new Thickness(0, 1, 0, 0);
            footer.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
            footer.Padding = new Thickness(5, 1, 5, 1);
            Grid footerGrid = new Grid();
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBlock time = UiKit.Text(FormatTime(clip.Timestamp), 8, "TextSecondary");
            time.VerticalAlignment = VerticalAlignment.Center;
            footerGrid.Children.Add(time);
            Border typeBadge = UiKit.Border(
                UiKit.TextBlock(clip.IsImage ? "IMG" : "TXT", 7, "AccentForeground", FontWeights.SemiBold, false),
                "AccentBrush", null, 6, new Thickness(4, 1, 4, 1)
            );
            typeBadge.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(typeBadge, 1);
            footerGrid.Children.Add(typeBadge);
            footer.Child = footerGrid;
            Grid.SetRow(footer, 2);
            cardGrid.Children.Add(footer);

            card.Child = cardGrid;
            card.InvokeAction = delegate
            {
                Task task = _app.ActivateClip(clip.Id);
            };
            card.MouseLeftButtonUp += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.Handled) return;
                if (!_app.IsChooseMode && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
                {
                    _app.CopyClipToClipboard(clip.Id);
                    return;
                }
                card.Invoke();
            };
            card.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key != Key.Enter && e.Key != Key.Space) return;
                e.Handled = true;
                card.Invoke();
            };
            if (deleteControl != null)
            {
                card.MouseEnter += delegate { deleteControl.Opacity = 1; };
                card.MouseLeave += delegate { if (!card.IsKeyboardFocusWithin) deleteControl.Opacity = 0; };
                card.GotKeyboardFocus += delegate { deleteControl.Opacity = 1; };
                card.LostKeyboardFocus += delegate { deleteControl.Opacity = 0; };
            }
            return card;
        }
        private static string FormatTime(long milliseconds)
        {
            try
            {
                DateTime local = DateTimeOffset.FromUnixTimeMilliseconds(milliseconds).ToLocalTime().DateTime;
                if (local.Date == DateTime.Today) return local.ToString("HH:mm");
                return local.ToString("dd/MM · HH:mm");
            }
            catch
            {
                return string.Empty;
            }
        }

        private void RefreshFooter()
        {
            bool visible = _app.IsExpanded;
            _footer.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            if (!visible)
            {
                _footer.Child = null;
                return;
            }

            List<ClipModel> visibleClips = _app.GetVisibleClips();
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBlock message = UiKit.Text(string.Empty, 10, "TextSecondary");
            message.VerticalAlignment = VerticalAlignment.Center;
            message.TextTrimming = TextTrimming.CharacterEllipsis;
            message.Margin = new Thickness(0, 0, 8, 0);
            grid.Children.Add(message);

            StackPanel buttons = new StackPanel();
            buttons.Orientation = Orientation.Horizontal;
            buttons.VerticalAlignment = VerticalAlignment.Center;
            int selectedCount = _app.SelectedIds.Count;
            if (_app.IsChooseMode)
            {
                message.Text = selectedCount == 0
                    ? "Marca los fragmentos en el orden en que quieres pegarlos."
                    : selectedCount + (selectedCount == 1 ? " fragmento elegido" : " fragmentos elegidos")
                        + " · el número indica el orden.";
                if (selectedCount > 0)
                {
                    Button clear = UiKit.GhostButton("Limpiar");
                    clear.Padding = new Thickness(8, 4, 8, 4);
                    clear.Margin = new Thickness(0, 0, 4, 0);
                    clear.Click += delegate { _app.ClearSelection(); };
                    buttons.Children.Add(clear);
                }
                Button cancel = UiKit.SecondaryButton("Cancelar");
                cancel.Padding = new Thickness(9, 4, 9, 4);
                cancel.Margin = new Thickness(0, 0, 5, 0);
                cancel.IsEnabled = !_app.IsPasting;
                cancel.Click += delegate { _app.SetChooseMode(false); };
                buttons.Children.Add(cancel);
                Button paste = UiKit.PrimaryButton(selectedCount > 0 ? "Pegar " + selectedCount + " →" : "Pegar →");
                paste.Padding = new Thickness(10, 4, 10, 4);
                paste.IsEnabled = selectedCount > 0 && !_app.IsPasting;
                paste.Click += delegate { _app.PasteSelected(); };
                buttons.Children.Add(paste);
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(_app.SearchText) && visibleClips.Count != _app.Clips.Count)
                {
                    message.Text = "Clic: pegar · " + visibleClips.Count + " de " + _app.Clips.Count;
                }
                else
                {
                    message.Text = "Clic: pegar · Ctrl+clic: copiar · " + _app.Clips.Count + " en el historial";
                }
                if (visibleClips.Count > 0 && !_app.IsPasting)
                {
                    Button choose = UiKit.FlatButton(
                        "Elegir varios", "TransparentBg", "CardHoverBg", "AccentBrush", "BorderSelected", 8
                    );
                    choose.Padding = new Thickness(9, 4, 9, 4);
                    choose.Click += delegate { _app.SetChooseMode(true); };
                    buttons.Children.Add(choose);
                }
            }
            Grid.SetColumn(buttons, 1);
            grid.Children.Add(buttons);
            _footer.Child = grid;
        }

        public void ShowToast(string message, string tone)
        {
            if (!_loaded)
            {
                _queuedToast = message;
                _queuedTone = tone;
                return;
            }
            _toastText.Text = message ?? string.Empty;
            if (tone == "success")
            {
                _toast.SetResourceReference(Border.BackgroundProperty, "SuccessBg");
                _toastText.SetResourceReference(TextBlock.ForegroundProperty, "OnStatusText");
            }
            else if (tone == "error")
            {
                _toast.SetResourceReference(Border.BackgroundProperty, "DangerBg");
                _toastText.SetResourceReference(TextBlock.ForegroundProperty, "OnStatusText");
            }
            else
            {
                _toast.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
                _toastText.SetResourceReference(TextBlock.ForegroundProperty, "AccentForeground");
            }
            _toast.Visibility = Visibility.Visible;
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        public void QueueToast(string message, string tone)
        {
            _queuedToast = message;
            _queuedTone = tone;
        }

        public void ShowConfirm(string title, string text, string confirmLabel, bool destructive, Action onConfirm)
        {
            _confirmAction = onConfirm;
            _confirmHost.Children.Clear();
            Border card = new Border();
            card.Width = 390;
            card.MaxWidth = 500;
            card.CornerRadius = new CornerRadius(14);
            card.BorderThickness = new Thickness(1);
            card.Padding = new Thickness(18, 16, 18, 14);
            card.HorizontalAlignment = HorizontalAlignment.Center;
            card.VerticalAlignment = VerticalAlignment.Center;
            card.SetResourceReference(Border.BackgroundProperty, "WindowBg");
            card.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
            card.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 24, ShadowDepth = 6, Opacity = 0.45, Color = Colors.Black
            };
            StackPanel body = new StackPanel();
            body.Children.Add(UiKit.Text(title, 13.5, "TextPrimary", true));
            TextBlock message = UiKit.Text(text, 11, "TextSecondary", false, true);
            message.Margin = new Thickness(0, 7, 0, 16);
            body.Children.Add(message);
            StackPanel actions = new StackPanel();
            actions.Orientation = Orientation.Horizontal;
            actions.HorizontalAlignment = HorizontalAlignment.Right;
            Button cancel = UiKit.SecondaryButton("Cancelar");
            cancel.Margin = new Thickness(0, 0, 6, 0);
            cancel.Click += delegate { HideConfirm(); };
            Button accept = destructive
                ? UiKit.FlatButton(confirmLabel, "DangerBg", "DangerHover", "DangerForeground", "DangerBg", 8)
                : UiKit.PrimaryButton(confirmLabel);
            accept.Click += delegate
            {
                Action action = _confirmAction;
                HideConfirm();
                if (action != null) action();
            };
            actions.Children.Add(cancel);
            actions.Children.Add(accept);
            body.Children.Add(actions);
            card.Child = body;
            _confirmHost.Children.Add(card);
            _confirmHost.Visibility = Visibility.Visible;
        }

        private void HideConfirm()
        {
            _confirmAction = null;
            _confirmHost.Visibility = Visibility.Collapsed;
            _confirmHost.Children.Clear();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Handled)
            {
                base.OnKeyDown(e);
                return;
            }
            if (e.Key == Key.Escape)
            {
                if (_confirmHost.Visibility == Visibility.Visible)
                {
                    HideConfirm();
                }
                else if (_app.IsSettingsOpen)
                {
                    _app.CloseSettings();
                }
                else if (_app.IsChooseMode)
                {
                    _app.SetChooseMode(false);
                }
                else if (IsVisible) _app.HideWindow();
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }
    }
}
