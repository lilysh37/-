using System;
using System.Data;
using System.Windows.Forms;

namespace Kipia
{
    public partial class RequestDetailsForm : Form
    {
        private int _requestId;

        public RequestDetailsForm(int requestId)
        {
            InitializeComponent();
            _requestId = requestId;

            // ВСЕГДА включаем элементы для прав пользователей
            btnSaveDate.Visible = true;
            btnDeleteItem.Visible = true;
            dtpDate.Enabled = true;

            // Если это НЕ админ, то скрываем и выключаем
            if (!Session.IsAdmin)
            {
                btnSaveDate.Visible = false;
                btnDeleteItem.Visible = false;
                dtpDate.Enabled = false;
            }

            LoadDetails();
        }

        private void LoadDetails()
        {
            var header = Db.Table("SELECT RequestDate FROM Requests WHERE RequestId = @id", "@id", _requestId);
            if (header.Rows.Count > 0)
            {
                dtpDate.Value = Convert.ToDateTime(header.Rows[0]["RequestDate"]);
            }

            var items = Db.Table(@"
                SELECT ri.RequestItemId AS LineId,
                       d.Model + N' (' + ISNULL(v.MeasurementRange, N'—') + N')' AS DeviceName,
                       ISNULL(i.SerialNumber, N'б/н') AS SerialNumber,
                       ISNULL(i.InstallPlace, N'—') AS InstallPlace,
                       ISNULL(i.NextCheckDate, NULL) AS NextCheckDate
                FROM RequestItems ri
                JOIN Instances i ON i.InstanceId = ri.InstanceId
                JOIN Variants v ON v.VariantId = i.VariantId
                JOIN Devices d ON d.DeviceId = v.DeviceId
                WHERE ri.RequestId = @id", "@id", _requestId);

            gridItems.DataSource = items;

            if (gridItems.Columns.Count > 0)
            {
                gridItems.Columns["LineId"].Visible = false;
                gridItems.Columns["DeviceName"].HeaderText = "Прибор";
                gridItems.Columns["SerialNumber"].HeaderText = "Зав. №";
                gridItems.Columns["InstallPlace"].HeaderText = "Место установки";
                gridItems.Columns["NextCheckDate"].HeaderText = "След. поверка";
                gridItems.Columns["NextCheckDate"].DefaultCellStyle.Format = "dd.MM.yyyy";
            }
        }

        private void btnSaveDate_Click(object sender, EventArgs e)
        {
            try
            {
                DateTime newDate = dtpDate.Value.Date;

                Db.ExecuteInTransaction((conn, tx) =>
                {
                    // 1. Обновляем дату заявки
                    using (var cmd = new System.Data.SqlClient.SqlCommand(
                        "UPDATE Requests SET RequestDate = @date WHERE RequestId = @id", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@date", newDate);
                        cmd.Parameters.AddWithValue("@id", _requestId);
                        cmd.ExecuteNonQuery();
                    }

                    // 2. Пересчитываем даты поверки у экземпляров этой заявки
                    using (var cmd = new System.Data.SqlClient.SqlCommand(@"
                UPDATE i
                SET i.LastCheckDate = @date,
                    i.NextCheckDate = DATEADD(month, i.CheckIntervalMonths, @date)
                FROM Instances i
                JOIN RequestItems ri ON ri.InstanceId = i.InstanceId
                WHERE ri.RequestId = @id", conn, tx))
                    {
                        cmd.Parameters.AddWithValue("@date", newDate);
                        cmd.Parameters.AddWithValue("@id", _requestId);
                        cmd.ExecuteNonQuery();
                    }
                });

                MessageBox.Show("Дата заявки успешно обновлена. Даты поверки пересчитаны.", "Готово",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при обновлении даты: " + ex.Message, "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDeleteItem_Click(object sender, EventArgs e)
        {
            if (gridItems.CurrentRow == null) return;

            int lineId = Convert.ToInt32(gridItems.CurrentRow.Cells["LineId"].Value);

            if (MessageBox.Show("Удалить эту позицию из заявки? Даты поверки экземпляра будут восстановлены.", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                try
                {
                    // Получаем InstanceId удаляемой строки
                    var row = Db.Table("SELECT InstanceId FROM RequestItems WHERE RequestItemId = @id", "@id", lineId);
                    if (row.Rows.Count == 0)
                    {
                        MessageBox.Show("Позиция не найдена.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    int instanceId = Convert.ToInt32(row.Rows[0]["InstanceId"]);

                    // Всё в транзакции: откат дат, удаление истории, удаление строки
                    Db.ExecuteInTransaction((conn, tx) =>
                    {
                        // 1. Восстанавливаем даты из истории (последняя запись по этой заявке и экземпляру)
                        using (var cmd = new System.Data.SqlClient.SqlCommand(@"
                    UPDATE i
                    SET i.LastCheckDate = h.PrevLastCheckDate,
                        i.NextCheckDate = h.PrevNextCheckDate
                    FROM Instances i
                    JOIN CheckHistory h ON h.InstanceId = i.InstanceId
                    WHERE h.RequestId = @request AND h.InstanceId = @instance", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@request", _requestId);
                            cmd.Parameters.AddWithValue("@instance", instanceId);
                            cmd.ExecuteNonQuery();
                        }

                        // 2. Удаляем запись истории по этой заявке и экземпляру
                        using (var cmd = new System.Data.SqlClient.SqlCommand(
                            "DELETE FROM CheckHistory WHERE RequestId = @request AND InstanceId = @instance", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@request", _requestId);
                            cmd.Parameters.AddWithValue("@instance", instanceId);
                            cmd.ExecuteNonQuery();
                        }

                        // 3. Удаляем строку заявки
                        using (var cmd = new System.Data.SqlClient.SqlCommand(
                            "DELETE FROM RequestItems WHERE RequestItemId = @id", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@id", lineId);
                            cmd.ExecuteNonQuery();
                        }
                    });

                    LoadDetails();
                    MessageBox.Show("Позиция удалена, даты поверки восстановлены.", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка: " + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}