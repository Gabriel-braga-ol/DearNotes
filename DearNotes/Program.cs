using System;
using Velopack;

namespace DearNotes
{
    /// <summary>
    /// Ponto de entrada. O instalador executa o aplicativo com argumentos
    /// próprios ao instalar, atualizar e desinstalar, e o Velopack precisa
    /// respondê-los e encerrar antes de o WPF iniciar.
    /// </summary>
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            // Aplicar na abertura encerraria à força outra instância já aberta;
            // a atualização é aplicada ao fechar, depois de as notas serem salvas.
            VelopackApp.Build()
                .SetAutoApplyOnStartup(false)
                .Run();

            using var app = new App();

            app.InitializeComponent();
            app.Run();
        }
    }
}
