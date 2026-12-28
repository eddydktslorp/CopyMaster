using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace CopyMaster
{
    public sealed class SettingsView : UserControl
    {
        private readonly AppController _app;
        private readonly Dictionary<string, Button> _themeButtons = new Dictionary<string, Button>();
        private readonly Dictionary<string, Button> _backgroundButtons = new Dictionary<string, Button>();
        private readonly List<KeyValuePair<Border, string>> _accentSwatches = new List<KeyValuePair<Border, string>>();
        private readonly Button[] _tabs = new Button[3];
        private readonly ScrollViewer[] _pages = new ScrollViewer[3];
        private readonly TextBlock[] _tabLabels = new TextBlock[3];
        private TextBlock _opacityLabel;
        private Slider _opacitySlider;
        private TextBlock _accentHex;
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
            card.CornerRadius = new CornerRadius(16);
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
            string[] labels = new string[] { "Apariencia", "Atajos", "Comportamiento" };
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
            TextBlock author = UiKit.Text("CopyMaster 1.0.0 · por eddydktslorp", 9, "TextSecondary", true);
            author.Margin = new Thickness(10, 0, 0, 0);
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
            Button custom = UiKit.SecondaryButton("Elegir…");
            custom.Padding = new Thickness(8, 4, 8, 4);
            custom.Click += delegate
            {
                ChangeAccentWithDialog();
            };
            accentRow.Children.Add(custom);
            accent.Children.Add(accentRow);
            root.Children.Add(accent);

            return root;
        }

        private void ChangeAccentWithDialog()
        {
            Color current = ThemeManager.ParseColor(_app.Settings.AccentColor, Colors.Indigo);
            using (WinForms.ColorDialog dialog = new WinForms.ColorDialog())
            {
                dialog.FullOpen = true;
                dialog.Color = Drawing.Color.FromArgb(255, current.R, current.G, current.B);
                if (dialog.ShowDialog() == WinForms.DialogResult.OK)
                {
                    string hex = string.Format(CultureInfo.InvariantCulture, "#{0:x2}{1:x2}{2:x2}",
                        dialog.Color.R, dialog.Color.G, dialog.Color.B);
                    _app.SetSetting("accentColor", hex);
                }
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
