using System;
using System.Data;
using System.Windows.Forms;

namespace Kipia
{
    public partial class MainForm : Form
    {
        private bool _ready = false; // Флаг, чтобы не грузить каталог во время инициализации
        private bool _pickMode = false; // Режим выбора прибора для добавления в заявку

        public MainForm(bool pickMode = false)
        {
            InitializeComponent();
            _pickMode = pickMode;

            // Настройка списка сортировки
            cmbSort.Items.AddRange(new object[] { "Без сортировки", "Поверка ↑", "Поверка ↓" });
            cmbSort.SelectedIndex = 0;

            // Настройка фильтра категорий
            cmbCat.DisplayMember = "CategoryName";
            cmbCat.ValueMember = "CategoryId";
            cmbCat.DataSource = Db.Table(@"
                SELECT 0 AS CategoryId, N'Все категории' AS CategoryName
                UNION ALL
                SELECT CategoryId, CategoryName FROM Categories");
            cmbCat.SelectedIndex = 0;

            // Права доступа
            txtSearch.Visible = cmbSort.Visible = cmbCat.Visible = btnRequest.Visible = Session.IsAuth;
            btnRequests.Visible = Session.IsStaff;

            // ФИО текущего пользователя
            lblUser.Text = Session.IsAuth ? Session.FullName : "Гость";

            if (_pickMode)
            {
                btnRequests.Visible = false;
                btnExit.Text = "Назад";
            }

            _ready = true;
            LoadDevices();

            // Принудительное обновление при активации окна
            this.Activated += (s, e) =>
            {
                if (_ready && this.Visible) LoadDevices();
            };
        }

        // Поиск, сортировка, фильтрация в реальном времени
        private void txtSearch_TextChanged(object sender, EventArgs e) => LoadDevices();
        private void cmbSort_SelectedIndexChanged(object sender, EventArgs e) => LoadDevices();
        private void cmbCat_SelectedIndexChanged(object sender, EventArgs e) => LoadDevices();

        private void btnRequest_Click(object sender, EventArgs e)
        {
            using (var req = new RequestForm())
            {
                req.ShowDialog();
            }
            LoadDevices(); // Перечитываем базу после закрытия заявки
        }

        private void btnRequests_Click(object sender, EventArgs e)
        {
            using (var reqs = new RequestsForm())
            {
                reqs.ShowDialog();
            }
            LoadDevices(); // Перечитываем базу после закрытия списка заявок
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            if (!_pickMode)
            {
                Session.Clear();
                Session.LoggedOut = true;
            }
            else
            {
                // Если мы в режиме выбора и нажали "Назад", просто закрываем каталог
                // Заявка останется в памяти, менеджер сможет ее открыть
            }
            Close();
        }

        // Основной метод загрузки каталога (исполнения)
        private void LoadDevices()
        {
            if (!_ready) return;

            // Сортировка
            string order = cmbSort.SelectedIndex == 1 ? "ORDER BY MinNextCheck ASC"
                         : cmbSort.SelectedIndex == 2 ? "ORDER BY MinNextCheck DESC"
                         : "ORDER BY v.VariantId";

            // Сложный запрос: получаем исполнения, считаем ближайшую поверку и число экземпляров
            var t = Db.Table($@"
                SELECT v.VariantId,
                       d.DeviceId,
                       d.Model,
                       c.CategoryName,
                       v.MeasurementRange,
                       v.AccuracyClass,
                       v.ThreadType,
                       v.StemLengthMm,
                       v.StemDiameterMm,
                       MIN(i.NextCheckDate) AS MinNextCheck,
                       DATEDIFF(day, CAST(SYSDATETIME() AS date), MIN(i.NextCheckDate)) AS DaysLeft,
                       COUNT(i.InstanceId) AS InstanceCount,
                       SUM(CASE WHEN i.NextCheckDate < CAST(SYSDATETIME() AS date) THEN 1 ELSE 0 END) AS OverdueCount
                FROM Variants v
                JOIN Devices d ON d.DeviceId = v.DeviceId
                JOIN Categories c ON c.CategoryId = d.CategoryId
                LEFT JOIN Instances i ON i.VariantId = v.VariantId
                WHERE (d.Model LIKE @s OR ISNULL(v.MeasurementRange, N'') LIKE @s OR ISNULL(v.ThreadType, N'') LIKE @s)
                  AND (@cat = 0 OR d.CategoryId = @cat)
                GROUP BY v.VariantId, d.DeviceId, d.Model, c.CategoryName,
                         v.MeasurementRange, v.AccuracyClass, v.ThreadType,
                         v.StemLengthMm, v.StemDiameterMm
                {order}",
                "@s", "%" + txtSearch.Text + "%",
                "@cat", Session.IsAuth ? (int)cmbCat.SelectedValue : 0);

            // Перерисовываем карточки
            pnlCatalog.Controls.Clear();
            foreach (DataRow r in t.Rows)
            {
                var card = new DeviceCard();
                card.Bind(r);
                card.Clicked += OpenDevice;
                pnlCatalog.Controls.Add(card);
            }

            btnRequest.Text = "Заявка (" + Session.RequestLines.Count + ")";
            pnlCatalog.Refresh(); // Принудительная перерисовка
        }

        // Переход в карточку исполнения (выбор экземпляра)
        private void OpenDevice(DataRow r)
        {
            if (!Session.IsAuth)
            {
                MessageBox.Show("Для создания заявки необходимо авторизоваться.", "Доступ запрещен", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var df = new DeviceForm(r))
            {
                df.ShowDialog();
            }

            LoadDevices(); // Перечитываем базу после закрытия карточки
            btnRequest.Text = "Заявка (" + Session.RequestLines.Count + ")";
        }
    }
}