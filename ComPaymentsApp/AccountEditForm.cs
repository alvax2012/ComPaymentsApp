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
    public partial class AccountEditForm : Form
    {
        private int? accountId;
        private ComboBox cbApartment, cbProvider, cbService;
        private TextBox tbNumber;

        public AccountEditForm(int? id)
        {
            accountId = id;
            Text = id == null ? "Новый лицевой счёт" : "Редактирование лицевого счёта";
            Size = new Size(430, 260);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 2 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            void Row(string label, Control c)
            {
                layout.Controls.Add(new Label { Text = label, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill }, 0, layout.RowCount);
                layout.Controls.Add(c, 1, layout.RowCount);
                layout.RowCount++;
            }

            cbApartment = new ComboBox { Width = 230, DropDownStyle = ComboBoxStyle.DropDownList };
            cbProvider = new ComboBox { Width = 230, DropDownStyle = ComboBoxStyle.DropDownList };
            cbService = new ComboBox { Width = 230, DropDownStyle = ComboBoxStyle.DropDownList };
            tbNumber = new TextBox { Width = 230 };

            Row("Квартира:", cbApartment);
            Row("Поставщик:", cbProvider);
            Row("Услуга:", cbService);
            Row("Лицевой счёт:", tbNumber);

            var btnSave = new Button { Text = "Сохранить", DialogResult = DialogResult.OK };
            var btnCancel = new Button { Text = "Отмена", DialogResult = DialogResult.Cancel };
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            flow.Controls.Add(btnSave); flow.Controls.Add(btnCancel);
            layout.Controls.Add(flow, 1, layout.RowCount);

            Controls.Add(layout);
            AcceptButton = btnSave; CancelButton = btnCancel;

            cbApartment.DataSource = Db.Query("SELECT Id, Address FROM Apartments ORDER BY Address");
            cbApartment.DisplayMember = "Address"; cbApartment.ValueMember = "Id";
            cbProvider.DataSource = Db.Query("SELECT Id, Name FROM Providers ORDER BY Name");
            cbProvider.DisplayMember = "Name"; cbProvider.ValueMember = "Id";
            cbService.DataSource = Db.Query("SELECT Id, Name FROM Services ORDER BY Name");
            cbService.DisplayMember = "Name"; cbService.ValueMember = "Id";

            if (accountId != null) LoadData();
            btnSave.Click += BtnSave;
        }

        private void LoadData()
        {
            var row = Db.Query("SELECT * FROM Accounts WHERE Id = @id",
                new SQLiteParameter("@id", accountId)).Rows[0];
            cbApartment.SelectedValue = Convert.ToInt64(row["ApartmentId"]);
            cbProvider.SelectedValue = Convert.ToInt64(row["ProviderId"]);
            cbService.SelectedValue = Convert.ToInt64(row["ServiceId"]);
            tbNumber.Text = row["AccountNumber"].ToString();
        }

        private void BtnSave(object sender, EventArgs e)
        {
            if (cbApartment.SelectedValue == null || cbProvider.SelectedValue == null ||
                cbService.SelectedValue == null || string.IsNullOrWhiteSpace(tbNumber.Text))
            {
                MessageBox.Show("Заполните все поля."); DialogResult = DialogResult.None; return;
            }

            // Один счёт на тройку «квартира + поставщик + услуга»
            var dup = Db.Scalar(@"
            SELECT COUNT(*) FROM Accounts
            WHERE ApartmentId = @ap AND ProviderId = @pr AND ServiceId = @s AND Id <> @id",
                new SQLiteParameter("@ap", cbApartment.SelectedValue),
                new SQLiteParameter("@pr", cbProvider.SelectedValue),
                new SQLiteParameter("@s", cbService.SelectedValue),
                new SQLiteParameter("@id", accountId ?? (object)0));
            if (Convert.ToInt64(dup) > 0)
            {
                MessageBox.Show("Лицевой счёт для этой комбинации «квартира + поставщик + услуга» уже есть.");
                DialogResult = DialogResult.None; return;
            }

            if (accountId == null)
                Db.Execute(@"INSERT INTO Accounts (ApartmentId, ProviderId, ServiceId, AccountNumber)
                         VALUES (@ap, @pr, @s, @n)",
                    new SQLiteParameter("@ap", cbApartment.SelectedValue),
                    new SQLiteParameter("@pr", cbProvider.SelectedValue),
                    new SQLiteParameter("@s", cbService.SelectedValue),
                    new SQLiteParameter("@n", tbNumber.Text.Trim()));
            else
                Db.Execute(@"UPDATE Accounts SET ApartmentId = @ap, ProviderId = @pr,
                         ServiceId = @s, AccountNumber = @n WHERE Id = @id",
                    new SQLiteParameter("@ap", cbApartment.SelectedValue),
                    new SQLiteParameter("@pr", cbProvider.SelectedValue),
                    new SQLiteParameter("@s", cbService.SelectedValue),
                    new SQLiteParameter("@n", tbNumber.Text.Trim()),
                    new SQLiteParameter("@id", accountId));
        }
    }
}
