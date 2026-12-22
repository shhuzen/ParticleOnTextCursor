using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace ParticleOnTextCursor
{
    static class Program
    {
        private static Mutex _singleInstanceMutex;
        public static int ShowSettingsMessageId { get; private set; }

        private static readonly IntPtr HWND_BROADCAST = new IntPtr(0xffff);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int RegisterWindowMessage(string lpString);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [STAThread]
        static void Main(string[] args)
        {
            bool benchmarkMode = args != null && args.Any(a => string.Equals(a, "--benchmark", StringComparison.OrdinalIgnoreCase));
            if (benchmarkMode)
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new ParticleForm(false, true));
                return;
            }

            ShowSettingsMessageId = RegisterWindowMessage("ParticleOnTextCursor_ShowSettings_Msg");

            bool restartedByUpdate = args != null && args.Any(a => string.Equals(a, "--updated", StringComparison.OrdinalIgnoreCase));
            if (restartedByUpdate)
            {
                // Старый экземпляр ещё держит мьютекс - даём ему время выйти.
                Thread.Sleep(3000);
            }

            bool createdNew;
            _singleInstanceMutex = new Mutex(true, @"Local\ParticleOnTextCursor_SingleInstance_Mutex", out createdNew);
            if (!createdNew)
            {
                if (ShowSettingsMessageId != 0)
                {
                    PostMessage(HWND_BROADCAST, ShowSettingsMessageId, IntPtr.Zero, IntPtr.Zero);
                }
                return;
            }

            Updater.CleanupOldFiles();

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                bool openSettings = args != null && args.Any(a => string.Equals(a, "--settings", StringComparison.OrdinalIgnoreCase));
                Application.Run(new ParticleForm(openSettings, false));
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
