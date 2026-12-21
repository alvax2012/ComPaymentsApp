using ComPaymentsApp;
using System.Data;
using System.Data.SQLite;
using System.Reflection;

namespace ComPaymentsApp
{
    
    public partial class MainForm : Form
    {
        //private DbHelper db = new DbHelper();

        private DataGridView grid;
        private DataTable payments;
        public MainForm()
        {
            InitializeComponent();

            Text = "Учёт коммунальных платежей";
            Size = new System.Drawing.Size(900, 560);

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 40,
                FlowDirection = FlowDirection.LeftToRight
            };

            var btnAdd = new Button { Text = "Добавить", Width = 100 };
            var btnDel = new Button { Text = "Удалить", Width = 100 };
            var btnDict = new Button { Text = "Справочники", Width = 110 };
            var btnReport = new Button { Text = "Отчёт", Width = 100 };

            btnAdd.Click += (s, e) => {
                using (var f = new EditPaymentForm(null)) if (f.ShowDialog() == DialogResult.OK) LoadData();
            };
            btnDel.Click += BtnDelete;
            btnDict.Click += (s, e) => {
                new DictionariesForm().ShowDialog(); LoadData();
            };
            btnReport.Click += (s, e) => new ReportForm().ShowDialog();

            grid.CellDoubleClick += Grid_CellDoubleClick;

            buttons.Controls.AddRange(new Control[] { btnAdd, btnDel, btnDict, btnReport });
            Controls.Add(grid);
            Controls.Add(buttons);
            Load += (s, e) => LoadData();
        }

           
        
        
        private void LoadData()
        {
            payments = Db.Query(@"
            SELECT p.Id, p.PayDate, pr.Name AS Поставщик, s.Name AS Услуга,
            p.Quantity, p.Sum, p.Comment
            FROM Payments p
            JOIN Providers pr ON pr.Id = p.ProviderId
            JOIN Services  s  ON s.Id  = p.ServiceId
            ORDER BY p.PayDate DESC");
            grid.DataSource = payments;
            grid.Columns["Id"].Visible = false;
            grid.Columns["PayDate"].HeaderText = "Дата";
            grid.Columns["Quantity"].HeaderText = "Объём";
            grid.Columns["Sum"].HeaderText = "Сумма";
            grid.Columns["Comment"].HeaderText = "Примечание";
}

        private void Grid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            int id = Convert.ToInt32(grid.Rows[e.RowIndex].Cells["Id"].Value);
            using (var f = new EditPaymentForm(id))
                if (f.ShowDialog() == DialogResult.OK) LoadData();
        }

        private void BtnDelete(object sender, EventArgs e)
        {
            if (grid.CurrentRow == null) return;
            int id = Convert.ToInt32(grid.CurrentRow.Cells["Id"].Value);
            if (MessageBox.Show("Удалить выбранную запись?", "Подтверждение",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                Db.Execute("DELETE FROM Payments WHERE Id = @id", new SQLiteParameter("@id", id));
                LoadData();
            }
        }

      
    }
}
