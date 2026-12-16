using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Kipia
{
    public partial class DeviceCard : UserControl
    {
        public event Action<DataRow> Clicked;
        private DataRow _row;

        public DeviceCard()
        {
            InitializeComponent();
        }

        // Заполнение карточки данными исполнения
        public void Bind(DataRow row)
        {
            _row = row;

            int count = row["InstanceCount"] == DBNull.Value ? 0 : Convert.ToInt32(row["InstanceCount"]);
            int overdue = row["OverdueCount"] == DBNull.Value ? 0 : Convert.ToInt32(row["OverdueCount"]);
            int daysLeft = row["DaysLeft"] == DBNull.Value ? int.MaxValue : Convert.ToInt32(row["DaysLeft"]);

            // Цвет фона по #FF8080, если есть просроченные (DaysLeft <= 0)
            pnlRoot.BackColor = daysLeft <= 0 ? Color.FromArgb(255, 128, 128) : Color.White;

            // Собираем текст исполнения
            string range = row["MeasurementRange"] == DBNull.Value ? "—" : row["MeasurementRange"].ToString();
            string acc = row["AccuracyClass"] == DBNull.Value ? "—" : row["AccuracyClass"].ToString();
            string thread = row["ThreadType"] == DBNull.Value ? "—" : row["ThreadType"].ToString();
            string stem = (row["StemLengthMm"] == DBNull.Value && row["StemDiameterMm"] == DBNull.Value)
                ? ""
                : $" / шток {row["StemLengthMm"]}×{row["StemDiameterMm"]}";

            lblInfo.Text = $"{row["Model"]}  |  {row["CategoryName"]}\n" +
                           $"Предел: {range}  |  Кл. точ.: {acc}\n" +
                           $"Резьба: {thread}{stem}\n" +
                           $"Экземпляров: {count} (просрочено: {overdue})";

            // Срок поверки: «просрочен / скоро / ок»
            string status = daysLeft <= 0 ? "просрочен"
                          : daysLeft <= 30 ? "скоро"
                          : "ок";
            lblStatus.Text = $"{status}\n" +
                             $"{row["MinNextCheck"]:dd.MM.yyyy}";
        }

        // Обработчик клика по элементам карточки
        private void Card_Click(object sender, EventArgs e)
        {
            if (Clicked != null) Clicked(_row);
        }
    }
}