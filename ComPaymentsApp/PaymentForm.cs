
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using System.Data.SQLite;

namespace ComPaymentsApp
{
    public partial class PaymentForm : Form
    {
        private ComboBox cbApartment, cbService;
        private TextBox tbSum, tbComment;
        private Label lblBalance;

        public PaymentForm()
        {
            Text = "Приём оплаты";
            Size = new Size(420, 300);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 2 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            void Row(string label, Control c)
            {
                layout.Controls.Add(new Label { Text = label, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, layout.RowCount);
                layout.Controls.Add(c, 1, layout.RowCount);
                layout.RowCount++;
            }

            cbApartment = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            cbService = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            tbSum = new TextBox { Width = 150 };
            tbComment = new TextBox { Dock = DockStyle.Fill };
            lblBalance = new Label { Dock = DockStyle.Fill, Font = new Font(Font, FontStyle.Bold) };

            Row("Квартира:", cbApartment);
            Row("Услуга:", cbService);
            Row("Сумма оплаты:", tbSum);
            Row("Примечание:", tbComment);
            Row("Остаток по счёту:", lblBalance);

            var btnSave = new Button { Text = "Принять", DialogResult = DialogResult.OK };
            var btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            flow.Controls.Add(btnSave);
            flow.Controls.Add(btnCancel);
            layout.Controls.Add(flow, 1, layout.RowCount);

            Controls.Add(layout);
            AcceptButton = btnSave;
            CancelButton = btnCancel;

            LoadApartments();
            cbApartment.SelectedIndexChanged += (s, e) => { LoadServices(); ShowBalance(); };
            cbService.SelectedIndexChanged += (s, e) => ShowBalance();
            btnSave.Click += BtnSave;
        }

        private void LoadApartments()
        {
            cbApartment.DataSource = Db.Query("SELECT Id, Address FROM Apartments ORDER BY Address");
            cbApartment.DisplayMember = "Address"; cbApartment.ValueMember = "Id";
        }

        private void LoadServices()
        {
            if (cbApartment.SelectedValue == null) return;
            cbService.DataSource = Db.Query(@"
            SELECT DISTINCT s.Id, s.Name FROM Services s
            JOIN Payments p ON p.ServiceId = s.Id
            WHERE p.ApartmentId = @ap
            UNION SELECT 0, '<Все услуги>'", new SQLiteParameter("@ap", cbApartment.SelectedValue));
            cbService.DisplayMember = "Name"; cbService.ValueMember = "Id";
            cbService.SelectedIndex = cbService.Items.Count - 1; // по умолчанию — все услуги
        }

        // Остаток = все начисления − все оплаты по счёту
        private void ShowBalance()
        {
            if (cbApartment.SelectedValue == null) return;
            string whereService = "";
            if (cbService.SelectedValue is long sid && sid > 0)
                whereService = " AND ServiceId = @s";

            //var bal = Db.Scalar($@"
            //SELECT (SELECT COALESCE(SUM(Sum),0) FROM Payments WHERE ApartmentId = @ap {whereService})
            //     - (SELECT COALESCE(SUM(Sum),0) FROM PaymentsMade WHERE ApartmentId = @ap {whereService})",
            //    new SQLiteParameter("@ap", cbApartment.SelectedValue),
            //    new SQLiteParameter("@s", cbService.SelectedValue ?? 0L));

            var bal = Db.Scalar($@"
            SELECT (SELECT COALESCE(Balance, 0) FROM OpeningBalances
                    WHERE ApartmentId = @ap AND ServiceId = @s)
                 + (SELECT COALESCE(SUM(Sum), 0) FROM Payments WHERE ApartmentId = @ap {whereService})
                 - (SELECT COALESCE(SUM(Sum), 0) FROM PaymentsMade WHERE ApartmentId = @ap {whereService})",
            new SQLiteParameter("@ap", cbApartment.SelectedValue),
            new SQLiteParameter("@s", cbService.SelectedValue));

            //decimal b = Convert.ToDecimal(bal ?? 0);
            //lblBalance.Text = b > 0 ? "Долг: " + b.ToString("N2") + " руб."
            //                : b < 0 ? "Переплата: " + Math.Abs(b).ToString("N2") + " руб."
            //                : "Расчёты закрыты";
        }

        private void BtnSave(object sender, EventArgs e)
        {
            
            if (cbApartment.SelectedValue == null || !decimal.TryParse(tbSum.Text, out decimal sum) || sum <= 0)
            {
                MessageBox.Show("Выберите квартиру и укажите сумму."); DialogResult = DialogResult.None; return;
            }
            bool allServices = !(cbService.SelectedValue is long sid && sid > 0);
            if (allServices)
            {
                MessageBox.Show("Выберите конкретную услугу — оплата привязывается к лицевому счёту услуги.");
                DialogResult = DialogResult.None; return;
            }

            // Поставщика берём того, по которому были начисления
            var provider = Db.Scalar(@"SELECT ProviderId FROM Payments WHERE ApartmentId=@ap AND ServiceId=@s
                                   ORDER BY Id DESC LIMIT 1",
                new SQLiteParameter("@ap", cbApartment.SelectedValue),
                new SQLiteParameter("@s", cbService.SelectedValue));  //редактировал
            if (provider == null) { MessageBox.Show("Нет начислений по этой услуге."); DialogResult = DialogResult.None; return; }

            Db.Execute(@"INSERT INTO PaymentsMade (PayDate, ApartmentId, ProviderId, ServiceId, Sum, Comment)
                     VALUES (@d, @ap, @pr, @s, @sum, @c)",
                new SQLiteParameter("@d", DateTime.Today.ToString("yyyy-MM-dd")),
                new SQLiteParameter("@ap", cbApartment.SelectedValue),
                new SQLiteParameter("@pr", provider),
                new SQLiteParameter("@s", cbService.SelectedValue),
                new SQLiteParameter("@sum", sum),
                new SQLiteParameter("@c", tbComment.Text));  //редактировал
        }
    }
}
