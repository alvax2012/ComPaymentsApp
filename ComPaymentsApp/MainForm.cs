using ComPaymentsApp;
using System.Data;
using System.Data.SQLite;
using System.Reflection;
//using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;

namespace ComPaymentsApp
{
    
    public partial class MainForm : Form
    {
        //private DbHelper db = new DbHelper();
        private ComboBox cbApartment;
        private DataGridView grid;
        private DataTable payments;

        private bool _loading;

        //object selected;
        //DataTable apartments;

        public MainForm()
        {
            InitializeComponent();

            Text = "Учёт коммунальных платежей";
            Size = new System.Drawing.Size(900, 560);


            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(5) };
            top.Controls.Add(new Label { Text = "Квартира:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
            cbApartment = new ComboBox { Width = 260, DropDownStyle = ComboBoxStyle.DropDownList };
            cbApartment.SelectedIndexChanged += (s, e) => LoadData();
            top.Controls.Add(cbApartment);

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
                Height = 60,
                FlowDirection = FlowDirection.LeftToRight
            };

            var btnAdd = new Button { Text = "Добавить", Width = 100 };
            var btnDel = new Button { Text = "Удалить", Width = 100 };
            var btnDict = new Button { Text = "Справочники", Width = 110 };
            var btnReport = new Button { Text = "Отчёт", Width = 100 };

            var btnReadings = new Button { Text = "Показания", Width = 100 };

            var btnPay = new Button { Text = "Оплата", Width = 90 };
            
            var btnDebts = new Button { Text = "Задолженность", Width = 130 };

            var btnPivot = new Button { Text = "Сводный отчёт", Width = 130 };

            var btnPivot2 = new Button { Text = "Отчёт по услугам", Width = 140 };

            var btnOB = new Button { Text = "Нач. остатки", Width = 120 };
            
           


            btnAdd.Click += (s, e) => {
                //using (var f = new EditPaymentForm(null)) if (f.ShowDialog() == DialogResult.OK) LoadData();

                object currentApartment = cbApartment.SelectedValue;
                using (var f = new EditPaymentForm(null, currentApartment as int?))
                    if (f.ShowDialog() == DialogResult.OK) LoadData();
            };
            btnDel.Click += BtnDelete;
            btnDict.Click += (s, e) => {
                new DictionariesForm().ShowDialog(); LoadData();
            };

            btnReport.Click += (s, e) => new ReportForm().ShowDialog();
            btnReadings.Click += (s, e) => new ReadingsForm().ShowDialog();

            //btnPay.Click += (s, e) => new PaymentForm().ShowDialog();
            btnPay.Click += (s, e) =>
            {
                using (var f = new PaymentForm())
                    if (f.ShowDialog() == DialogResult.OK) LoadData();
            };


            btnDebts.Click += (s, e) => new DebtsForm().ShowDialog();

            btnPivot.Click += (s, e) => new PivotReportForm().ShowDialog();
            btnPivot2.Click += (s, e) => new PivotReportForm2().ShowDialog();
            btnOB.Click += (s, e) => new OpeningBalanceForm().ShowDialog();

            grid.CellDoubleClick += Grid_CellDoubleClick;

            

            buttons.Controls.AddRange(new Control[] { btnAdd, btnDel, btnDict, btnReport });
            Controls.Add(grid);
            Controls.Add(top);
            Controls.Add(buttons);
            buttons.Controls.Add(btnPay);
            buttons.Controls.Add(btnDebts);
            buttons.Controls.Add(btnReadings);
            buttons.Controls.Add(btnPivot);
            buttons.Controls.Add(btnPivot2);
            buttons.Controls.Add(btnOB);


            Load += (s, e) => LoadData();

        }

           
        
        
        private void LoadData()
        {

            if (_loading) return;
            _loading = true;

            try
            {
                object selected = cbApartment.SelectedValue;
                DataTable apartments = Db.Query("SELECT 0 AS Id, '<Все квартиры>' AS Address UNION SELECT Id, Address FROM Apartments ORDER BY Id");

                //// Список квартир для фильтра (сохраняем текущий выбор)

                //object selected = cbApartment.SelectedValue;
                //var apartments = Db.Query("SELECT 0 AS Id, '<Все квартиры>' AS Address UNION SELECT Id, Address FROM Apartments ORDER BY Id");

                // ГЛАВНОЕ: объявляем первичный ключ, иначе Rows.Find не работает
                apartments.PrimaryKey = new DataColumn[] { apartments.Columns["Id"] };

                cbApartment.DataSource = apartments;
                cbApartment.DisplayMember = "Address";
                cbApartment.ValueMember = "Id";

                if (selected != null && apartments.Rows.Find(selected) != null)
                    cbApartment.SelectedValue = selected;   // значения нет в списке — комбобокс молча сбросится
                else
                    cbApartment.SelectedIndex = 0;

                // ... дальше фильтрация платежей как раньше



                

                // Платежи с учётом фильтра
                string where = "";
                if (cbApartment.SelectedValue != null && Convert.ToInt64(cbApartment.SelectedValue) > 0)
                    where = "WHERE p.ApartmentId = @ap";

                

                payments = Db.Query($@"
                SELECT p.Id, p.PayDate, ap.Address AS Квартира,
                       pr.Name AS Поставщик, s.Name AS Услуга,
                       p.Quantity, p.Sum, p.Comment,
                       p.Period, p.ServiceId, p.ProviderId
                FROM Payments p
                JOIN Apartments ap ON ap.Id = p.ApartmentId
                JOIN Providers pr ON pr.Id = p.ProviderId
                JOIN Services  s  ON s.Id  = p.ServiceId
                {where}
                ORDER BY p.PayDate DESC",
                new SQLiteParameter("@ap", Convert.ToInt64(cbApartment.SelectedValue)));

                grid.DataSource = payments;
                grid.Columns["Id"].Visible = false;
                grid.Columns["Period"].Visible = false;
                grid.Columns["ServiceId"].Visible = false;
                grid.Columns["ProviderId"].Visible = false;
                grid.Columns["PayDate"].HeaderText = "Дата";
                grid.Columns["Quantity"].HeaderText = "Объём";
                grid.Columns["Sum"].HeaderText = "Сумма";
                grid.Columns["Comment"].HeaderText = "Примечание";

                ColorizePaidRows();
            }

            finally { _loading = false; }

        }

        private void ColorizePaidRows()
        {
            //if (payments == null || payments.Rows.Count == 0) return;
            //long apId = Convert.ToInt64(cbApartment.SelectedValue);

            //// Набор полностью оплаченных периодов по текущей квартире
            //var paidSet = new HashSet<string>();
            //var dtPaid = Db.Query(@"
            //SELECT p.ServiceId, p.ProviderId, p.Period
            //FROM Payments p
            //GROUP BY p.ServiceId, p.ProviderId, p.Period
            //HAVING SUM(p.Sum) <= (
            //    SELECT COALESCE(SUM(pm.Sum), 0) FROM PaymentsMade pm
            //    WHERE pm.ServiceId   = p.ServiceId
            //      AND pm.PayDate LIKE p.Period || '%')");


            ////var dtPaid = Db.Query(@"
            ////SELECT p.ServiceId, p.ProviderId, p.Period
            ////FROM Payments p
            ////WHERE p.ApartmentId = @ap
            ////GROUP BY p.ServiceId, p.ProviderId, p.Period
            ////HAVING SUM(p.Sum) <= (
            ////    SELECT COALESCE(SUM(pm.Sum), 0) FROM PaymentsMade pm
            ////    WHERE pm.ApartmentId = @ap
            ////      AND pm.ServiceId   = p.ServiceId
            ////      AND pm.PayDate LIKE p.Period || '%')",
            ////new SQLiteParameter("@ap", apId));

            //foreach (DataRow r in dtPaid.Rows)
            //    paidSet.Add(r["ServiceId"] + "|" + r["ProviderId"] + "|" + r["Period"]);

            //var green = Color.FromArgb(212, 237, 218);   // мягкий зелёный
            //foreach (DataGridViewRow row in grid.Rows)
            //{
            //    if (row.IsNewRow) continue;
            //    string key = Convert.ToInt64(row.Cells["ServiceId"].Value) + "|" +
            //                 Convert.ToInt64(row.Cells["ProviderId"].Value) + "|" +
            //                 row.Cells["Period"].Value.ToString();
            //    row.DefaultCellStyle.BackColor = paidSet.Contains(key) ? green : Color.White;
            //}


            if (payments == null || payments.Rows.Count == 0) return;

            //Набор полностью оплаченных периодов по ВСЕМ квартирам(без фильтра по квартире)
            var paidSet = new HashSet<string>();
            var dtPaid = Db.Query(@"
            SELECT p.ApartmentId, p.ServiceId, p.ProviderId, p.Period
            FROM Payments p
            GROUP BY p.ApartmentId, p.ServiceId, p.ProviderId, p.Period
            HAVING SUM(p.Sum)
            + COALESCE((SELECT ob.Balance FROM OpeningBalances ob
                   WHERE ob.ApartmentId = p.ApartmentId
                     AND ob.ServiceId   = p.ServiceId
                     AND ob.ProviderId  = p.ProviderId), 0)
            <= (SELECT COALESCE(SUM(pm.Sum), 0) FROM PaymentsMade pm
             WHERE pm.ApartmentId = p.ApartmentId
             AND pm.ServiceId   = p.ServiceId
             AND pm.PayDate LIKE p.Period || '%')");

            foreach (DataRow r in dtPaid.Rows)
                paidSet.Add(r["ApartmentId"] + "|" + r["ServiceId"] + "|" +
                            r["ProviderId"] + "|" + r["Period"]);

            var green = Color.FromArgb(212, 237, 218);
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow) continue;
                string key = Convert.ToInt64(row.Cells["ServiceId"].Value) + "|" +
                             Convert.ToInt64(row.Cells["ProviderId"].Value) + "|" +
                             row.Cells["Period"].Value.ToString();
                row.DefaultCellStyle.BackColor = paidSet.Contains(key) ? green : Color.White;
            }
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
                
        private void cbApartment_SelectedIndexChanged(object sender, EventArgs e)
        {
            //switch (cbApartment.SelectedIndex)
            //{
            //    case -1:
            //        break;
            //    case 0:
            //        LoadData();
            //        break;

            //    default:
            //        //if (selected != null && apartments.Rows.Find(selected) != null) cbApartment.SelectedValue = selected;

            //        // Платежи с учётом фильтра
            //LoadData();

            //        break;
            //}

        }

    }
}
