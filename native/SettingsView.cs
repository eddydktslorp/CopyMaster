using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Drawing = System.Drawing;
using Microsoft.Win32;
using WinForms = System.Windows.Forms;

namespace CopyMaster
{
    public sealed class SettingsView : UserControl
    {
        private readonly AppController _app;
        private readonly Dictionary<string, Button> _themeButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, Button> _backgroundButtons = new Dictionary<string, Button>();
        private readonly List<KeyValuePair<Border, string>> _accentSwatches = new List<KeyValuePair<Border, string>>();
        private readonly Button[] _tabs = new Button[4];
        private readonly ScrollViewer[] _pages = new ScrollViewer[4];
        private readonly TextBlock[] _tabLabels = new TextBlock[4];
        private TextBlock _opacityLabel;
        private Slider _opacitySlider;
        private TextBlock _accentHex;
        private ColorWheel _colorWheel;
        private TextBox _accentHexInput;
        private TextBlock _accentError;
        private WrapPanel _customAccentPanel;
        private SwitchToggle _spacingToggle;
        private SwitchToggle _newlineToggle;
        private SwitchToggle _searchToggle;
        private SwitchToggle _autostartToggle;
        private TextBlock _separatorTitle;
        private TextBlock _separatorPreview;
        private TextBlock _historyCount;
        private Border _shortcutBox;
        private TextBlock _shortcutDisplay;
        private TextBlock _shortcutHint;
        private Button _recordButton;
        private StackPanel _recordingButtons;
        private Button _saveShortcutButton;
        private bool _recording;
        private string _capturedShortcut;
        private bool _updating;
        private int _activeTab;
        private TextBlock _updateStatus;
        private TextBlock _updateNotes;
        private Button _checkUpdatesButton;
        private Button _downloadUpdateButton;
        private Button _installUpdateButton;
        private ProgressBar _updateProgress;
        private UpdateManifest _availableUpdate;
        private string _downloadedUpdatePath;
        private bool _updateBusy;

        private static readonly string[] ThemeIds = new string[] { "dark", "light", "midnight", "rose" };
        private static readonly string[] ThemeLabels = new string[] { "Oscuro", "Claro", "Medianoche", "Rosa" };
        private static readonly string[] BackgroundIds = new string[] { "frosted", "hud", "solid" };
        private static readonly string[] BackgroundLabels = new string[] { "Vidrio esmerilado", "HUD oscuro", "Sólido" };
        private static readonly string[] AccentPresets = new string[] { "#6366f1", "#ec4899", "#10b981", "#f59e0b", "#3b82f6" };

        public SettingsView(AppController app)
        {
            _app = app;
            Focusable = true;
            IsTabStop = false;
            Content = BuildRoot();
            RefreshFromModel();
            ShowTab(0);
        }

        private Border BuildRoot()
        {
            Border card = new Border();
            card.MaxWidth = 570;
            card.HorizontalAlignment = HorizontalAlignment.Center;
            card.VerticalAlignment = VerticalAlignment.Center;
            card.CornerRadius = new CornerRadius(StudioProvider.Radius("Panel"));
            card.BorderThickness = new Thickness(1);
            card.SetResourceReference(Border.BackgroundProperty, "WindowBg");
            card.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
            card.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 26, ShadowDepth = 8, Opacity = 0.42, Color = Colors.Black
            };

            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Border header = BuildHeader();
            grid.Children.Add(header);

            StackPanel tabs = new StackPanel();
            tabs.Orientation = Orientation.Horizontal;
            tabs.Margin = new Thickness(20, 12, 20, 0);
            string[] labels = new string[] { "Apariencia", "Atajos", "Comportamiento", "Sistema" };
            for (int i = 0; i < labels.Length; i++)
            {
                int tabIndex = i;
                Button tab = UiKit.StaticButton(labels[i], 8);
                tab.Padding = new Thickness(12, 6, 12, 6);
                tab.Margin = new Thickness(0, 0, 6, 0);
                tab.Click += delegate { ShowTab(tabIndex); };
                _tabs[i] = tab;
                tabs.Children.Add(tab);
            }
            Grid.SetRow(tabs, 1);
            grid.Children.Add(tabs);

            Grid pages = new Grid();
            pages.Margin = new Thickness(20, 12, 20, 8);
            _pages[0] = WrapPage(BuildAppearance());
            _pages[1] = WrapPage(BuildShortcuts());
            _pages[2] = WrapPage(BuildBehavior());
            _pages[3] = WrapPage(BuildSystem());
            for (int i = 0; i < _pages.Length; i++) pages.Children.Add(_pages[i]);
            Grid.SetRow(pages, 2);
            grid.Children.Add(pages);

            Border footer = new Border();
            footer.BorderThickness = new Thickness(0, 1, 0, 0);
            footer.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
            footer.Padding = new Thickness(20, 9, 20, 9);
            Grid footerGrid = new Grid();
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBlock note = UiKit.Text("El historial y los ajustes se guardan solo en este equipo.", 9, "TextSecondary");
            TextBlock author = new TextBlock();
            author.FontFamily = UiKit.UiFont;
            author.FontSize = StudioProvider.FontSize("Caption");
            author.VerticalAlignment = VerticalAlignment.Center;
            author.SetResourceReference(TextBlock.ForegroundProperty, "Studio.Color.TextMuted");
            author.Margin = new Thickness(10, 0, 0, 0);
            Hyperlink authorLink = new Hyperlink(new Run("CopyMaster " + AppInfo.Version + " · por " + AppInfo.Author));
            authorLink.SetResourceReference(TextElement.ForegroundProperty, "Studio.Color.Accent");
            authorLink.TextDecorations = TextDecorations.Underline;
            authorLink.ToolTip = AppInfo.AuthorUrl;
            AutomationProperties.SetName(authorLink, "Por " + AppInfo.Author + " — abrir perfil de GitHub");
            authorLink.Click += delegate { OpenUrl(AppInfo.AuthorUrl); };
            author.Inlines.Add(authorLink);
            Grid.SetColumn(author, 1);
            footerGrid.Children.Add(note);
            footerGrid.Children.Add(author);
            footer.Child = footerGrid;
            Grid.SetRow(footer, 3);
            grid.Children.Add(footer);

            card.Child = grid;
            return card;
        }

        private Border BuildHeader()
        {
            Border header = new Border();
            header.BorderThickness = new Thickness(0, 0, 0, 1);
            header.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
            header.Padding = new Thickness(20, 15, 16, 12);
            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel left = new StackPanel();
            left.Children.Add(UiKit.Text("Ajustes de CopyMaster", 14, "TextPrimary", true));
            TextBlock subtitle = UiKit.Text(
                "Personaliza la barra y decide cómo se pegan tus fragmentos.", 10, "TextSecondary"
            );
            subtitle.Margin = new Thickness(0, 3, 0, 0);
            left.Children.Add(subtitle);
            grid.Children.Add(left);
            Button close = UiKit.GhostButton("✕");
            close.Padding = new Thickness(7, 4, 7, 4);
            close.FontSize = 13;
            close.VerticalAlignment = VerticalAlignment.Top;
            close.ToolTip = "Cerrar ajustes";
            AutomationProperties.SetName(close, "Cerrar ajustes");
            close.Click += delegate { EndRecording(); _app.CloseSettings(); };
            Grid.SetColumn(close, 1);
            grid.Children.Add(close);
            header.Child = grid;
            return header;
        }

        private static ScrollViewer WrapPage(UIElement content)
        {
            ScrollViewer scroll = new ScrollViewer();
            scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            scroll.Padding = new Thickness(0, 2, 4, 2);
            scroll.Content = content;
            return scroll;
        }

        private static StackPanel CreateSection(string title)
        {
            StackPanel root = new StackPanel();
            root.Margin = new Thickness(0, 0, 0, 17);
            TextBlock heading = UiKit.Text(title.ToUpperInvariant(), 10, "TextSecondary", true);
            heading.Margin = new Thickness(0, 0, 0, 7);
            root.Children.Add(heading);
            return root;
        }

        private StackPanel BuildAppearance()
        {
            StackPanel root = new StackPanel();

            StackPanel themes = CreateSection("Tema");
            UniformGrid themeGrid = new UniformGrid();
            themeGrid.Columns = 2;
            for (int i = 0; i < ThemeIds.Length; i++)
            {
                string id = ThemeIds[i];
                Button button = UiKit.StaticButton(ThemeLabels[i], 10);
                button.Margin = new Thickness(0, 0, 5, 5);
                button.HorizontalAlignment = HorizontalAlignment.Stretch;
                button.Click += delegate { _app.SetSetting("theme", id); };
                themeGrid.Children.Add(button);
                _themeButtons[id] = button;
            }
            themes.Children.Add(themeGrid);
            root.Children.Add(themes);

            StackPanel backgrounds = CreateSection("Estilo de fondo");
            UniformGrid backgroundGrid = new UniformGrid();
            backgroundGrid.Columns = 3;
            for (int i = 0; i < BackgroundIds.Length; i++)
            {
                string id = BackgroundIds[i];
                Button button = UiKit.StaticButton(BackgroundLabels[i], 9);
                button.Margin = new Thickness(0, 0, 5, 0);
                button.Padding = new Thickness(6, 7, 6, 7);
                button.Click += delegate { _app.SetSetting("backgroundStyle", id); };
                backgroundGrid.Children.Add(button);
                _backgroundButtons[id] = button;
            }
            backgrounds.Children.Add(backgroundGrid);
            root.Children.Add(backgrounds);

            StackPanel opacity = CreateSection("Opacidad de la ventana");
            _opacityLabel = UiKit.Text("98%", 10, "TextSecondary");
            opacity.Children.Add(_opacityLabel);
            _opacitySlider = new Slider();
            _opacitySlider.Minimum = 84;
            _opacitySlider.Maximum = 100;
            _opacitySlider.Value = 98;
            _opacitySlider.SmallChange = 1;
            _opacitySlider.LargeChange = 4;
            _opacitySlider.IsSnapToTickEnabled = true;
            _opacitySlider.TickFrequency = 1;
            _opacitySlider.Margin = new Thickness(0, 2, 0, 4);
            _opacitySlider.SetResourceReference(Control.ForegroundProperty, "AccentBrush");
            AutomationProperties.SetName(_opacitySlider, "Opacidad de la ventana");
            _opacitySlider.ValueChanged += delegate(object sender, RoutedPropertyChangedEventArgs<double> e)
            {
                int value = (int)Math.Round(e.NewValue);
                if (_opacityLabel != null) _opacityLabel.Text = "Opacidad de la ventana — " + value + "%";
                if (!_updating) _app.SetSetting("transparency", value / 100.0);
            };
            opacity.Children.Add(_opacitySlider);
            TextBlock opacityDescription = UiKit.Text(
                "Un valor alto mantiene el texto nítido; uno menor deja ver el escritorio.",
                10, "TextSecondary", false, true
            );
            opacity.Children.Add(opacityDescription);
            root.Children.Add(opacity);

            StackPanel accent = CreateSection("Color de acento");
            StackPanel accentRow = new StackPanel();
            accentRow.Orientation = Orientation.Horizontal;
            _accentHex = UiKit.Text("#6366f1", 10, "TextSecondary");
            _accentHex.FontFamily = new FontFamily("Consolas, Segoe UI");
            _accentHex.VerticalAlignment = VerticalAlignment.Center;
            _accentHex.Margin = new Thickness(0, 0, 12, 0);
            accentRow.Children.Add(_accentHex);
            foreach (string color in AccentPresets)
            {
                string fixedColor = color;
                Border swatch = new Border();
                swatch.Width = 24;
                swatch.Height = 24;
                swatch.CornerRadius = new CornerRadius(12);
                swatch.BorderThickness = new Thickness(2);
                swatch.Cursor = Cursors.Hand;
                swatch.Background = new SolidColorBrush(ThemeManager.ParseColor(color, Colors.Indigo));
                swatch.Margin = new Thickness(0, 0, 8, 0);
                swatch.ToolTip = color;
                swatch.MouseLeftButtonUp += delegate { _app.SetSetting("accentColor", fixedColor); };
                _accentSwatches.Add(new KeyValuePair<Border, string>(swatch, color));
                accentRow.Children.Add(swatch);
            }
            accent.Children.Add(accentRow);
            StackPanel picker = new StackPanel();
            picker.Margin = new Thickness(0, 10, 0, 0);
            Grid pickerGrid = new Grid();
            pickerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            pickerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _colorWheel = new ColorWheel();
            _colorWheel.Margin = new Thickness(0, 0, 14, 0);
            _colorWheel.ColorChanged += delegate(Color picked)
            {
                if (_updating) return;
                string hex = ThemeManager.ToHex(picked);
                _accentHexInput.Text = hex;
                _accentHex.Text = hex;
                _app.SetSetting("accentColor", hex);
            };
            pickerGrid.Children.Add(_colorWheel);
            StackPanel pickerControls = new StackPanel();
            pickerControls.Children.Add(UiKit.Text("Color personalizado", 11, "TextPrimary"));
            _accentHexInput = new TextBox();
            _accentHexInput.Text = "#6366f1";
            _accentHexInput.Width = 120;
            _accentHexInput.MaxLength = 7;
            _accentHexInput.Padding = new Thickness(6, 3, 6, 3);
            _accentHexInput.Margin = new Thickness(0, 5, 0, 0);
            _accentHexInput.HorizontalAlignment = HorizontalAlignment.Left;
            _accentHexInput.SetResourceReference(Control.BackgroundProperty, "CardBg");
            _accentHexInput.SetResourceReference(Control.ForegroundProperty, "TextPrimary");
            _accentHexInput.SetResourceReference(Control.BorderBrushProperty, "BorderBrushSoft");
            AutomationProperties.SetName(_accentHexInput, "Código hexadecimal del color de acento");
            _accentHexInput.TextChanged += delegate { if (_accentError != null) _accentError.Text = string.Empty; };
            pickerControls.Children.Add(_accentHexInput);
            TextBlock hexHelp = UiKit.Text("Editable con formato #RRGGBB.", 9, "TextSecondary");
            hexHelp.Margin = new Thickness(0, 3, 0, 0);
            pickerControls.Children.Add(hexHelp);
            _accentError = UiKit.Text(string.Empty, 9, "DangerText", false, true);
            _accentError.Margin = new Thickness(0, 2, 0, 0);
            pickerControls.Children.Add(_accentError);
            StackPanel pickerButtons = new StackPanel();
            pickerButtons.Orientation = Orientation.Horizontal;
            pickerButtons.Margin = new Thickness(0, 6, 0, 0);
            Button applyHex = UiKit.PrimaryButton("Aplicar");
            applyHex.Padding = new Thickness(8, 4, 8, 4);
            applyHex.Click += delegate { ApplyAccentHex(); };
            pickerButtons.Children.Add(applyHex);
            Button addPalette = UiKit.SecondaryButton("Añadir a paleta");
            addPalette.Padding = new Thickness(8, 4, 8, 4);
            addPalette.Margin = new Thickness(5, 0, 0, 0);
            addPalette.Click += delegate { AddCustomAccentColor(); };
            pickerButtons.Children.Add(addPalette);
            pickerControls.Children.Add(pickerButtons);
            TextBlock customPaletteLabel = UiKit.Text("Paleta personalizada persistente", 9, "TextSecondary");
            customPaletteLabel.Margin = new Thickness(0, 10, 0, 4);
            pickerControls.Children.Add(customPaletteLabel);
            _customAccentPanel = new WrapPanel();
            pickerControls.Children.Add(_customAccentPanel);
            Grid.SetColumn(pickerControls, 1);
            pickerGrid.Children.Add(pickerControls);
            picker.Children.Add(pickerGrid);
            accent.Children.Add(picker);
            root.Children.Add(accent);

            return root;
        }

        private string TryApplyAccentHex()
        {
            string value = (_accentHexInput.Text ?? string.Empty).Trim();
            if (!System.Text.RegularExpressions.Regex.IsMatch(value, "^#[0-9a-fA-F]{6}$"))
            {
                _accentError.Text = "Código no válido. Usa #RRGGBB, por ejemplo #6366f1.";
                return null;
            }
            string hex = value.ToLowerInvariant();
            _accentError.Text = string.Empty;
            _app.SetSetting("accentColor", hex);
            _colorWheel.SetColor(ThemeManager.ParseColor(hex, Colors.Indigo));
            return hex;
        }

        private void ApplyAccentHex()
        {
            TryApplyAccentHex();
        }

        private void AddCustomAccentColor()
        {
            string hex = TryApplyAccentHex();
            if (hex == null) return;
            _app.AddCustomAccentColor(hex);
            RenderCustomAccentSwatches();
            _accentError.Text = string.Empty;
        }

        private void RenderCustomAccentSwatches()
        {
            if (_customAccentPanel == null) return;
            _customAccentPanel.Children.Clear();
            List<string> colors = _app.Settings.CustomAccentColors ?? new List<string>();
            if (colors.Count == 0)
            {
                TextBlock empty = UiKit.Text("Aún no hay colores guardados.", 9, "TextSecondary");
                _customAccentPanel.Children.Add(empty);
                return;
            }
            foreach (string color in colors)
            {
                string fixedColor = color;
                Border swatch = new Border();
                swatch.Width = 22;
                swatch.Height = 22;
                swatch.CornerRadius = new CornerRadius(11);
                swatch.BorderThickness = new Thickness(1);
                swatch.BorderBrush = Brushes.White;
                swatch.Background = new SolidColorBrush(ThemeManager.ParseColor(fixedColor, Colors.Indigo));
                swatch.Margin = new Thickness(0, 0, 6, 4);
                swatch.Cursor = Cursors.Hand;
                swatch.ToolTip = fixedColor;
                AutomationProperties.SetName(swatch, "Aplicar color de acento " + fixedColor);
                swatch.MouseLeftButtonUp += delegate { _app.SetSetting("accentColor", fixedColor); };
                _customAccentPanel.Children.Add(swatch);
            }
        }

        private StackPanel BuildShortcuts()
        {
            StackPanel root = new StackPanel();
            TextBlock intro = UiKit.Text(
                "Configura las teclas que abren el overlay desde cualquier aplicación. El atajo se guarda y vuelve a registrarse al iniciar CopyMaster.",
                11, "TextSecondary", false, true
            );
            intro.Margin = new Thickness(0, 0, 0, 18);
            root.Children.Add(intro);

            StackPanel section = CreateSection("Abrir / cerrar overlay");
            _shortcutBox = new Border();
            _shortcutBox.CornerRadius = new CornerRadius(11);
            _shortcutBox.BorderThickness = new Thickness(1);
            _shortcutBox.SetResourceReference(Border.BackgroundProperty, "CardBg");
            _shortcutBox.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
            _shortcutBox.Padding = new Thickness(12, 9, 12, 9);
            Grid row = new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel labels = new StackPanel();
            _shortcutDisplay = UiKit.Text("Alt + V", 12, "TextPrimary", true);
            _shortcutDisplay.FontFamily = new FontFamily("Consolas, Segoe UI");
            _shortcutHint = UiKit.Text("Activo · se vuelve a registrar al iniciar", 9, "TextSecondary");
            _shortcutHint.Margin = new Thickness(0, 2, 0, 0);
            labels.Children.Add(_shortcutDisplay);
            labels.Children.Add(_shortcutHint);
            row.Children.Add(labels);

            StackPanel actions = new StackPanel();
            actions.Orientation = Orientation.Horizontal;
            actions.VerticalAlignment = VerticalAlignment.Center;
            _recordButton = UiKit.FlatButton(
                "Cambiar", "TransparentBg", "CardHoverBg", "AccentBrush", "AccentBrush", 8
            );
            _recordButton.Click += delegate { BeginRecording(); };
            actions.Children.Add(_recordButton);

            _recordingButtons = new StackPanel();
            _recordingButtons.Orientation = Orientation.Horizontal;
            _recordingButtons.Visibility = Visibility.Collapsed;
            _saveShortcutButton = UiKit.PrimaryButton("Guardar");
            _saveShortcutButton.Padding = new Thickness(9, 4, 9, 4);
            _saveShortcutButton.IsEnabled = false;
            _saveShortcutButton.Click += delegate { SaveShortcut(); };
            Button cancel = UiKit.SecondaryButton("Cancelar");
            cancel.Padding = new Thickness(9, 4, 9, 4);
            cancel.Margin = new Thickness(5, 0, 0, 0);
            cancel.Click += delegate { EndRecording(); };
            _recordingButtons.Children.Add(_saveShortcutButton);
            _recordingButtons.Children.Add(cancel);
            actions.Children.Add(_recordingButtons);
            Grid.SetColumn(actions, 1);
            row.Children.Add(actions);
            _shortcutBox.Child = row;
            section.Children.Add(_shortcutBox);
            TextBlock help = UiKit.Text(
                "Al cambiar: pulsa un modificador (Ctrl, Alt, Shift o Super) y luego una tecla. Esc cancela la grabación. Si otra aplicación ya usa la combinación, se conservará el atajo anterior.",
                10, "TextSecondary", false, true
            );
            help.Margin = new Thickness(0, 7, 0, 0);
            section.Children.Add(help);
            root.Children.Add(section);
            return root;
        }

        private StackPanel BuildBehavior()
        {
            StackPanel root = new StackPanel();
            Border info = new Border();
            info.CornerRadius = new CornerRadius(11);
            info.BorderThickness = new Thickness(1);
            info.SetResourceReference(Border.BackgroundProperty, "CardBg");
            info.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
            info.Padding = new Thickness(12);
            info.Margin = new Thickness(0, 0, 0, 17);
            StackPanel infoBody = new StackPanel();
            infoBody.Children.Add(UiKit.Text("Pegado en secuencia", 11, "TextPrimary", true));
            TextBlock infoText = UiKit.Text(
                "En Editar → Elegir varios… marca los fragmentos en el orden deseado y pulsa Pegar. CopyMaster enfoca la última aplicación externa que usaste y escribe cada fragmento con Ctrl+V. Para mejores resultados, haz clic en el campo de destino y abre el overlay con el atajo global.",
                10, "TextSecondary", false, true
            );
            infoText.Margin = new Thickness(0, 5, 0, 0);
            infoBody.Children.Add(infoText);
            info.Child = infoBody;
            root.Children.Add(info);

            StackPanel separator = CreateSection("Separación entre fragmentos");
            separator.Children.Add(CreateToggleRow(
                "Agregar un espacio", "Se inserta entre un fragmento y el siguiente.",
                out _spacingToggle, delegate(bool value) { _app.SetSetting("pasteSpacing", value); }
            ));
            _newlineToggle = null;
            separator.Children.Add(CreateToggleRow(
                "Agregar un salto de línea", "Puede combinarse con el espacio.",
                out _newlineToggle, delegate(bool value) { _app.SetSetting("pasteNewline", value); }
            ));
            Border preview = new Border();
            preview.CornerRadius = new CornerRadius(8);
            preview.BorderThickness = new Thickness(1);
            preview.SetResourceReference(Border.BackgroundProperty, "CardBg");
            preview.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
            preview.Padding = new Thickness(10, 7, 10, 7);
            preview.Margin = new Thickness(0, 6, 0, 0);
            StackPanel previewBody = new StackPanel();
            _separatorTitle = UiKit.Text("RESULTADO · SIN SEPARACIÓN ADICIONAL", 9, "TextSecondary", true);
            _separatorPreview = UiKit.Text("Fragmento 1Fragmento 2", 10, "TextPrimary", false, true);
            _separatorPreview.Margin = new Thickness(0, 3, 0, 3);
            TextBlock note = UiKit.Text("Siempre se añade al menos un salto de línea entre fragmentos; nunca después del último.", 9, "TextSecondary");
            previewBody.Children.Add(_separatorTitle);
            previewBody.Children.Add(_separatorPreview);
            previewBody.Children.Add(note);
            preview.Child = previewBody;
            separator.Children.Add(preview);
            root.Children.Add(separator);

            StackPanel search = CreateSection("Búsqueda");
            search.Children.Add(CreateToggleRow(
                "Mostrar buscador en la barra", "Filtra los textos del historial mientras escribes.",
                out _searchToggle, delegate(bool value) { _app.SetSetting("searchEnabled", value); }
            ));
            root.Children.Add(search);

            StackPanel system = CreateSection("Sistema");
            system.Children.Add(CreateToggleRow(
                "Iniciar CopyMaster con Windows", "Crea una entrada de inicio para tu usuario; se abrirá oculto en la bandeja.",
                out _autostartToggle, delegate(bool value) { if (!_app.SetAutostart(value)) RefreshFromModel(); }
            ));
            root.Children.Add(system);

            StackPanel data = CreateSection("Datos locales");
            Border dataBox = new Border();
            dataBox.CornerRadius = new CornerRadius(11);
            dataBox.BorderThickness = new Thickness(1);
            dataBox.SetResourceReference(Border.BackgroundProperty, "CardBg");
            dataBox.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
            dataBox.Padding = new Thickness(12, 9, 12, 9);
            Grid dataGrid = new Grid();
            dataGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            dataGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel dataLabels = new StackPanel();
            _historyCount = UiKit.Text("0 fragmentos guardados", 11, "TextPrimary");
            dataLabels.Children.Add(_historyCount);
            TextBlock privacy = UiKit.Text("Nada se envía a servidores externos.", 9, "TextSecondary");
            privacy.Margin = new Thickness(0, 2, 0, 0);
            dataLabels.Children.Add(privacy);
            dataGrid.Children.Add(dataLabels);
            Button clear = UiKit.FlatButton(
                "Borrar historial", "TransparentBg", "CardHoverBg", "DangerText", "BorderBrushSoft", 8
            );
            clear.Click += delegate { _app.RequestClearHistory(); };
            Grid.SetColumn(clear, 1);
            dataGrid.Children.Add(clear);
            dataBox.Child = dataGrid;
            data.Children.Add(dataBox);
            root.Children.Add(data);
            return root;
        }

        private static Border StudioCard()
        {
            Border card = new Border();
            card.CornerRadius = new CornerRadius(StudioProvider.Radius("Card"));
            card.BorderThickness = new Thickness(1);
            card.Padding = new Thickness(12);
            card.SetResourceReference(Border.BackgroundProperty, "Studio.Color.Surface");
            card.SetResourceReference(Border.BorderBrushProperty, "Studio.Color.Border");
            return card;
        }

        private static TextBlock StudioText(string text, string scale = "Body", bool bold = false,
            bool wrap = true, string tone = "Studio.Color.Text")
        {
            TextBlock block = UiKit.TextBlock(text, StudioProvider.FontSize(scale), tone,
                bold ? FontWeights.SemiBold : FontWeights.Normal, wrap);
            return block;
        }

        private static void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch { }
        }

        private static void AddAuthorLink(TextBlock parent, string prefix)
        {
            if (!string.IsNullOrEmpty(prefix)) parent.Inlines.Add(new Run(prefix));
            Hyperlink link = new Hyperlink(new Run(AppInfo.Author));
            link.SetResourceReference(TextElement.ForegroundProperty, "Studio.Color.Accent");
            link.ToolTip = AppInfo.AuthorUrl;
            AutomationProperties.SetName(link, "Abrir perfil de " + AppInfo.Author);
            link.Click += delegate { OpenUrl(AppInfo.AuthorUrl); };
            parent.Inlines.Add(link);
        }

        private StackPanel BuildSystem()
        {
            StackPanel root = new StackPanel();

            StackPanel updates = CreateSection("Actualizaciones");
            Border updateCard = StudioCard();
            StackPanel updateBody = new StackPanel();
            TextBlock current = StudioText("Versión instalada: " + AppInfo.Version + " · Windows x64", "Body", true);
            updateBody.Children.Add(current);
            _updateStatus = StudioText("Comprueba si hay una versión más reciente en GitHub.", "Body", false, true, "Studio.Color.TextMuted");
            _updateStatus.Margin = new Thickness(0, 4, 0, 0);
            updateBody.Children.Add(_updateStatus);
            _updateNotes = StudioText(string.Empty, "Caption", false, true, "Studio.Color.TextMuted");
            _updateNotes.Margin = new Thickness(0, 4, 0, 0);
            updateBody.Children.Add(_updateNotes);
            StackPanel updateButtons = new StackPanel();
            updateButtons.Orientation = Orientation.Horizontal;
            updateButtons.Margin = new Thickness(0, 8, 0, 0);
            _checkUpdatesButton = UiKit.FlatButton("Buscar actualizaciones", "TransparentBg", "CardHoverBg",
                "Studio.Color.Accent", "Studio.Color.Border", 8);
            _checkUpdatesButton.Padding = new Thickness(9, 4, 9, 4);
            AutomationProperties.SetName(_checkUpdatesButton, "Buscar actualizaciones");
            _checkUpdatesButton.Click += async delegate { await CheckUpdatesAsync(); };
            updateButtons.Children.Add(_checkUpdatesButton);
            _downloadUpdateButton = UiKit.SecondaryButton("Descargar actualización");
            _downloadUpdateButton.Padding = new Thickness(9, 4, 9, 4);
            _downloadUpdateButton.Margin = new Thickness(5, 0, 0, 0);
            _downloadUpdateButton.IsEnabled = false;
            _downloadUpdateButton.Click += async delegate { await DownloadUpdateAsync(); };
            updateButtons.Children.Add(_downloadUpdateButton);
            _installUpdateButton = UiKit.PrimaryButton("Instalar y reiniciar");
            _installUpdateButton.Padding = new Thickness(9, 4, 9, 4);
            _installUpdateButton.Margin = new Thickness(5, 0, 0, 0);
            _installUpdateButton.IsEnabled = false;
            _installUpdateButton.Click += delegate { InstallUpdate(); };
            updateButtons.Children.Add(_installUpdateButton);
            updateBody.Children.Add(updateButtons);
            _updateProgress = new ProgressBar();
            _updateProgress.Minimum = 0;
            _updateProgress.Maximum = 100;
            _updateProgress.Height = 6;
            _updateProgress.Margin = new Thickness(0, 8, 0, 0);
            _updateProgress.Visibility = Visibility.Collapsed;
            _updateProgress.SetResourceReference(ProgressBar.ForegroundProperty, "Studio.Color.Accent");
            updateBody.Children.Add(_updateProgress);
            TextBlock updateNote = StudioText(
                "Solo se consulta GitHub cuando pulsas el botón. La descarga, la verificación SHA-256 y la instalación son acciones explícitas; no hay telemetría.",
                "Caption", false, true, "Studio.Color.TextMuted");
            updateNote.Margin = new Thickness(0, 7, 0, 0);
            updateBody.Children.Add(updateNote);
            updateCard.Child = updateBody;
            updates.Children.Add(updateCard);
            root.Children.Add(updates);

            StackPanel support = CreateSection("Apoyo");
            Border supportCard = StudioCard();
            Grid supportGrid = new Grid();
            supportGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            supportGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel supportText = new StackPanel();
            supportText.Children.Add(StudioText("CopyMaster es gratuito y no comercial.", "Body", true));
            TextBlock supportDescription = StudioText(
                "Si el proyecto te resulta útil puedes apoyar su desarrollo con Ko-fi o el QR de Yape. El enlace abre tu navegador; el QR se puede guardar como PNG.",
                "Caption", false, true, "Studio.Color.TextMuted");
            supportDescription.Margin = new Thickness(0, 4, 12, 0);
            supportText.Children.Add(supportDescription);
            StackPanel supportButtons = new StackPanel();
            supportButtons.Orientation = Orientation.Horizontal;
            supportButtons.Margin = new Thickness(0, 8, 0, 0);
            Button kofi = UiKit.PrimaryButton("Abrir Ko-fi");
            kofi.Padding = new Thickness(9, 4, 9, 4);
            AutomationProperties.SetName(kofi, "Abrir Ko-fi de " + AppInfo.Author);
            kofi.Click += delegate { OpenUrl(AppInfo.KoFiUrl); };
            supportButtons.Children.Add(kofi);
            Button saveQr = UiKit.SecondaryButton("Descargar QR");
            saveQr.Padding = new Thickness(9, 4, 9, 4);
            saveQr.Margin = new Thickness(5, 0, 0, 0);
            AutomationProperties.SetName(saveQr, "Descargar QR de apoyo como PNG");
            saveQr.Click += delegate { SaveSupportQr(); };
            supportButtons.Children.Add(saveQr);
            supportText.Children.Add(supportButtons);
            supportGrid.Children.Add(supportText);
            byte[] qrBytes = AppInfo.ReadQrPng();
            if (qrBytes.Length > 0)
            {
                BitmapImage qr = new BitmapImage();
                using (MemoryStream stream = new MemoryStream(qrBytes))
                {
                    qr.BeginInit();
                    qr.CacheOption = BitmapCacheOption.OnLoad;
                    qr.StreamSource = stream;
                    qr.EndInit();
                }
                qr.Freeze();
                Border qrFrame = new Border();
                qrFrame.CornerRadius = new CornerRadius(StudioProvider.Radius("Control"));
                qrFrame.BorderThickness = new Thickness(1);
                qrFrame.Padding = new Thickness(4);
                qrFrame.Background = Brushes.White;
                qrFrame.SetResourceReference(Border.BorderBrushProperty, "Studio.Color.Border");
                Image qrImage = new Image();
                qrImage.Source = qr;
                qrImage.Width = 104;
                qrImage.Height = 104;
                qrImage.Stretch = Stretch.Uniform;
                AutomationProperties.SetName(qrImage, "QR de apoyo de eddydktslorp (Yape)");
                qrFrame.Child = qrImage;
                Grid.SetColumn(qrFrame, 1);
                supportGrid.Children.Add(qrFrame);
            }
            supportCard.Child = supportGrid;
            support.Children.Add(supportCard);
            root.Children.Add(support);

            StackPanel backup = CreateSection("Respaldo local");
            Border backupCard = StudioCard();
            StackPanel backupBody = new StackPanel();
            TextBlock backupInfo = StudioText(
                "Exporta o restaura tu historial en un archivo .cmbackup.json. El respaldo no incluye preferencias ni se envía a ninguna nube.",
                "Caption", false, true, "Studio.Color.TextMuted");
            backupBody.Children.Add(backupInfo);
            StackPanel backupButtons = new StackPanel();
            backupButtons.Orientation = Orientation.Horizontal;
            backupButtons.Margin = new Thickness(0, 8, 0, 0);
            Button exportBackup = UiKit.SecondaryButton("Exportar respaldo");
            exportBackup.Padding = new Thickness(9, 4, 9, 4);
            exportBackup.Click += delegate { ExportBackup(); };
            backupButtons.Children.Add(exportBackup);
            Button importBackup = UiKit.SecondaryButton("Importar respaldo");
            importBackup.Padding = new Thickness(9, 4, 9, 4);
            importBackup.Margin = new Thickness(5, 0, 0, 0);
            importBackup.Click += delegate { ImportBackup(); };
            backupButtons.Children.Add(importBackup);
            backupBody.Children.Add(backupButtons);
            backupCard.Child = backupBody;
            backup.Children.Add(backupCard);
            root.Children.Add(backup);

            StackPanel design = CreateSection("Diseño y autoría");
            Border designCard = StudioCard();
            StackPanel designBody = new StackPanel();
            designBody.Children.Add(StudioText("Sistema Studio 1.0 · interfaz WPF nativa", "Body", true));
            TextBlock designDescription = StudioText(
                "StudioProvider aplica los tokens Studio.Color.*, Studio.Spacing.*, Studio.Radius.* y Studio.Typography.* a los controles reales de CopyMaster.",
                "Caption", false, true, "Studio.Color.TextMuted");
            designDescription.Margin = new Thickness(0, 4, 0, 0);
            designBody.Children.Add(designDescription);
            TextBlock byline = new TextBlock();
            byline.FontFamily = UiKit.UiFont;
            byline.FontSize = StudioProvider.FontSize("Body");
            byline.Margin = new Thickness(0, 8, 0, 0);
            byline.SetResourceReference(TextBlock.ForegroundProperty, "Studio.Color.Text");
            AddAuthorLink(byline, "Autoría: ");
            byline.Inlines.Add(new Run(" · "));
            Hyperlink repo = new Hyperlink(new Run("Repositorio"));
            repo.SetResourceReference(TextElement.ForegroundProperty, "Studio.Color.Accent");
            repo.Click += delegate { OpenUrl(AppInfo.RepositoryUrl); };
            byline.Inlines.Add(repo);
            designBody.Children.Add(byline);
            designCard.Child = designBody;
            design.Children.Add(designCard);
            root.Children.Add(design);
            return root;
        }

        private async Task CheckUpdatesAsync()
        {
            if (_updateBusy) return;
            _updateBusy = true;
            _checkUpdatesButton.IsEnabled = false;
            _downloadUpdateButton.IsEnabled = false;
            _installUpdateButton.IsEnabled = false;
            _availableUpdate = null;
            _downloadedUpdatePath = null;
            _updateNotes.Text = string.Empty;
            _updateStatus.Text = "Buscando actualizaciones en GitHub…";
            try
            {
                UpdateManifest manifest = await Updater.FetchAsync(CancellationToken.None);
                if (Updater.IsNewerVersion(manifest.Version, AppInfo.Version))
                {
                    _availableUpdate = manifest;
                    _updateStatus.Text = "Nueva versión disponible: " + manifest.Version;
                    _updateNotes.Text = string.IsNullOrWhiteSpace(manifest.Notes) ? string.Empty : manifest.Notes;
                    _downloadUpdateButton.IsEnabled = true;
                    _installUpdateButton.Content = Updater.IsInstalled ? "Instalar actualización" : "Instalar y reiniciar";
                }
                else
                {
                    _updateStatus.Text = "Tienes la última versión publicada (" + AppInfo.Version + ").";
                }
            }
            catch (Exception ex)
            {
                _updateStatus.Text = "No se pudo consultar la actualización: " + ex.Message;
            }
            finally
            {
                _updateBusy = false;
                _checkUpdatesButton.IsEnabled = true;
            }
        }

        private async Task DownloadUpdateAsync()
        {
            if (_updateBusy || _availableUpdate == null) return;
            UpdateAsset asset = Updater.SelectAsset(_availableUpdate);
            if (asset == null) return;
            _updateBusy = true;
            _downloadUpdateButton.IsEnabled = false;
            _installUpdateButton.IsEnabled = false;
            _updateProgress.Value = 0;
            _updateProgress.Visibility = Visibility.Visible;
            _updateStatus.Text = "Descargando " + asset.Name + "…";
            try
            {
                string destination = Updater.DownloadDestination(asset, Updater.IsInstalled);
                Progress<int> progress = new Progress<int>(delegate(int percent)
                {
                    _updateProgress.Value = percent;
                    _updateStatus.Text = "Descargando " + asset.Name + " · " + percent + "%";
                });
                _downloadedUpdatePath = await Updater.DownloadAsync(asset, destination, progress, CancellationToken.None);
                _updateStatus.Text = "Descarga completada y verificada con SHA-256.";
                _installUpdateButton.IsEnabled = true;
            }
            catch (Exception ex)
            {
                _updateStatus.Text = "No se pudo descargar la actualización: " + ex.Message;
                _downloadUpdateButton.IsEnabled = true;
            }
            finally
            {
                _updateBusy = false;
                _updateProgress.Visibility = Visibility.Collapsed;
            }
        }

        private void InstallUpdate()
        {
            if (_availableUpdate == null || string.IsNullOrEmpty(_downloadedUpdatePath)) return;
            UpdateAsset asset = Updater.SelectAsset(_availableUpdate);
            if (!Updater.ValidateDownload(_downloadedUpdatePath, asset))
            {
                _updateStatus.Text = "El archivo descargado ya no coincide con el SHA-256 publicado. Descárgalo de nuevo.";
                _installUpdateButton.IsEnabled = false;
                _downloadUpdateButton.IsEnabled = true;
                return;
            }
            try
            {
                Updater.InstallDownloaded(_downloadedUpdatePath, _availableUpdate);
                _updateStatus.Text = Updater.IsInstalled
                    ? "Instalando la actualización. CopyMaster se cerrará y se abrirá de nuevo al terminar."
                    : "Iniciando la nueva versión portable. CopyMaster se cerrará.";
                Application.Current.Shutdown();
            }
            catch (Exception ex)
            {
                _updateStatus.Text = "No se pudo iniciar la instalación: " + ex.Message;
            }
        }

        private void SaveSupportQr()
        {
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Title = "Guardar QR de apoyo";
            dialog.FileName = "apoyo_qr.png";
            dialog.DefaultExt = ".png";
            dialog.Filter = "Imagen PNG|*.png";
            if (dialog.ShowDialog() == true)
            {
                string error;
                if (!AppInfo.SaveQrPng(dialog.FileName, out error))
                    _updateStatus.Text = "No se pudo guardar el QR: " + error;
            }
        }

        private void ExportBackup()
        {
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Title = "Exportar respaldo de CopyMaster";
            dialog.FileName = "copymaster-respaldo-" + DateTime.Now.ToString("yyyy-MM-dd") + ".cmbackup.json";
            dialog.DefaultExt = ".cmbackup.json";
            dialog.Filter = "Respaldo de CopyMaster|*.cmbackup.json|Archivo JSON|*.json";
            if (dialog.ShowDialog() == true) _app.ExportBackup(dialog.FileName);
        }

        private void ImportBackup()
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "Importar respaldo de CopyMaster";
            dialog.Filter = "Respaldo de CopyMaster|*.cmbackup.json|Archivo JSON|*.json";
            if (dialog.ShowDialog() == true)
            {
                if (_app.ImportBackup(dialog.FileName)) RefreshFromModel();
            }
        }

        private FrameworkElement CreateToggleRow(string title, string description,
            out SwitchToggle toggle, Action<bool> changed)
        {
            Grid row = new Grid();
            row.Margin = new Thickness(0, 0, 0, 8);
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel labels = new StackPanel();
            labels.Children.Add(UiKit.Text(title, 11, "TextPrimary"));
            TextBlock desc = UiKit.Text(description, 10, "TextSecondary", false, true);
            desc.Margin = new Thickness(0, 2, 8, 0);
            labels.Children.Add(desc);
            row.Children.Add(labels);
            SwitchToggle local = new SwitchToggle();
            AutomationProperties.SetName(local, title);
            local.VerticalAlignment = VerticalAlignment.Center;
            local.Margin = new Thickness(8, 0, 0, 0);
            local.Checked += delegate { if (!_updating) changed(true); };
            local.Unchecked += delegate { if (!_updating) changed(false); };
            Grid.SetColumn(local, 1);
            row.Children.Add(local);
            toggle = local;
            return row;
        }

        private void ShowTab(int index)
        {
            _activeTab = index;
            for (int i = 0; i < _pages.Length; i++)
            {
                _pages[i].Visibility = i == index ? Visibility.Visible : Visibility.Collapsed;
                UiKit.SetOptionState(_tabs[i], i == index);
            }
        }

        public void RefreshFromModel()
        {
            _updating = true;
            try
            {
                SettingsModel s = _app.Settings;
                foreach (KeyValuePair<string, Button> pair in _themeButtons)
                    UiKit.SetOptionState(pair.Value, pair.Key == s.Theme);
                foreach (KeyValuePair<string, Button> pair in _backgroundButtons)
                    UiKit.SetOptionState(pair.Value, pair.Key == s.BackgroundStyle);

                int opacity = (int)Math.Round(s.Transparency * 100);
                if (Math.Abs(_opacitySlider.Value - opacity) > 0.01) _opacitySlider.Value = opacity;
                _opacityLabel.Text = "Opacidad de la ventana — " + opacity + "%";
                _accentHex.Text = s.AccentColor;
                if (_colorWheel != null) _colorWheel.SetColor(ThemeManager.ParseColor(s.AccentColor, Colors.Indigo));
                if (_accentHexInput != null) _accentHexInput.Text = s.AccentColor;
                RenderCustomAccentSwatches();
                foreach (KeyValuePair<Border, string> swatch in _accentSwatches)
                {
                    bool selected = string.Equals(swatch.Value, s.AccentColor, StringComparison.OrdinalIgnoreCase);
                    swatch.Key.BorderBrush = selected
                        ? (Brush)Application.Current.FindResource("TextPrimary")
                        : Brushes.Transparent;
                }

                _spacingToggle.IsChecked = s.PasteSpacing;
                _newlineToggle.IsChecked = s.PasteNewline;
                _searchToggle.IsChecked = s.SearchEnabled;
                _autostartToggle.IsChecked = _app.IsAutoStartInstalled;

                bool useNewline = s.PasteNewline || !s.PasteSpacing;
                string separator = (s.PasteSpacing ? " " : string.Empty) + (useNewline ? "\n" : string.Empty);
                _separatorPreview.Text = "Fragmento 1" + separator + "Fragmento 2";
                string description;
                if (s.PasteSpacing && s.PasteNewline) description = "espacio y salto de línea";
                else if (s.PasteSpacing) description = "un espacio";
                else if (s.PasteNewline) description = "un salto de línea";
                else description = "un salto de línea automático";
                _separatorTitle.Text = "RESULTADO · " + description.ToUpperInvariant();
                _historyCount.Text = _app.Clips.Count + (_app.Clips.Count == 1 ? " fragmento guardado" : " fragmentos guardados");

                if (!_recording)
                {
                    _shortcutDisplay.Text = HotkeySpec.FormatDisplay(s.ShortcutToggle);
                    _shortcutHint.Text = "Activo · se vuelve a registrar al iniciar";
                    _shortcutHint.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
                    _recordButton.Visibility = Visibility.Visible;
                    _recordingButtons.Visibility = Visibility.Collapsed;
                }
            }
            finally
            {
                _updating = false;
            }
            ShowTab(_activeTab);
        }

        public void RefreshTheme()
        {
            RefreshFromModel();
        }

        private void BeginRecording()
        {
            _recording = true;
            _capturedShortcut = null;
            _shortcutDisplay.Text = "Pulsa una combinación…";
            _shortcutHint.Text = "Ctrl, Alt, Shift o Super + una tecla · Esc cancela";
            _shortcutHint.SetResourceReference(TextBlock.ForegroundProperty, "TextSecondary");
            _recordButton.Visibility = Visibility.Collapsed;
            _recordingButtons.Visibility = Visibility.Visible;
            _saveShortcutButton.IsEnabled = false;
            _shortcutBox.SetResourceReference(Border.BorderBrushProperty, "BorderSelected");
            _shortcutBox.SetResourceReference(Border.BackgroundProperty, "SelectedBg");
            Focus();
            Keyboard.Focus(this);
        }

        private void SaveShortcut()
        {
            if (string.IsNullOrEmpty(_capturedShortcut)) return;
            if (_app.TrySetShortcut(_capturedShortcut))
            {
                _recording = false;
                _shortcutBox.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
                _shortcutBox.SetResourceReference(Border.BackgroundProperty, "CardBg");
                _app.Notify("Atajo actualizado y guardado.", "success");
                RefreshFromModel();
            }
        }

        private void EndRecording()
        {
            _recording = false;
            _capturedShortcut = null;
            _shortcutBox.SetResourceReference(Border.BorderBrushProperty, "BorderBrushSoft");
            _shortcutBox.SetResourceReference(Border.BackgroundProperty, "CardBg");
            RefreshFromModel();
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (!_recording)
            {
                base.OnPreviewKeyDown(e);
                return;
            }
            e.Handled = true;
            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.Escape && Keyboard.Modifiers == ModifierKeys.None)
            {
                EndRecording();
                return;
            }
            if (HotkeySpec.IsModifierKey(key))
            {
                _shortcutDisplay.Text = HotkeySpec.ModifiersPreview(Keyboard.Modifiers);
                return;
            }
            if (Keyboard.Modifiers == ModifierKeys.None)
            {
                _capturedShortcut = null;
                _shortcutDisplay.Text = "Añade Ctrl, Alt, Shift o Super";
                _saveShortcutButton.IsEnabled = false;
                return;
            }
            bool modifierOnly;
            HotkeySpec spec = HotkeySpec.FromKeyEvent(e, out modifierOnly);
            if (spec == null)
            {
                _capturedShortcut = null;
                _shortcutDisplay.Text = "Esa tecla no se puede usar. Prueba con una letra, un número o una tecla de función.";
                _saveShortcutButton.IsEnabled = false;
                return;
            }
            _capturedShortcut = spec.Canonical;
            _shortcutDisplay.Text = HotkeySpec.FormatDisplay(spec.Canonical);
            _shortcutHint.Text = "Pulsa Guardar para aplicar el nuevo atajo";
            _saveShortcutButton.IsEnabled = true;
        }
    }
}
