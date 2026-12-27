using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace CopyMaster
{
    public static class UiKit
    {
        public static readonly FontFamily UiFont =
            new FontFamily("Segoe UI Variable Display, Segoe UI, Arial");

        public static T WithResource<T>(this T element, DependencyProperty property, string resourceKey)
            where T : FrameworkElement
        {
            element.SetResourceReference(property, resourceKey);
            return element;
        }

        public static TextBlock TextBlock(string text, double fontSize, string foregroundKey,
            FontWeight weight, bool wrap)
        {
            TextBlock block = new TextBlock();
            block.Text = text ?? string.Empty;
            block.FontFamily = UiFont;
            block.FontSize = fontSize;
            block.FontWeight = weight;
            block.TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap;
            block.SetResourceReference(System.Windows.Controls.TextBlock.ForegroundProperty, foregroundKey);
            return block;
        }

        public static TextBlock Text(string text, double fontSize = 11, string foregroundKey = "TextPrimary",
            bool bold = false, bool wrap = false)
        {
            return TextBlock(text, fontSize, foregroundKey, bold ? FontWeights.SemiBold : FontWeights.Normal, wrap);
        }

        public static Button FlatButton(string text, string normalKey, string hoverKey,
            string foregroundKey, string borderKey, double cornerRadius)
        {
            Button button = new Button();
            button.Content = text;
            button.FontFamily = UiFont;
            button.FontSize = 11;
            button.Padding = new Thickness(10, 5, 10, 5);
            button.HorizontalContentAlignment = HorizontalAlignment.Center;
            button.VerticalContentAlignment = VerticalAlignment.Center;
            button.BorderThickness = new Thickness(1);
            button.Cursor = Cursors.Hand;
            button.Focusable = true;
            button.Template = CreateButtonTemplate(cornerRadius);
            button.SetResourceReference(Control.BackgroundProperty, normalKey);
            button.SetResourceReference(Control.ForegroundProperty, foregroundKey);
            button.SetResourceReference(Control.BorderBrushProperty, borderKey);
            button.MouseEnter += delegate { button.SetResourceReference(Control.BackgroundProperty, hoverKey); };
            button.MouseLeave += delegate { button.SetResourceReference(Control.BackgroundProperty, normalKey); };
            return button;
        }

        public static Button PrimaryButton(string text)
        {
            return FlatButton(text, "AccentBrush", "AccentHoverBrush", "AccentForeground", "AccentBrush", 8);
        }

        public static Button SecondaryButton(string text)
        {
            return FlatButton(text, "CardBg", "CardHoverBg", "TextPrimary", "BorderBrushSoft", 8);
        }

        public static Button GhostButton(string text, string foregroundKey = "TextSecondary")
        {
            return FlatButton(text, "TransparentBg", "CardHoverBg", foregroundKey, "TransparentBg", 8);
        }

        public static Button StaticButton(string text, double cornerRadius)
        {
            Button button = new Button();
            button.Content = text;
            button.FontFamily = UiFont;
            button.FontSize = 11;
            button.Padding = new Thickness(10, 6, 10, 6);
            button.HorizontalContentAlignment = HorizontalAlignment.Center;
            button.VerticalContentAlignment = VerticalAlignment.Center;
            button.BorderThickness = new Thickness(1);
            button.Cursor = Cursors.Hand;
            button.Focusable = true;
            button.Template = CreateButtonTemplate(cornerRadius);
            return button;
        }

        public static void SetOptionState(Button button, bool selected)
        {
            button.SetResourceReference(Control.BackgroundProperty, selected ? "SelectedBg" : "CardBg");
            button.SetResourceReference(Control.BorderBrushProperty, selected ? "BorderSelected" : "BorderBrushSoft");
            button.SetResourceReference(Control.ForegroundProperty, selected ? "TextPrimary" : "TextSecondary");
            button.FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal;
        }

        private static ControlTemplate CreateButtonTemplate(double cornerRadius)
        {
            ControlTemplate template = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(System.Windows.Controls.Border));
            border.Name = "border";
            border.SetValue(System.Windows.Controls.Border.CornerRadiusProperty, new CornerRadius(cornerRadius));
            border.SetValue(System.Windows.Controls.Border.SnapsToDevicePixelsProperty, true);
            border.SetValue(System.Windows.Controls.Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(System.Windows.Controls.Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            border.SetValue(System.Windows.Controls.Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));

            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(
                ContentPresenter.HorizontalAlignmentProperty,
                new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty)
            );
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            presenter.SetValue(ContentPresenter.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
            presenter.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
            presenter.SetValue(ContentPresenter.ContentTemplateProperty, new TemplateBindingExtension(ContentControl.ContentTemplateProperty));
            border.AppendChild(presenter);
            template.VisualTree = border;
            Trigger disabled = new Trigger();
            disabled.Property = UIElement.IsEnabledProperty;
            disabled.Value = false;
            disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.38));
            template.Triggers.Add(disabled);
            return template;
        }

        public static System.Windows.Controls.Border Border(UIElement child, string backgroundKey, string borderKey,
            double cornerRadius, Thickness padding)
        {
            System.Windows.Controls.Border border = new System.Windows.Controls.Border();
            border.CornerRadius = new CornerRadius(cornerRadius);
            border.Padding = padding;
            border.Child = child;
            if (backgroundKey != null) border.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, backgroundKey);
            if (borderKey != null) border.SetResourceReference(System.Windows.Controls.Border.BorderBrushProperty, borderKey);
            border.BorderThickness = borderKey == null ? new Thickness(0) : new Thickness(1);
            return border;
        }

        public static System.Windows.Controls.Border CircleButton(string glyph, string backgroundKey, string foregroundKey,
            string hoverKey, Action onClick, string tooltip)
        {
            System.Windows.Controls.Border circle = new System.Windows.Controls.Border();
            circle.Width = 18;
            circle.Height = 18;
            circle.CornerRadius = new CornerRadius(9);
            circle.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, backgroundKey);
            circle.Cursor = Cursors.Hand;
            circle.ToolTip = tooltip;
            circle.Child = TextBlock(glyph, 11, foregroundKey, FontWeights.Bold, false);
            System.Windows.Controls.TextBlock label = (System.Windows.Controls.TextBlock)circle.Child;
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Center;
            circle.MouseEnter += delegate { circle.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, hoverKey); };
            circle.MouseLeave += delegate { circle.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty, backgroundKey); };
            circle.MouseLeftButtonUp += delegate { onClick(); };
            return circle;
        }

        public static void BindResource(FrameworkElement element, DependencyProperty property, string key)
        {
            element.SetResourceReference(property, key);
        }
    }

    public sealed class SwitchToggle : ToggleButton
    {
        private readonly Border _track;
        private readonly Ellipse _thumb;

        public SwitchToggle()
        {
            Width = 38;
            Height = 21;
            Cursor = Cursors.Hand;
            Focusable = true;
            Background = Brushes.Transparent;
            BorderThickness = new Thickness(0);
            Content = BuildTrack();
            _track = (Border)((Grid)Content).Children[0];
            _thumb = (Ellipse)((Grid)Content).Children[1];

            ControlTemplate template = new ControlTemplate(typeof(ToggleButton));
            FrameworkElementFactory presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(ContentControl.ContentProperty));
            template.VisualTree = presenter;
            Template = template;

            Checked += delegate { UpdateVisual(); };
            Unchecked += delegate { UpdateVisual(); };
            UpdateVisual();
        }

        private static Grid BuildTrack()
        {
            Grid grid = new Grid();
            grid.Width = 38;
            grid.Height = 21;
            Border track = new Border();
            track.Width = 38;
            track.Height = 21;
            track.CornerRadius = new CornerRadius(11);
            Grid.SetZIndex(track, 0);
            grid.Children.Add(track);
            Ellipse thumb = new Ellipse();
            thumb.Width = 17;
            thumb.Height = 17;
            thumb.Fill = Brushes.White;
            thumb.HorizontalAlignment = HorizontalAlignment.Left;
            thumb.VerticalAlignment = VerticalAlignment.Center;
            thumb.Margin = new Thickness(2, 0, 0, 0);
            Grid.SetZIndex(thumb, 1);
            grid.Children.Add(thumb);
            return grid;
        }

        private void UpdateVisual()
        {
            bool on = IsChecked == true;
            _track.SetResourceReference(Border.BackgroundProperty, on ? "AccentBrush" : "CardHoverBg");
            _thumb.HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            _thumb.Margin = on ? new Thickness(0, 0, 2, 0) : new Thickness(2, 0, 0, 0);
        }
    }
}
