using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Kipia
{
    public partial class DeviceForm : Form
    {
        private int _variantId;

        public DeviceForm(DataRow variantRow)
        {
            InitializeComponent();
            _variantId = (int)variantRow["VariantId"];

            // Заполнение полей формы из переданной строки исполнения
            lblName.Text = variantRow["Model"].ToString();
            lblCategory.Text = "Категория: " + variantRow["CategoryName"];

            string range = variantRow["MeasurementRange"] == DBNull.Value ? "—" : variantRow["MeasurementRange"].ToString();
            string acc = variantRow["AccuracyClass"] == DBNull.Value ? "—" : variantRow["AccuracyClass"].ToString();
            string thread = variantRow["ThreadType"] == DBNull.Value ? "—" : variantRow["ThreadType"].ToString();
            string stem = (variantRow["StemLengthMm"] == DBNull.Value && variantRow["StemDiameterMm"] == DBNull.Value)
                ? ""
                : $" / шток {variantRow["StemLengthMm"]}×{variantRow["StemDiameterMm"]}";

            lblVariantInfo.Text = $"Предел: {range}  |  Кл. точ.: {acc}\nРезьба: {thread}{stem}";

            LoadInstances();
        }

        private void LoadInstances()
        {
            // Загружаем экземпляры выбранного исполнения (с признаком просрочки)
            var table = Db.Table(@"
                SELECT i.InstanceId,
                       ISNULL(i.SerialNumber, N'б/н') + N' — ' + ISNULL(i.InstallPlace, N'—') AS InstanceText,
                       CASE WHEN i.NextCheckDate < CAST(SYSDATETIME() AS date) THEN 1 ELSE 0 END AS IsOverdue
                FROM Instances i
                WHERE i.VariantId = @id
                ORDER BY i.InstanceId", "@id", _variantId);

            cmbInstance.DataSource = table;
            cmbInstance.DisplayMember = "InstanceText";
            cmbInstance.ValueMember = "InstanceId";

            if (table.Rows.Count == 0)
            {
                lblInstanceInfo.Text = "Нет экземпляров";
                cmbInstance.Enabled = false;
                btnAdd.Enabled = false;
            }
            else
            {
                cmbInstance.Enabled = true;
                btnAdd.Enabled = true;
                cmbInstance.SelectedIndex = 0;
            }
        }

        private void cmbInstance_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbInstance.SelectedItem is DataRowView row)
            {
                int instanceId = (int)row["InstanceId"];
                var table = Db.Table(@"
                    SELECT i.SerialNumber, i.InstallPlace, i.LastCheckDate, i.NextCheckDate, o.Address
                    FROM Instances i
                    JOIN Objects o ON o.ObjectId = i.ObjectId
                    WHERE i.InstanceId = @id", "@id", instanceId);

                if (table.Rows.Count > 0)
                {
                    var r = table.Rows[0];
                    bool isOverdue = r["NextCheckDate"] != DBNull.Value && Convert.ToDateTime(r["NextCheckDate"]) < DateTime.Today;

                    lblInstanceInfo.Text =
                        $"Зав. №: {r["SerialNumber"]}\n" +
                        $"Место: {r["InstallPlace"]}\n" +
                        $"Объект: {r["Address"]}\n" +
                        $"Последняя: {r["LastCheckDate"]}\n" +
                        $"Следующая: {r["NextCheckDate"]}";

                    // Подсветка блока информации, если просрочен
                    lblInstanceInfo.BackColor = isOverdue
                        ? Color.FromArgb(255, 128, 128)
                        : Color.Transparent;

                    // Подсветка самого поля выбора, если просрочен
                    cmbInstance.BackColor = isOverdue
                        ? Color.FromArgb(255, 128, 128)
                        : Color.White;
                }
            }
        }

        private void cmbInstance_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;

            e.DrawBackground();

            // Получаем строку текущего экземпляра
            DataRowView row = cmbInstance.Items[e.Index] as DataRowView;
            if (row == null) return;

            bool isOverdue = row.Row["IsOverdue"] != DBNull.Value && Convert.ToInt32(row.Row["IsOverdue"]) == 1;

            // Если просрочен — красный фон, иначе стандартный
            Brush backgroundBrush = isOverdue
                ? new SolidBrush(Color.FromArgb(255, 128, 128)) // #FF8080
                : SystemBrushes.Window;

            Brush textBrush = SystemBrushes.ControlText;

            // Закрашиваем фон строки
            e.Graphics.FillRectangle(backgroundBrush, e.Bounds);

            // Рисуем текст
            string text = row.Row["InstanceText"].ToString();
            e.Graphics.DrawString(text, e.Font, textBrush, e.Bounds.Left + 2, e.Bounds.Top + 2);

            if (isOverdue)
                backgroundBrush.Dispose();

            e.DrawFocusRectangle();
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (cmbInstance.SelectedItem is DataRowView row)
            {
                int instanceId = (int)row["InstanceId"];

                // Если такой экземпляр уже в заявке — не добавляем повторно
                if (Session.RequestLines.Any(x => x.InstanceId == instanceId))
                {
                    MessageBox.Show("Этот экземпляр уже добавлен в заявку.", "Внимание",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Достаём данные для строки заявки
                var table = Db.Table(@"
                    SELECT i.SerialNumber, i.InstallPlace, o.Address,
                           d.Model, v.MeasurementRange, v.ThreadType
                    FROM Instances i
                    JOIN Objects o ON o.ObjectId = i.ObjectId
                    JOIN Variants v ON v.VariantId = i.VariantId
                    JOIN Devices d ON d.DeviceId = v.DeviceId
                    WHERE i.InstanceId = @id", "@id", instanceId);

                if (table.Rows.Count > 0)
                {
                    var r = table.Rows[0];
                    Session.RequestLines.Add(new RequestLine
                    {
                        InstanceId = instanceId,
                        DeviceText = r["Model"].ToString(),
                        SerialNumber = r["SerialNumber"]?.ToString(),
                        InstallPlace = r["InstallPlace"]?.ToString(),
                        ObjectAddress = r["Address"].ToString()
                    });
                }

                MessageBox.Show("Прибор добавлен в заявку!", "Успех",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}