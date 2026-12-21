using System.Data;
using System.Data.SQLite;

namespace ComPaymentsApp
{
    public partial class MainForm : Form
    {
        public MainForm()
        {
            InitializeComponent();
        }


        private DbHelper db = new DbHelper();

        private void LoadData()
        {
            dgvPayments.DataSource = db.GetPaymentsView();
            // Скрываем столбец с ID, он нужен только для программных целей
            dgvPayments.Columns["Id"].Visible = false;
        }

        //private void LoadPayments()
        //{
        //    using var con = Db.Open();
        //    using var da = new SqliteDataAdapter("""
        //SELECT p.Id, pr.Name AS Поставщик, t.Service AS Услуга,
        //       p.Month AS Месяц, p.Quantity AS Объём, t.Unit AS Ед,
        //       t.Price AS Тариф, p.Amount AS Сумма, p.PaidDate AS Оплачено
        //FROM Payments p
        //JOIN Tariffs t   ON t.Id = p.TariffId
        //JOIN Providers pr ON pr.Id = t.ProviderId
        //ORDER BY p.Month DESC
        //""", con);
        //    var table = new DataTable();
        //    da.Fill(table);
        //    grid.DataSource = table;          // grid — ваш DataGridView
        //    grid.Columns["Id"].Visible = false;
        //    grid.ReadOnly = true;             // редактирование только через форму
        //    grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        //}

    }
}
