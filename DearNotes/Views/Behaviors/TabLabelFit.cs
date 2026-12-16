using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DearNotes.Services;

namespace DearNotes.Views.Behaviors
{
    /// <summary>
    /// Encaixa o rótulo vertical da aba de uma carta do Desk na parte visível
    /// dela: diminui a fonte até o texto caber e, se nem o tamanho mínimo
    /// couber, corta o texto com um esmaecimento na ponta.
    /// </summary>
    public static class TabLabelFit
    {
        // Comprimento do esmaecimento no fim de um rótulo cortado.
        private const double TrimFadeLength = 14;

        public static readonly DependencyProperty TextProperty =
            DependencyProperty.RegisterAttached(
                "Text",
                typeof(string),
                typeof(TabLabelFit),
                new PropertyMetadata(null, OnFitInputChanged));

        public static readonly DependencyProperty MaxFontSizeProperty =
            DependencyProperty.RegisterAttached(
                "MaxFontSize",
                typeof(double),
                typeof(TabLabelFit),
                new PropertyMetadata(0d, OnFitInputChanged));

        public static readonly DependencyProperty MinFontSizeProperty =
            DependencyProperty.RegisterAttached(
                "MinFontSize",
                typeof(double),
                typeof(TabLabelFit),
                new PropertyMetadata(0d, OnFitInputChanged));

        /// <summary>
        /// Comprimento visível da aba, definido na carta pelo
        /// <see cref="DeskLayoutService"/> e herdado pelo rótulo.
        /// </summary>
        public static readonly DependencyProperty AvailableLengthProperty =
            DependencyProperty.RegisterAttached(
                "AvailableLength",
                typeof(double),
                typeof(TabLabelFit),
                new FrameworkPropertyMetadata(
                    double.NaN,
                    FrameworkPropertyMetadataOptions.Inherits,
                    OnFitInputChanged));

        public static string? GetText(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);

            return (string?)element.GetValue(TextProperty);
        }

        public static void SetText(DependencyObject element, string? value)
        {
            ArgumentNullException.ThrowIfNull(element);

            element.SetValue(TextProperty, value);
        }

        public static double GetMaxFontSize(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);

            return (double)element.GetValue(MaxFontSizeProperty);
        }

        public static void SetMaxFontSize(DependencyObject element, double value)
        {
            ArgumentNullException.ThrowIfNull(element);

            element.SetValue(MaxFontSizeProperty, value);
        }

        public static double GetMinFontSize(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);

            return (double)element.GetValue(MinFontSizeProperty);
        }

        public static void SetMinFontSize(DependencyObject element, double value)
        {
            ArgumentNullException.ThrowIfNull(element);

            element.SetValue(MinFontSizeProperty, value);
        }

        public static double GetAvailableLength(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);

            return (double)element.GetValue(AvailableLengthProperty);
        }

        public static void SetAvailableLength(DependencyObject element, double value)
        {
            ArgumentNullException.ThrowIfNull(element);

            element.SetValue(AvailableLengthProperty, value);
        }

        private static void OnFitInputChanged(
            DependencyObject element,
            DependencyPropertyChangedEventArgs e)
        {
            // O comprimento é herdado por todos os elementos da carta; só o
            // rótulo da aba tem o texto definido.
            if (element is TextBlock label && GetText(label) is string text)
            {
                Fit(label, text);
            }
        }

        private static void Fit(TextBlock label, string text)
        {
            double availableLength = GetAvailableLength(label);
            double maxFontSize = GetMaxFontSize(label);
            double minFontSize = GetMinFontSize(label);

            label.Text = text;

            if (double.IsNaN(availableLength) || maxFontSize <= 0 || minFontSize <= 0)
            {
                return;
            }

            label.Width = availableLength;
            label.Margin = new Thickness(0, DeskGeometry.TabLabelEndPadding, 0, 0);

            label.FontSize = DeskGeometry.ComputeTabLabelFontSize(
                fontSize => MeasureTextLength(label, text, fontSize),
                availableLength,
                maxFontSize,
                minFontSize,
                DeskGeometry.TabLabelFontSizeStep);

            bool isTrimmed = MeasureTextLength(label, text, label.FontSize) > availableLength;

            ApplyTrim(label, isTrimmed, availableLength);
        }

        private static double MeasureTextLength(TextBlock label, string text, double fontSize)
        {
            var typeface = new Typeface(
                label.FontFamily,
                label.FontStyle,
                label.FontWeight,
                label.FontStretch);

            var formattedText = new FormattedText(
                text,
                CultureInfo.CurrentUICulture,
                label.FlowDirection,
                typeface,
                fontSize,
                Brushes.Black,
                VisualTreeHelper.GetDpi(label).PixelsPerDip);

            return formattedText.WidthIncludingTrailingWhitespace;
        }

        private static void ApplyTrim(TextBlock label, bool isTrimmed, double availableLength)
        {
            // Rótulo inteiro fica junto da ponta superior da aba; cortado, ele
            // começa na ponta inferior, para que o início do título apareça.
            label.TextAlignment = isTrimmed ? TextAlignment.Left : TextAlignment.Right;
            label.OpacityMask = isTrimmed ? CreateTrimFade(availableLength) : null;
        }

        private static LinearGradientBrush CreateTrimFade(double availableLength)
        {
            double fadeStart = availableLength > TrimFadeLength
                ? (availableLength - TrimFadeLength) / availableLength
                : 0;

            // O gradiente segue o eixo do texto, antes da rotação da aba: o
            // fim do texto, à direita, fica no alto da aba.
            var fade = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0.5),
                EndPoint = new Point(1, 0.5)
            };
            fade.GradientStops.Add(new GradientStop(Colors.Black, fadeStart));
            fade.GradientStops.Add(new GradientStop(Colors.Transparent, 1));
            fade.Freeze();

            return fade;
        }
    }
}
