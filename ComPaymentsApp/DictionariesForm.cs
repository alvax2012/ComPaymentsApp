using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace ComPaymentsApp
{
    using System;
    using System.Data;
    using System.Data.SQLite;
    using System.Windows.Forms;

    public partial class DictionariesForm : Form
    {
        private TabControl tabs;
        private DataGridView gridProviders, gridServices, gridTariffs, gridApartments;
        private DataGridView gridAccounts, gridMeters;
        private BindingSource bsAccounts = new BindingSource(), bsMeters = new BindingSource();
        private SQLiteCommandBuilder cbAcc, cbM;
        private BindingSource bsProviders = new BindingSource();
        private BindingSource bsServices = new BindingSource();
        private BindingSource bsTariffs = new BindingSource();
        private SQLiteCommandBuilder cbP, cbS, cbT;


        
        private BindingSource bsApartments = new BindingSource();
        private SQLiteCommandBuilder cbA;

        public DictionariesForm()
        {
            Text = "Справочники";
            Size = new System.Drawing.Size(700, 450);
            StartPosition = FormStartPosition.CenterParent;

            tabs = new TabControl { Dock = DockStyle.Fill };
            var panel = new Panel { Dock = DockStyle.Bottom, Height = 40 };
            var btnSave = new Button { Text = "Сохранить изменения", Width = 170 };
            btnSave.Click += (s, e) => SaveAll();
            panel.Controls.Add(btnSave);


            var btnAddTariff = new Button { Text = "Добавить тариф", Dock = DockStyle.Top, Height = 20 };
            btnAddTariff.Click += BtnAddTariff;
            var tariffPage = new TabPage("Тарифы");
           
            tariffPage.Controls.Add(btnAddTariff);

            

            gridProviders = MakeGrid(bsProviders);
            gridServices = MakeGrid(bsServices);
            gridTariffs = MakeGrid(bsTariffs);
            gridApartments = MakeGrid(bsApartments);
            gridAccounts = MakeGrid(bsAccounts);
            gridMeters = MakeGrid(bsMeters);

            gridTariffs.ReadOnly = true;
            gridTariffs.AllowUserToAddRows = false;
            gridTariffs.AllowUserToDeleteRows = false;
            gridTariffs.EditMode = DataGridViewEditMode.EditProgrammatically;
            gridTariffs.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridTariffs.CellDoubleClick += GridTariffs_CellDoubleClick;

            tariffPage.Controls.Add(gridTariffs);

            tabs.TabPages.Add(new TabPage("Поставщики") { Controls = { gridProviders } });
            tabs.TabPages.Add(new TabPage("Услуги") { Controls = { gridServices } });

            //tabs.TabPages.Add(new TabPage("Тарифы") { Controls = { gridTariffs } });
            tabs.TabPages.Add(tariffPage);

            tabs.TabPages.Add(new TabPage("Квартиры") { Controls = { gridApartments } });
            tabs.TabPages.Add(new TabPage("Лицевые счёта") { Controls = { gridAccounts } });
            tabs.TabPages.Add(new TabPage("Счётчики") { Controls = { gridMeters } });
            

            Controls.Add(tabs);
            Controls.Add(panel);
            Load += (s, e) => LoadAll();

            
        }

        private DataGridView MakeGrid(BindingSource bs)
        {
            var g = new DataGridView { Dock = DockStyle.Fill, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            g.DataSource = bs;
            g.DataError += (s, e) => e.ThrowException = false; // гасим всплывающие ошибки привязки
            return g;
        }

        private void LoadAll()
        {
            var c = new SQLiteConnection("Data Source=utilities.db;Version=3;Foreign Keys=True;");
            c.Open();

            bsProviders.DataSource = null;
            var dtP = new DataTable();
            new SQLiteDataAdapter("SELECT * FROM Providers", c).Fill(dtP);
            bsProviders.DataSource = dtP;
            cbP = new SQLiteCommandBuilder(new SQLiteDataAdapter("SELECT * FROM Providers", c));

            var dtS = new DataTable();
            new SQLiteDataAdapter("SELECT * FROM Services", c).Fill(dtS);
            bsServices.DataSource = dtS;
            cbS = new SQLiteCommandBuilder(new SQLiteDataAdapter("SELECT * FROM Services", c));


            //var dtT = new DataTable();
            //new SQLiteDataAdapter("SELECT * FROM Tariffs", c).Fill(dtT);
            //bsTariffs.DataSource = dtT;
            //cbT = new SQLiteCommandBuilder(new SQLiteDataAdapter("SELECT * FROM Tariffs", c));

            var dtT = new DataTable();
            new SQLiteDataAdapter(@"
                SELECT t.Id, pr.Name AS Поставщик, s.Name AS Услуга,
                       t.Price AS [Цена], t.ValidFrom AS [Действует с]
                FROM Tariffs t
                JOIN Providers pr ON pr.Id = t.ProviderId
                JOIN Services s ON s.Id = t.ServiceId
                ORDER BY s.Name, t.ValidFrom DESC", c).Fill(dtT);
             bsTariffs.DataSource = dtT;
            if (gridTariffs.Columns.Contains("Id"))
                gridTariffs.Columns["Id"].Visible = false;


            var dtA = new DataTable();
            new SQLiteDataAdapter("SELECT * FROM Apartments", c).Fill(dtA);
            bsApartments.DataSource = dtA;
            cbA = new SQLiteCommandBuilder(new SQLiteDataAdapter("SELECT * FROM Apartments", c));
                                 


            var dtAcc = new DataTable();
            new SQLiteDataAdapter(@"
                SELECT a.Id, ap.Address AS Квартира, pr.Name AS Поставщик,
                       s.Name AS Услуга, a.AccountNumber AS [Лицевой счёт]
                FROM Accounts a
                JOIN Apartments ap ON ap.Id = a.ApartmentId
                JOIN Providers pr ON pr.Id = a.ProviderId
                JOIN Services s ON s.Id = a.ServiceId", c).Fill(dtAcc);
            bsAccounts.DataSource = dtAcc;
            cbAcc = new SQLiteCommandBuilder(new SQLiteDataAdapter("SELECT * FROM Accounts", c));

            var dtM = new DataTable();
            new SQLiteDataAdapter(@"
                SELECT m.Id, ap.Address AS Квартира, s.Name AS Услуга,
                       m.MeterNumber AS [№ счётчика], m.InstallDate AS [Установлен],
                       m.InitialValue AS [Начальное показание], m.IsActive AS [Действует]
                FROM Meters m
                JOIN Apartments ap ON ap.Id = m.ApartmentId
                JOIN Services s ON s.Id = m.ServiceId", c).Fill(dtM);
            bsMeters.DataSource = dtM;
            cbM = new SQLiteCommandBuilder(new SQLiteDataAdapter("SELECT * FROM Meters", c));

            c.Close();

            

        }

        private void SaveAll()
        {
            try
            {
                SaveTable((DataTable)bsProviders.DataSource, "SELECT * FROM Providers", cbP);
                SaveTable((DataTable)bsServices.DataSource, "SELECT * FROM Services", cbS);
                //SaveTable((DataTable)bsTariffs.DataSource, "SELECT * FROM Tariffs", cbT);
                SaveTable((DataTable)bsApartments.DataSource, "SELECT * FROM Apartments", cbA);


                SaveTable((DataTable)bsAccounts.DataSource, "SELECT * FROM Accounts", cbAcc);
                SaveTable((DataTable)bsMeters.DataSource, "SELECT * FROM Meters", cbM);
                MessageBox.Show("Сохранено.");
            }
            catch (Exception ex) { MessageBox.Show("Ошибка сохранения: " + ex.Message); }
        }

        private void SaveTable(DataTable dt, string sql, SQLiteCommandBuilder builder)
        {
            using (var conn = new SQLiteConnection("Data Source=utilities.db;Version=3;Foreign Keys=True;"))
            using (var adapter = new SQLiteDataAdapter(sql, conn))
            {
                adapter.InsertCommand = builder.GetInsertCommand();
                adapter.UpdateCommand = builder.GetUpdateCommand();
                adapter.DeleteCommand = builder.GetDeleteCommand();
                adapter.Update(dt);
            }
        }

        private void GridTariffs_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            int id = Convert.ToInt32(gridTariffs.Rows[e.RowIndex].Cells["Id"].Value);
            using (var f = new TariffEditForm(id))
                if (f.ShowDialog() == DialogResult.OK) ReloadTariffs();
        }

        // Для добавления — кнопка прямо на вкладке «Тарифы»
        private void BtnAddTariff(object sender, EventArgs e)
        {
            using (var f = new TariffEditForm(null))
                if (f.ShowDialog() == DialogResult.OK) ReloadTariffs();
        }

        private void ReloadTariffs()
        {
            var dt = Db.Query(@"
                SELECT t.Id, pr.Name AS Поставщик, s.Name AS Услуга,
                       t.Price AS [Цена], t.ValidFrom AS [Действует с]
                FROM Tariffs t
                JOIN Providers pr ON pr.Id = t.ProviderId
                JOIN Services s ON s.Id = t.ServiceId
                ORDER BY s.Name, t.ValidFrom DESC");
            bsTariffs.DataSource = dt;
        }
    }

}
