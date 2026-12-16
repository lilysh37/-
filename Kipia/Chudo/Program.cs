using System;
using System.Windows.Forms;
using Kipia;

namespace Kipia
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            while (true)
            {
                using (var login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK) break;
                }

                Session.LoggedOut = false;

                using (var main = new MainForm())
                {
                    main.ShowDialog();
                }

                if (!Session.LoggedOut) break;
            }
        }
    }
}