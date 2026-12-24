using System.Windows;
using System.Windows.Input;
using DearNotes.ViewModels;

namespace DearNotes.Views
{
    /// <summary>
    /// Janela modal de Configurações. As escolhas são aplicadas e gravadas
    /// pelo SettingsViewModel; aqui ficam só o arraste e o fechamento.
    /// </summary>
    public partial class SettingsWindow : Window
    {
        public SettingsWindow(SettingsViewModel viewModel)
        {
            InitializeComponent();

            DataContext = viewModel;
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape) return;

            e.Handled = true;
            Close();
        }
    }
}
