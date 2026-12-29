using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace ComPaymentsApp
{
    public partial class OpeningBalanceForm : Form
    {
        private ComboBox cbApartment, cbService, cbProvider;
        private TextBox tbBalance;

        public OpeningBalanceForm()
        {
            Text = "Начальные остатки";
            Size = new Size(430, 260);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 2 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            void Row(string label, Control c)
            {
                layout.Controls.Add(new Label { Text = label, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, layout.RowCount);
                layout.Controls.Add(c, 1, layout.RowCount);
                layout.RowCount++;
            }

            cbApartment = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            cbProvider = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            cbService = new ComboBox { Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            tbBalance = new TextBox { Width = 150 };
            var lblHint = new Label { Text = "Долг — положительное число,\nпереплата — отрицательное.", Dock = DockStyle.Fill, AutoSize = false, Height = 40 };

            Row("Квартира:", cbApartment);
            Row("Услуга:", cbService);
            Row("Поставщик:", cbProvider);
            Row("Начальный остаток:", tbBalance);
            Row("Подсказка:", lblHint);

            var btnSave = new Button { Text = "Сохранить", DialogResult = DialogResult.OK };
            var btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            flow.Controls.Add(btnSave); flow.Controls.Add(btnCancel);
            layout.Controls.Add(flow, 1, layout.RowCount);

            Controls.Add(layout);
            AcceptButton = btnSave; CancelButton = btnCancel;

            cbApartment.DataSource = Db.Query("SELECT Id, Address FROM Apartments ORDER BY Address");
            cbApartment.DisplayMember = "Address"; cbApartment.ValueMember = "Id";
            cbService.DataSource = Db.Query("SELECT Id, Name FROM Services ORDER BY Name");
            cbService.DisplayMember = "Name"; cbService.ValueMember = "Id";
            cbProvider.DataSource = Db.Query("SELECT Id, Name FROM Providers ORDER BY Name");
            cbProvider.DisplayMember = "Name"; cbProvider.ValueMember = "Id";

            // Если остаток для этой тройки уже введён — показать его для правки
            cbApartment.SelectedIndexChanged += (s, e) => LoadExisting();
            cbService.SelectedIndexChanged += (s, e) => LoadExisting();
            cbProvider.SelectedIndexChanged += (s, e) => LoadExisting();

            btnSave.Click += BtnSave;
        }

        private void LoadExisting()
        {
            if (cbApartment.SelectedValue == null || cbService.SelectedValue == null ||
                cbProvider.SelectedValue == null) return;
            var v = Db.Scalar(@"SELECT Balance FROM OpeningBalances
                            WHERE ApartmentId=@ap AND ProviderId=@pr AND ServiceId=@s",
                new SQLiteParameter("@ap", cbApartment.SelectedValue),
                new SQLiteParameter("@pr", cbProvider.SelectedValue),
                new SQLiteParameter("@s", cbService.SelectedValue));
            if (v != null) tbBalance.Text = Convert.ToDecimal(v).ToString("0.####");
            else tbBalance.Text = "";
        }

        private void BtnSave(object sender, EventArgs e)
        {
            if (!decimal.TryParse(tbBalance.Text, out decimal bal))
            { MessageBox.Show("Введите число."); DialogResult = DialogResult.None; return; }

            // UPSERT: один остаток на тройку «квартира + услуга + поставщик»
            Db.Execute(@"INSERT INTO OpeningBalances (ApartmentId, ProviderId, ServiceId, Balance)
                     VALUES (@ap, @pr, @s, @b)
                     ON CONFLICT(ApartmentId, ProviderId, ServiceId) DO UPDATE SET Balance = @b",
                new SQLiteParameter("@ap", cbApartment.SelectedValue),
                new SQLiteParameter("@pr", cbProvider.SelectedValue),
                new SQLiteParameter("@s", cbService.SelectedValue),
                new SQLiteParameter("@b", bal));
        }
    }
}
