using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;

namespace PulseWin11
{
    public static class UiTheme
    {
        public static readonly SolidColorBrush BgWindow = BrushHex("#0B0F19");
        public static readonly SolidColorBrush BgSidebar = BrushHex("#0F1626");
        public static readonly SolidColorBrush BgCard = BrushHex("#141D32");
        public static readonly SolidColorBrush BgCardAlt = BrushHex("#19243D");
        public static readonly SolidColorBrush BgInput = BrushHex("#0D1322");
        public static readonly SolidColorBrush BorderSubtle = BrushHex("#243252");
        public static readonly SolidColorBrush BorderAccent = BrushHex("#38BDF8");

        public static readonly SolidColorBrush AccentPrimary = BrushHex("#2563EB");
        public static readonly SolidColorBrush AccentHover = BrushHex("#3B82F6");
        public static readonly SolidColorBrush AccentCyan = BrushHex("#38BDF8");
        public static readonly SolidColorBrush Emerald = BrushHex("#10B981");
        public static readonly SolidColorBrush EmeraldBg = BrushHex("#0D3327");
        public static readonly SolidColorBrush Amber = BrushHex("#F59E0B");
        public static readonly SolidColorBrush AmberBg = BrushHex("#3B280C");
        public static readonly SolidColorBrush Rose = BrushHex("#EF4444");
        public static readonly SolidColorBrush RoseBg = BrushHex("#3B1419");

        public static readonly SolidColorBrush TextPrimary = BrushHex("#F1F5F9");
        public static readonly SolidColorBrush TextSecondary = BrushHex("#CBD5E1");
        public static readonly SolidColorBrush TextMuted = BrushHex("#8B9BB4");

        public static SolidColorBrush BrushHex(string hex)
        {
            Color c = (Color)ColorConverter.ConvertFromString(hex);
            SolidColorBrush b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        public static Border MakeCard(Thickness padding, Thickness margin)
        {
            return new Border
            {
                Background = BgCard,
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = padding,
                Margin = margin
            };
        }

        public static TextBlock MakeTitle(string text, double size)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = size,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextPrimary,
                TextWrapping = TextWrapping.Wrap
            };
        }

        public static TextBlock MakeMuted(string text, double size)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = size,
                Foreground = TextMuted,
                TextWrapping = TextWrapping.Wrap
            };
        }

        public static Button MakeButton(string text, SolidColorBrush bg, SolidColorBrush fg, Thickness pad)
        {
            Button btn = new Button
            {
                Content = text,
                Foreground = fg,
                Background = bg,
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(1),
                Padding = pad,
                Margin = new Thickness(0, 0, 8, 0),
                Cursor = System.Windows.Input.Cursors.Hand,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                FontWeight = FontWeights.SemiBold,
                FontSize = 12.5
            };

            FrameworkElementFactory borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.Name = "Bd";
            borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            borderFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            borderFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));

            FrameworkElementFactory cpFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            cpFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
            cpFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(cpFactory);

            ControlTemplate tpl = new ControlTemplate(typeof(Button));
            tpl.VisualTree = borderFactory;

            Trigger hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hoverTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.88));
            tpl.Triggers.Add(hoverTrigger);

            Trigger disabledTrigger = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
            disabledTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.45));
            tpl.Triggers.Add(disabledTrigger);

            btn.Template = tpl;
            return btn;
        }

        public static Button MakePrimaryButton(string text)
        {
            Button b = MakeButton(text, AccentPrimary, Brushes.White, new Thickness(14, 7, 14, 7));
            b.BorderBrush = AccentHover;
            return b;
        }

        public static Button MakeSecondaryButton(string text)
        {
            return MakeButton(text, BgCardAlt, TextPrimary, new Thickness(12, 7, 12, 7));
        }

        public static Button MakeDangerButton(string text)
        {
            Button b = MakeButton(text, RoseBg, Rose, new Thickness(12, 7, 12, 7));
            b.BorderBrush = Rose;
            return b;
        }

        public static Border MakePillBadge(string text, SolidColorBrush bg, SolidColorBrush fg)
        {
            return new Border
            {
                Background = bg,
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(8, 3, 8, 3),
                Margin = new Thickness(4, 0, 4, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = text,
                    Foreground = fg,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold
                }
            };
        }

        public static TextBox MakeSearchBox(string placeholder)
        {
            TextBox tb = new TextBox
            {
                Width = 220,
                Height = 32,
                VerticalContentAlignment = VerticalAlignment.Center,
                Background = BgInput,
                Foreground = TextPrimary,
                CaretBrush = AccentCyan,
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(0, 0, 10, 0),
                FontSize = 12.5,
                ToolTip = placeholder
            };
            return tb;
        }

        public static CheckBox MakeCheckBox(string label, bool isChecked)
        {
            return new CheckBox
            {
                Content = new TextBlock
                {
                    Text = label,
                    Foreground = TextSecondary,
                    FontSize = 12.5,
                    Margin = new Thickness(4, -1, 12, 0)
                },
                IsChecked = isChecked,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = System.Windows.Input.Cursors.Hand
            };
        }

        public static DataGrid MakeModernGrid()
        {
            DataGrid dg = new DataGrid
            {
                AutoGenerateColumns = false,
                CanUserAddRows = false,
                CanUserDeleteRows = false,
                CanUserResizeRows = false,
                HeadersVisibility = DataGridHeadersVisibility.Column,
                GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
                HorizontalGridLinesBrush = BorderSubtle,
                Background = BgCard,
                RowBackground = BgCard,
                AlternatingRowBackground = BgCardAlt,
                Foreground = TextPrimary,
                BorderBrush = BorderSubtle,
                BorderThickness = new Thickness(1),
                RowHeight = 34,
                FontSize = 12.5,
                SelectionMode = DataGridSelectionMode.Single,
                SelectionUnit = DataGridSelectionUnit.FullRow,
                IsReadOnly = false
            };

            Style headerStyle = new Style(typeof(DataGridColumnHeader));
            headerStyle.Setters.Add(new Setter(Control.BackgroundProperty, BgInput));
            headerStyle.Setters.Add(new Setter(Control.ForegroundProperty, TextMuted));
            headerStyle.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.SemiBold));
            headerStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(10, 8, 10, 8)));
            headerStyle.Setters.Add(new Setter(Control.BorderBrushProperty, BorderSubtle));
            headerStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0, 0, 0, 1)));
            dg.ColumnHeaderStyle = headerStyle;

            Style cellStyle = new Style(typeof(DataGridCell));
            cellStyle.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(0)));
            cellStyle.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(8, 4, 8, 4)));
            cellStyle.Setters.Add(new Setter(Control.ForegroundProperty, TextPrimary));
            Trigger selTrig = new Trigger { Property = DataGridCell.IsSelectedProperty, Value = true };
            selTrig.Setters.Add(new Setter(Control.BackgroundProperty, BrushHex("#1E3A8A")));
            selTrig.Setters.Add(new Setter(Control.ForegroundProperty, Brushes.White));
            cellStyle.Triggers.Add(selTrig);
            dg.CellStyle = cellStyle;

            return dg;
        }

        public static void AddTextColumn(DataGrid dg, string header, string bindingPath, double width, bool star)
        {
            DataGridTextColumn col = new DataGridTextColumn
            {
                Header = header,
                Binding = new Binding(bindingPath),
                IsReadOnly = true,
                MinWidth = star ? Math.Max(160, width * 130) : Math.Max(55, width * 0.8),
                Width = star ? new DataGridLength(width, DataGridLengthUnitType.Star) : new DataGridLength(width)
            };
            dg.Columns.Add(col);
        }
    }

    public class SparklineControl : Border
    {
        private readonly Canvas _canvas;
        private readonly Polyline _line;
        private readonly Polygon _fill;
        private readonly SolidColorBrush _strokeBrush;

        public SparklineControl(SolidColorBrush strokeBrush, double height)
        {
            _strokeBrush = strokeBrush;
            Height = height;
            Background = UiTheme.BgInput;
            BorderBrush = UiTheme.BorderSubtle;
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(6);
            ClipToBounds = true;

            _canvas = new Canvas();
            _fill = new Polygon
            {
                Fill = new SolidColorBrush(Color.FromArgb(45, strokeBrush.Color.R, strokeBrush.Color.G, strokeBrush.Color.B))
            };
            _line = new Polyline
            {
                Stroke = _strokeBrush,
                StrokeThickness = 2.0,
                StrokeLineJoin = PenLineJoin.Round
            };
            _canvas.Children.Add(_fill);
            _canvas.Children.Add(_line);
            Child = _canvas;
        }

        public void RenderValues(List<double> values, double fixedMax)
        {
            double w = ActualWidth > 10 ? ActualWidth : 320;
            double h = ActualHeight > 10 ? ActualHeight : Height;
            if (values == null || values.Count < 2) return;

            double maxVal = fixedMax;
            if (maxVal <= 0)
            {
                maxVal = 10;
                for (int i = 0; i < values.Count; i++)
                {
                    if (values[i] > maxVal) maxVal = values[i];
                }
            }

            PointCollection linePts = new PointCollection(values.Count);
            PointCollection fillPts = new PointCollection(values.Count + 2);
            fillPts.Add(new Point(0, h));

            double stepX = w / (values.Count - 1);
            for (int i = 0; i < values.Count; i++)
            {
                double norm = values[i] / maxVal;
                if (norm < 0) norm = 0;
                if (norm > 1) norm = 1;
                double x = i * stepX;
                double y = h - (norm * (h - 6)) - 3;
                Point pt = new Point(x, y);
                linePts.Add(pt);
                fillPts.Add(pt);
            }
            fillPts.Add(new Point(w, h));

            _line.Points = linePts;
            _fill.Points = fillPts;
        }
    }
}
