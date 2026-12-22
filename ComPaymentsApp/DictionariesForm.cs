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
        private DataGridView gridProviders, gridServices, gridTariffs;
        private BindingSource bsProviders = new BindingSource();
        private BindingSource bsServices = new BindingSource();
        private BindingSource bsTariffs = new BindingSource();
        private SQLiteCommandBuilder cbP, cbS, cbT;


        private DataGridView gridApartments;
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

            gridProviders = MakeGrid(bsProviders);
            gridServices = MakeGrid(bsServices);
            gridTariffs = MakeGrid(bsTariffs);

            tabs.TabPages.Add(new TabPage("Поставщики") { Controls = { gridProviders } });
            tabs.TabPages.Add(new TabPage("Услуги") { Controls = { gridServices } });
            tabs.TabPages.Add(new TabPage("Тарифы") { Controls = { gridTariffs } });

            Controls.Add(tabs);
            Controls.Add(panel);
            Load += (s, e) => LoadAll();


            gridApartments = MakeGrid(bsApartments);
            tabs.TabPages.Add(new TabPage("Квартиры") { Controls = { gridApartments } });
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

            var dtT = new DataTable();
            new SQLiteDataAdapter("SELECT * FROM Tariffs", c).Fill(dtT);
            bsTariffs.DataSource = dtT;
            cbT = new SQLiteCommandBuilder(new SQLiteDataAdapter("SELECT * FROM Tariffs", c));
            c.Close();

            var dtA = new DataTable();
            new SQLiteDataAdapter("SELECT * FROM Apartments", c).Fill(dtA);
            bsApartments.DataSource = dtA;
            cbA = new SQLiteCommandBuilder(new SQLiteDataAdapter("SELECT * FROM Apartments", c));

        }

        private void SaveAll()
        {
            try
            {
                SaveTable((DataTable)bsProviders.DataSource, "SELECT * FROM Providers", cbP);
                SaveTable((DataTable)bsServices.DataSource, "SELECT * FROM Services", cbS);
                SaveTable((DataTable)bsTariffs.DataSource, "SELECT * FROM Tariffs", cbT);
                SaveTable((DataTable)bsApartments.DataSource, "SELECT * FROM Apartments", cbA);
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
    }

}
