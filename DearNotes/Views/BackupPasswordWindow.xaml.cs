using System.Windows;
using System.Windows.Input;
using DearNotes.Models;

namespace DearNotes.Views
{
    /// <summary>
    /// Pede a senha de um backup. O PasswordBox não permite binding, então a
    /// senha é lida aqui e entregue por <see cref="Password"/>.
    /// </summary>
    public partial class BackupPasswordWindow : Window
    {
        private readonly bool isNewPassword;

        public BackupPasswordWindow(bool isNewPassword)
        {
            InitializeComponent();

            this.isNewPassword = isNewPassword;

            HintText.Text = isNewPassword
                ? $"Use pelo menos {BackupPasswordRules.MinimumLength} caracteres. " +
                  "Sem a senha, o backup não pode ser aberto."
                : "Digite a senha escolhida ao exportar este backup.";

            ConfirmationPanel.Visibility = isNewPassword
                ? Visibility.Visible
                : Visibility.Collapsed;

            Loaded += (_, _) => PasswordField.Focus();
        }

        public string Password => PasswordField.Password;

        private void AcceptButton_Click(object sender, RoutedEventArgs e)
        {
            string? problem = FindProblem();

            if (problem is null)
            {
                DialogResult = true;
                return;
            }

            ProblemText.Text = problem;
            ProblemText.Visibility = Visibility.Visible;
            PasswordField.Focus();
        }

        private string? FindProblem()
        {
            if (isNewPassword)
            {
                return BackupPasswordRules.Validate(Password, ConfirmationField.Password);
            }

            return Password.Length == 0 ? "Digite a senha." : null;
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        }
    }
}
