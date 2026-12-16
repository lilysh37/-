using System;
using System.Data;
using System.Windows.Forms;

namespace Kipia
{
    public partial class LoginForm : Form
    {
        public LoginForm()
        {
            InitializeComponent();
        }

        private void btnOk_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtLogin.Text))
            {
                MessageBox.Show("Введите логин из списка пользователей.",
                    "Ошибка входа",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var table = Db.Table(@"
                SELECT u.UserId,
                       u.LastName + ' ' + u.FirstName + ' ' + ISNULL(u.MiddleName, '') AS Fio,
                       r.RoleName
                FROM Users u
                JOIN Roles r ON r.RoleId = u.RoleId
                WHERE u.Login = @login",
                "@login", txtLogin.Text.Trim());

            if (table.Rows.Count == 0)
            {
                MessageBox.Show(
                    "Пользователь с таким логином не найден. Проверьте правильность ввода логина.",
                    "Ошибка входа",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataRow row = table.Rows[0];
            Session.UserId = (int)row["UserId"];
            Session.FullName = row["Fio"].ToString().Trim();
            Session.Role = row["RoleName"].ToString();

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void btnGuest_Click(object sender, EventArgs e)
        {
            Session.Clear();
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}