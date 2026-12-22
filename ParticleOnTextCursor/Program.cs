using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace ParticleOnTextCursor
{
    static class Program
    {
        private static Mutex _singleInstanceMutex;

        [STAThread]
        static void Main(string[] args)
        {
            bool createdNew;
            _singleInstanceMutex = new Mutex(true, @"Local\ParticleOnTextCursor_SingleInstance_Mutex", out createdNew);
            if (!createdNew)
            {
                MessageBox.Show(
                    "ParticleOnTextCursor уже запущен.\nОткройте иконку в системном трее (возле часов).",
                    "ParticleOnTextCursor",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                bool openSettings = args != null && args.Any(a => string.Equals(a, "--settings", StringComparison.OrdinalIgnoreCase));
                Application.Run(new ParticleForm(openSettings));
            }
            finally
            {
                if (_singleInstanceMutex != null)
                {
                    _singleInstanceMutex.ReleaseMutex();
                    _singleInstanceMutex.Dispose();
                }
            }
        }
    }
}
