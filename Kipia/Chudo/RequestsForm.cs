using System;
using System.Data;
using System.Windows.Forms;

namespace Kipia
{
    public partial class RequestsForm : Form
    {
        public RequestsForm()
        {
            InitializeComponent();
            LoadRequests();

            // Только персонал может добавлять и удалять заявки
            if (!Session.IsStaff)
            {
                btnDelete.Enabled = false;
                btnAdd.Enabled = false;
            }
        }

        private void LoadRequests()
        {
            // Получаем список заявок: дата, пользователь и объект
            var table = Db.Table(@"
                SELECT r.RequestId AS RequestId,
                       r.RequestDate AS RequestDate,
                       u.LastName + ' ' + u.FirstName + ' ' + ISNULL(u.MiddleName, '') AS UserName,
                       o.Address AS ObjectAddress,
                       COUNT(ri.RequestItemId) AS ItemCount
                FROM Requests r
                JOIN Users u ON u.UserId = r.UserId
                JOIN Objects o ON o.ObjectId = r.ObjectId
                LEFT JOIN RequestItems ri ON ri.RequestId = r.RequestId
                GROUP BY r.RequestId, r.RequestDate, u.LastName, u.FirstName, u.MiddleName, o.Address
                ORDER BY r.RequestDate DESC");

            gridRequests.DataSource = table;

            if (gridRequests.Columns.Count > 0)
            {
                gridRequests.Columns["RequestId"].Visible = false; // Скрываем ID
                gridRequests.Columns["RequestDate"].HeaderText = "Дата заявки";
                gridRequests.Columns["RequestDate"].DefaultCellStyle.Format = "dd.MM.yyyy";
                gridRequests.Columns["UserName"].HeaderText = "Оформил";
                gridRequests.Columns["ObjectAddress"].HeaderText = "Объект";
                gridRequests.Columns["ItemCount"].HeaderText = "Позиций";
            }
        }

        // Двойной клик по заявке открывает её состав
        private void gridRequests_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                int requestId = Convert.ToInt32(gridRequests.Rows[e.RowIndex].Cells["RequestId"].Value);
                using (var detailsForm = new RequestDetailsForm(requestId))
                {
                    detailsForm.ShowDialog();
                }
                LoadRequests(); // Обновляем после возможных изменений
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (gridRequests.CurrentRow == null) return;

            int requestId = Convert.ToInt32(gridRequests.CurrentRow.Cells["RequestId"].Value);
            string date = Convert.ToDateTime(gridRequests.CurrentRow.Cells["RequestDate"].Value).ToShortDateString();

            if (MessageBox.Show($"Вы уверены, что хотите удалить заявку от {date}? Даты поверки экземпляров будут восстановлены.",
                "Подтверждение удаления", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                try
                {
                    // Всё в транзакции: откат дат, удаление истории, удаление заявки (строки каскадно)
                    Db.ExecuteInTransaction((conn, tx) =>
                    {
                        // 1. Восстанавливаем даты для всех экземпляров заявки
                        using (var cmd = new System.Data.SqlClient.SqlCommand(@"
                    UPDATE i
                    SET i.LastCheckDate = h.PrevLastCheckDate,
                        i.NextCheckDate = h.PrevNextCheckDate
                    FROM Instances i
                    JOIN CheckHistory h ON h.InstanceId = i.InstanceId
                    WHERE h.RequestId = @request", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@request", requestId);
                            cmd.ExecuteNonQuery();
                        }

                        // 2. Удаляем историю этой заявки
                        using (var cmd = new System.Data.SqlClient.SqlCommand(
                            "DELETE FROM CheckHistory WHERE RequestId = @request", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@request", requestId);
                            cmd.ExecuteNonQuery();
                        }

                        // 3. Удаляем саму заявку (строки удалятся каскадно)
                        using (var cmd = new System.Data.SqlClient.SqlCommand(
                            "DELETE FROM Requests WHERE RequestId = @request", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@request", requestId);
                            cmd.ExecuteNonQuery();
                        }
                    });

                    MessageBox.Show("Заявка успешно удалена, даты поверки восстановлены.", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadRequests(); // Обновляем список
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка при удалении: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // Метод добавления заявки (сразу открывает каталог в режиме выбора)
        private void btnAdd_Click(object sender, EventArgs e)
        {
            // Открываем каталог в режиме выбора (pickMode = true)
            using (var pickForm = new MainForm(true))
            {
                pickForm.ShowDialog();
            }
            LoadRequests(); // Обновить список после добавления
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}