using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using DearNotes.Models;
using DearNotes.Views.Behaviors;

namespace DearNotes.Views.Controls
{
    /// <summary>
    /// Camada sobre o texto de uma nota que desenha as caixas de seleção dos
    /// itens de checklist e o estado dos itens marcados. O TextBox não aceita
    /// formatação por trecho, então o tachado é uma linha desenhada e o texto
    /// esmaecido é um véu na cor da nota sobre ele. Só as caixas recebem o
    /// mouse; o restante passa direto para o campo de texto.
    /// </summary>
    public sealed class ChecklistOverlay : FrameworkElement
    {
        private const double BoxSize = 16;
        private const double BoxCornerRadius = 4;
        private const double BoxGap = 8;
        private const double BoxBorderThickness = 1.5;
        private const double CheckThickness = 1.6;

        // A caixa aceita cliques um pouco além da borda desenhada.
        private const double BoxHitMargin = 3;

        private const double CheckedTextOpacity = 0.45;

        // Folga do véu além das bordas do texto, para cobrir glifos inclinados.
        private const double VeilPadding = 2;

        // Diferença de topo a partir da qual dois caracteres estão em linhas
        // visuais diferentes (quebra automática de um item longo).
        private const double VisualLineTolerance = 1;

        // Novas tentativas de desenho enquanto o campo ainda não dispôs o
        // texto; o limite evita insistir num campo sem layout.
        private const int MaxPendingLayoutRetries = 5;

        private static readonly TimeSpan toggleDuration = TimeSpan.FromMilliseconds(150);

        // Pontos do ✓ em frações do lado da caixa.
        private static readonly Point[] checkPoints =
        [
            new(0.27, 0.53),
            new(0.43, 0.69),
            new(0.74, 0.33)
        ];

        public static readonly DependencyProperty TargetProperty =
            DependencyProperty.Register(
                nameof(Target),
                typeof(TextBox),
                typeof(ChecklistOverlay),
                new FrameworkPropertyMetadata(null, OnTargetChanged));

        public static readonly DependencyProperty NoteColorProperty =
            DependencyProperty.Register(
                nameof(NoteColor),
                typeof(string),
                typeof(ChecklistOverlay),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty CheckBrushProperty =
            DependencyProperty.Register(
                nameof(CheckBrush),
                typeof(Brush),
                typeof(ChecklistOverlay),
                new FrameworkPropertyMetadata(Brushes.DimGray, FrameworkPropertyMetadataOptions.AffectsRender));

        private readonly List<(Rect Bounds, int LineStart)> boxes = [];

        private readonly Dictionary<int, ToggleAnimation> toggles = [];

        private string renderedText = string.Empty;

        private Rect renderedViewport = Rect.Empty;

        private int? hoveredLineStart;

        private bool isAnimating;

        private int pendingLayoutRetries;

        public ChecklistOverlay()
        {
            Cursor = Cursors.Hand;
            ClipToBounds = true;
            Loaded += (_, _) => AttachLayoutTracking();
            Unloaded += (_, _) => DetachLayoutTracking();
        }

        public TextBox? Target
        {
            get => (TextBox?)GetValue(TargetProperty);
            set => SetValue(TargetProperty, value);
        }

        public string? NoteColor
        {
            get => (string?)GetValue(NoteColorProperty);
            set => SetValue(NoteColorProperty, value);
        }

        public Brush CheckBrush
        {
            get => (Brush)GetValue(CheckBrushProperty);
            set => SetValue(CheckBrushProperty, value);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            boxes.Clear();

            TextBox? textBox = Target;

            if (textBox is null)
            {
                return;
            }

            renderedText = textBox.Text;
            renderedViewport = GetViewport(textBox);

            if (ChecklistBrushes.Create(NoteColor) is not ChecklistBrushes brushes ||
                textBox.TransformToDescendant(this) is not GeneralTransform toOverlay)
            {
                return;
            }

            var itemRenderer = new ItemRenderer(this, textBox, toOverlay, brushes, drawingContext);

            foreach (int lineStart in ChecklistText.GetItemLineStarts(renderedText))
            {
                ItemRenderResult result = itemRenderer.Render(lineStart);

                if (result == ItemRenderResult.LayoutPending)
                {
                    RetryAfterLayout();
                    return;
                }

                if (result == ItemRenderResult.BelowViewport)
                {
                    break;
                }
            }

            pendingLayoutRetries = 0;
        }

        protected override HitTestResult? HitTestCore(PointHitTestParameters hitTestParameters)
        {
            ArgumentNullException.ThrowIfNull(hitTestParameters);

            return FindBox(hitTestParameters.HitPoint) is null
                ? null
                : new PointHitTestResult(this, hitTestParameters.HitPoint);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            ArgumentNullException.ThrowIfNull(e);

            base.OnMouseMove(e);
            SetHoveredLine(FindBox(e.GetPosition(this)));
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            SetHoveredLine(null);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            ArgumentNullException.ThrowIfNull(e);

            base.OnMouseLeftButtonDown(e);

            if (Target is not TextBox textBox || FindBox(e.GetPosition(this)) is not int lineStart)
            {
                return;
            }

            // O clique não chega ao campo de texto, para não mover o cursor.
            e.Handled = true;
            textBox.Focus();
            ChecklistEditor.ToggleCheckAt(textBox, lineStart);
        }

        private static void OnTargetChanged(DependencyObject element, DependencyPropertyChangedEventArgs e)
        {
            var overlay = (ChecklistOverlay)element;

            if (e.OldValue is TextBox oldTextBox)
            {
                oldTextBox.TextChanged -= overlay.OnTargetTextChanged;
            }

            if (e.NewValue is TextBox newTextBox)
            {
                newTextBox.TextChanged += overlay.OnTargetTextChanged;
            }

            overlay.InvalidateVisual();
        }

        private static Rect GetViewport(TextBox textBox)
        {
            return new Rect(
                textBox.HorizontalOffset,
                textBox.VerticalOffset,
                textBox.ActualWidth,
                textBox.ActualHeight);
        }

        private static int? FindToggledLine(string text, TextChangedEventArgs e)
        {
            if (e.Changes.Count != 1)
            {
                return null;
            }

            TextChange change = e.Changes.First();
            bool replacedOneCharacter = change.AddedLength == 1 && change.RemovedLength == 1;

            return replacedOneCharacter &&
                   ChecklistText.GetLineStart(text, change.Offset) == change.Offset &&
                   ChecklistText.GetState(text, change.Offset) != ChecklistState.None
                ? change.Offset
                : null;
        }

        private void AttachLayoutTracking()
        {
            // O desenho depende da disposição das linhas, que só está pronta
            // depois do layout do campo: redesenha quando texto, rolagem ou
            // tamanho mudam em relação ao último desenho.
            LayoutUpdated -= OnLayoutUpdated;
            LayoutUpdated += OnLayoutUpdated;
        }

        private void DetachLayoutTracking()
        {
            LayoutUpdated -= OnLayoutUpdated;
            StopAnimating();
        }

        private void OnLayoutUpdated(object? sender, EventArgs e)
        {
            if (Target is not TextBox textBox)
            {
                return;
            }

            if (!string.Equals(textBox.Text, renderedText, StringComparison.Ordinal) ||
                GetViewport(textBox) != renderedViewport)
            {
                InvalidateVisual();
            }
        }

        private void RetryAfterLayout()
        {
            if (pendingLayoutRetries >= MaxPendingLayoutRetries)
            {
                return;
            }

            pendingLayoutRetries++;
            Dispatcher.BeginInvoke(InvalidateVisual, DispatcherPriority.Background);
        }

        private void OnTargetTextChanged(object sender, TextChangedEventArgs e)
        {
            if (sender is not TextBox textBox)
            {
                return;
            }

            // Só a troca do caractere de estado no início de um item é animada;
            // qualquer outra edição desloca as linhas e encerra as transições.
            int? toggledLineStart = FindToggledLine(textBox.Text, e);

            if (toggledLineStart is not int lineStart)
            {
                toggles.Clear();
                return;
            }

            bool isChecked = ChecklistText.GetState(textBox.Text, lineStart) == ChecklistState.Checked;
            toggles[lineStart] = new ToggleAnimation(Stopwatch.StartNew(), isChecked);
            StartAnimating();
        }

        private double GetCheckedProgress(int lineStart, ChecklistState state)
        {
            bool isChecked = state == ChecklistState.Checked;
            double target = isChecked ? 1 : 0;

            if (!toggles.TryGetValue(lineStart, out ToggleAnimation animation) || animation.ToChecked != isChecked)
            {
                return target;
            }

            double elapsed = animation.Clock.Elapsed / toggleDuration;

            if (elapsed >= 1)
            {
                toggles.Remove(lineStart);
                return target;
            }

            // Desaceleração suave no fim da transição.
            double eased = 1 - Math.Pow(1 - elapsed, 2);

            return animation.ToChecked ? eased : 1 - eased;
        }

        private void StartAnimating()
        {
            if (!isAnimating)
            {
                isAnimating = true;
                CompositionTarget.Rendering += OnRenderingFrame;
            }

            InvalidateVisual();
        }

        private void StopAnimating()
        {
            if (isAnimating)
            {
                isAnimating = false;
                CompositionTarget.Rendering -= OnRenderingFrame;
            }
        }

        private void OnRenderingFrame(object? sender, EventArgs e)
        {
            if (toggles.Count == 0)
            {
                StopAnimating();
                return;
            }

            InvalidateVisual();
        }

        private int? FindBox(Point point)
        {
            foreach ((Rect bounds, int lineStart) in boxes)
            {
                Rect hitArea = bounds;
                hitArea.Inflate(BoxHitMargin, BoxHitMargin);

                if (hitArea.Contains(point))
                {
                    return lineStart;
                }
            }

            return null;
        }

        private void SetHoveredLine(int? lineStart)
        {
            if (hoveredLineStart != lineStart)
            {
                hoveredLineStart = lineStart;
                InvalidateVisual();
            }
        }

        private enum ItemRenderResult
        {
            Drawn,
            BelowViewport,
            LayoutPending
        }

        private readonly record struct ToggleAnimation(Stopwatch Clock, bool ToChecked);

        /// <summary>
        /// Pincéis derivados da cor da nota, criados a cada desenho porque a
        /// cor pode mudar pelo seletor enquanto o editor está aberto.
        /// </summary>
        private sealed record ChecklistBrushes(Brush Veil, Brush Border, Brush HoverBorder, Brush CheckedFill)
        {
            public static ChecklistBrushes? Create(string? noteColor)
            {
                if (noteColor is null ||
                    ChecklistPalette.BorderColor(noteColor) is not string border ||
                    ChecklistPalette.HoverBorderColor(noteColor) is not string hoverBorder ||
                    ChecklistPalette.CheckedFillColor(noteColor) is not string checkedFill)
                {
                    return null;
                }

                return new ChecklistBrushes(
                    CreateBrush(noteColor),
                    CreateBrush(border),
                    CreateBrush(hoverBorder),
                    CreateBrush(checkedFill));
            }

            private static SolidColorBrush CreateBrush(string color)
            {
                var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
                brush.Freeze();
                return brush;
            }
        }

        /// <summary>
        /// Desenha um item: a caixa na primeira linha visual e, se estiver
        /// marcado, o véu e o tachado em cada linha visual do texto. As
        /// posições vêm de GetRectFromCharacterIndex, caractere a caractere,
        /// porque os índices de linha visual do TextBox não são confiáveis
        /// com altura de linha fixa.
        /// </summary>
        private sealed class ItemRenderer
        {
            private readonly ChecklistOverlay overlay;
            private readonly TextBox textBox;
            private readonly GeneralTransform toOverlay;
            private readonly ChecklistBrushes brushes;
            private readonly DrawingContext drawingContext;
            private readonly string text;
            private readonly double strikeOffset;
            private readonly double strikeThickness;

            public ItemRenderer(
                ChecklistOverlay overlay,
                TextBox textBox,
                GeneralTransform toOverlay,
                ChecklistBrushes brushes,
                DrawingContext drawingContext)
            {
                this.overlay = overlay;
                this.textBox = textBox;
                this.toOverlay = toOverlay;
                this.brushes = brushes;
                this.drawingContext = drawingContext;
                text = textBox.Text;
                (strikeOffset, strikeThickness) = MeasureStrikethrough(textBox);
            }

            public ItemRenderResult Render(int lineStart)
            {
                Rect marker = GetCharacterRect(lineStart, trailingEdge: false);

                if (marker.IsEmpty)
                {
                    return ItemRenderResult.LayoutPending;
                }

                if (marker.Top > overlay.ActualHeight)
                {
                    return ItemRenderResult.BelowViewport;
                }

                int contentStart = lineStart + ChecklistText.MarkerLength;
                int contentEnd = ChecklistText.GetItemContentEnd(text, lineStart);
                double progress = overlay.GetCheckedProgress(lineStart, ChecklistText.GetState(text, lineStart));

                if (contentEnd > contentStart && progress > 0)
                {
                    DrawCheckedText(contentStart, contentEnd, progress);
                }

                DrawBox(marker, lineStart, contentStart, progress);

                return ItemRenderResult.Drawn;
            }

            private static (double Offset, double Thickness) MeasureStrikethrough(TextBox textBox)
            {
                var typeface = new Typeface(
                    textBox.FontFamily,
                    textBox.FontStyle,
                    textBox.FontWeight,
                    textBox.FontStretch);

                double fontSize = textBox.FontSize;

                // O retângulo de um caractere começa no topo da caixa da fonte,
                // de onde a linha de base fica a Baseline (em ems). O tachado
                // declarado pelas fontes manuscritas costuma ficar rente à linha
                // de base; o meio da altura-x cruza as minúsculas como o tachado
                // do texto comum.
                double offset = (textBox.FontFamily.Baseline - (typeface.XHeight / 2)) * fontSize;
                double thickness = Math.Max(1, typeface.StrikethroughThickness * fontSize);

                return (offset, thickness);
            }

            private Rect GetCharacterRect(int index, bool trailingEdge)
            {
                Rect rect = textBox.GetRectFromCharacterIndex(index, trailingEdge);

                return rect.IsEmpty ? rect : toOverlay.TransformBounds(rect);
            }

            private void DrawCheckedText(int contentStart, int contentEnd, double progress)
            {
                Rect segmentStart = GetCharacterRect(contentStart, trailingEdge: false);
                double segmentRight = segmentStart.Left;

                for (int index = contentStart; index < contentEnd; index++)
                {
                    Rect leading = GetCharacterRect(index, trailingEdge: false);

                    if (Math.Abs(leading.Top - segmentStart.Top) > VisualLineTolerance)
                    {
                        DrawCheckedSegment(segmentStart, segmentRight, progress);
                        segmentStart = leading;
                        segmentRight = leading.Left;
                    }

                    // Espaços no fim de uma linha quebrada não entram no tachado.
                    if (!char.IsWhiteSpace(text[index]))
                    {
                        segmentRight = GetCharacterRect(index, trailingEdge: true).Left;
                    }
                }

                DrawCheckedSegment(segmentStart, segmentRight, progress);
            }

            private void DrawCheckedSegment(Rect segmentStart, double right, double progress)
            {
                double left = segmentStart.Left;

                if (right <= left)
                {
                    return;
                }

                var veil = new Rect(
                    left - VeilPadding,
                    segmentStart.Top,
                    right - left + (2 * VeilPadding),
                    segmentStart.Height);

                drawingContext.PushOpacity((1 - CheckedTextOpacity) * progress);
                drawingContext.DrawRectangle(brushes.Veil, null, veil);
                drawingContext.Pop();

                double strikeY = Math.Round(segmentStart.Top + strikeOffset);
                var strike = new Pen(textBox.Foreground, strikeThickness);

                drawingContext.PushOpacity(CheckedTextOpacity * progress);
                drawingContext.DrawLine(strike, new Point(left, strikeY), new Point(right, strikeY));
                drawingContext.Pop();
            }

            private void DrawBox(Rect marker, int lineStart, int contentStart, double progress)
            {
                double textLeft = GetCharacterRect(contentStart, trailingEdge: false).Left;
                double left = Math.Round(Math.Max(marker.Left, textLeft - BoxGap - BoxSize));
                double top = Math.Round(marker.Top + ((marker.Height - BoxSize) / 2));
                var bounds = new Rect(left, top, BoxSize, BoxSize);

                overlay.boxes.Add((bounds, lineStart));

                Rect stroke = bounds;
                stroke.Inflate(-BoxBorderThickness / 2, -BoxBorderThickness / 2);
                double strokeRadius = BoxCornerRadius - (BoxBorderThickness / 2);

                drawingContext.PushOpacity(progress);
                drawingContext.DrawRoundedRectangle(brushes.CheckedFill, null, stroke, strokeRadius, strokeRadius);
                DrawCheck(bounds);
                drawingContext.Pop();

                Brush border = overlay.hoveredLineStart == lineStart ? brushes.HoverBorder : brushes.Border;
                drawingContext.DrawRoundedRectangle(
                    null,
                    new Pen(border, BoxBorderThickness),
                    stroke,
                    strokeRadius,
                    strokeRadius);
            }

            private void DrawCheck(Rect bounds)
            {
                var check = new StreamGeometry();

                using (StreamGeometryContext context = check.Open())
                {
                    context.BeginFigure(ToBox(bounds, checkPoints[0]), isFilled: false, isClosed: false);
                    context.LineTo(ToBox(bounds, checkPoints[1]), isStroked: true, isSmoothJoin: true);
                    context.LineTo(ToBox(bounds, checkPoints[2]), isStroked: true, isSmoothJoin: true);
                }

                check.Freeze();

                var pen = new Pen(overlay.CheckBrush, CheckThickness)
                {
                    StartLineCap = PenLineCap.Round,
                    EndLineCap = PenLineCap.Round,
                    LineJoin = PenLineJoin.Round
                };

                drawingContext.DrawGeometry(null, pen, check);
            }

            private static Point ToBox(Rect bounds, Point fraction)
            {
                return new Point(
                    bounds.Left + (fraction.X * bounds.Width),
                    bounds.Top + (fraction.Y * bounds.Height));
            }
        }
    }
}
