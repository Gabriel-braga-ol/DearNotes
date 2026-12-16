using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace DearNotes.Views.Behaviors
{
    /// <summary>
    /// Esmaece a base de um campo de texto enquanto houver texto escondido
    /// abaixo da área visível, para que a última linha não pareça cortada.
    /// A altura do esmaecimento vem do tema; zero desliga o efeito.
    /// </summary>
    public static class OverflowFade
    {
        // Diferenças menores que um pixel vêm do arredondamento do layout e
        // não significam texto escondido.
        private const double HiddenTextTolerance = 1;

        private static readonly ScrollChangedEventHandler scrollChangedHandler = OnScrollChanged;

        public static readonly DependencyProperty HeightProperty =
            DependencyProperty.RegisterAttached(
                "Height",
                typeof(double),
                typeof(OverflowFade),
                new PropertyMetadata(0d, OnHeightChanged));

        public static double GetHeight(DependencyObject element)
        {
            ArgumentNullException.ThrowIfNull(element);

            return (double)element.GetValue(HeightProperty);
        }

        public static void SetHeight(DependencyObject element, double value)
        {
            ArgumentNullException.ThrowIfNull(element);

            element.SetValue(HeightProperty, value);
        }

        private static void OnHeightChanged(
            DependencyObject element,
            DependencyPropertyChangedEventArgs e)
        {
            if (element is not TextBoxBase textBox)
            {
                return;
            }

            textBox.RemoveHandler(ScrollViewer.ScrollChangedEvent, scrollChangedHandler);
            textBox.OpacityMask = null;

            if ((double)e.NewValue > 0)
            {
                textBox.AddHandler(ScrollViewer.ScrollChangedEvent, scrollChangedHandler);
            }
        }

        private static void OnScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (sender is not TextBoxBase textBox)
            {
                return;
            }

            textBox.OpacityMask = HasHiddenTextBelow(e)
                ? CreateMask(textBox.ActualHeight, GetHeight(textBox))
                : null;
        }

        private static bool HasHiddenTextBelow(ScrollChangedEventArgs e)
        {
            double hiddenBelow = e.ExtentHeight - e.VerticalOffset - e.ViewportHeight;

            return hiddenBelow > HiddenTextTolerance;
        }

        private static LinearGradientBrush CreateMask(double areaHeight, double fadeHeight)
        {
            double fadeStart = areaHeight > fadeHeight
                ? (areaHeight - fadeHeight) / areaHeight
                : 0;

            var mask = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(0, 1)
            };
            mask.GradientStops.Add(new GradientStop(Colors.Black, fadeStart));
            mask.GradientStops.Add(new GradientStop(Colors.Transparent, 1));
            mask.Freeze();

            return mask;
        }
    }
}
