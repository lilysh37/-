using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace Kipia
{
    public partial class RequestForm : Form
    {
        public RequestForm()
        {
            InitializeComponent();
            LoadRequest();
            LoadObjects();
        }

        private void LoadRequest()
        {
            // Привязываем BindingList к таблице
            gridRequest.DataSource = null;
            gridRequest.DataSource = Session.RequestLines;

            // Настройка заголовков колонок
            if (gridRequest.Columns.Count > 0)
            {
                gridRequest.Columns["InstanceId"].Visible = false;
                gridRequest.Columns["DeviceText"].HeaderText = "Прибор";
                gridRequest.Columns["SerialNumber"].HeaderText = "Зав. №";
                gridRequest.Columns["InstallPlace"].HeaderText = "Место установки";
                gridRequest.Columns["ObjectAddress"].HeaderText = "Объект";
            }

            lblTotal.Text = "Позиций: " + Session.RequestLines.Count;

            bool hasItems = Session.RequestLines.Count > 0;
            btnConfirm.Enabled = hasItems;
            btnDelete.Enabled = hasItems;
        }

        private void LoadObjects()
        {
            // Загружаем список объектов
            var objectsTable = Db.Table(@"
                SELECT ObjectId, EnterpriseName + N' — ' + Address AS ObjectText
                FROM Objects
                ORDER BY Address");

            cmbObject.DisplayMember = "ObjectText";
            cmbObject.ValueMember = "ObjectId";
            cmbObject.DataSource = objectsTable;

            // Если это не персонал — блокируем возможность менять объект
            if (!Session.IsStaff)
            {
                cmbObject.Enabled = false;
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (gridRequest.CurrentRow?.DataBoundItem is RequestLine line)
            {
                Session.RequestLines.Remove(line);
                LoadRequest();
            }
        }

        private void btnConfirm_Click(object sender, EventArgs e)
        {
            if (Session.RequestLines.Count == 0)
            {
                MessageBox.Show("Заявка пуста. Добавьте приборы для оформления заявки.",
                    "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show("Оформить заявку на поверку?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    // 1. Берем ID объекта из выпадающего списка
                    int objectId = (int)cmbObject.SelectedValue;

                    // 2. Все операции — в одной транзакции:
                    //    создание заявки, строки, обновление дат поверки у экземпляров
                    Db.ExecuteInTransaction((conn, tx) =>
                    {
                        // Дата заявки = сегодня (фиксируем один раз, чтобы INSERT и UPDATE видели одно значение)
                        DateTime requestDate = DateTime.Today;

                        int requestId;
                        using (var cmd = new System.Data.SqlClient.SqlCommand(
                            "INSERT INTO Requests (RequestDate, UserId, ObjectId) OUTPUT INSERTED.RequestId VALUES (@date, @userId, @objectId)",
                            conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@date", requestDate);
                            cmd.Parameters.AddWithValue("@userId", Session.UserId);
                            cmd.Parameters.AddWithValue("@objectId", objectId);
                            requestId = (int)cmd.ExecuteScalar();
                        }

                        foreach (var item in Session.RequestLines)
                        {
                            // Строка заявки
                            using (var cmd = new System.Data.SqlClient.SqlCommand(
                                "INSERT INTO RequestItems (RequestId, InstanceId, Note) VALUES (@request, @instance, @note)",
                                conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@request", requestId);
                                cmd.Parameters.AddWithValue("@instance", item.InstanceId);
                                cmd.Parameters.AddWithValue("@note", DBNull.Value);
                                cmd.ExecuteNonQuery();
                            }

                            // Сохраняем старые даты в историю (для возможного отката)
                            using (var cmd = new System.Data.SqlClient.SqlCommand(@"
INSERT INTO CheckHistory (InstanceId, RequestId, PrevLastCheckDate, PrevNextCheckDate, NewLastCheckDate, NewNextCheckDate)
SELECT i.InstanceId, @request, i.LastCheckDate, i.NextCheckDate, @date, DATEADD(month, i.CheckIntervalMonths, @date)
FROM Instances i
WHERE i.InstanceId = @instance", conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@request", requestId);
                                cmd.Parameters.AddWithValue("@date", requestDate);
                                cmd.Parameters.AddWithValue("@instance", item.InstanceId);
                                cmd.ExecuteNonQuery();
                            }

                            // Факт поверки: последняя = дата заявки, следующая = дата заявки + МПИ
                            using (var cmd = new System.Data.SqlClient.SqlCommand(@"
UPDATE Instances
SET LastCheckDate = @date,
    NextCheckDate = DATEADD(month, CheckIntervalMonths, @date)
WHERE InstanceId = @instance", conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@date", requestDate);
                                cmd.Parameters.AddWithValue("@instance", item.InstanceId);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    });

                    MessageBox.Show("Заявка успешно оформлена! Даты поверки обновлены.", "Готово",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // Очищаем заявку и закрываем форму с успешным результатом
                    Session.RequestLines.Clear();
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка при оформлении заявки: " + ex.Message, "Ошибка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Вы уверены, что хотите отказаться от заявки? Список будет очищен.", "Отказ от заявки",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                Session.RequestLines.Clear();
                this.Close();
            }
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}