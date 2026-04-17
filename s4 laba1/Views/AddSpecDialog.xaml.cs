using System.Collections.ObjectModel;
using System.Windows;
using SpecApp.Services;

namespace SpecApp.Views
{
    public partial class AddSpecDialog : Window
    {
        private Database _db;
        private int _parentOffset;
        public ObservableCollection<ComponentViewModel> Components { get; } = new ObservableCollection<ComponentViewModel>();
        public ComponentViewModel SelectedChild { get; set; }
        public ushort Quantity { get; set; }

        public AddSpecDialog(Database db, int parentOffset)
        {
            InitializeComponent();
            _db = db;
            _parentOffset = parentOffset;
            LoadComponents();
            ChildCombo.ItemsSource = Components;
        }

        private void LoadComponents()
        {
            int cur = _db.ItemsHeader.PointerToFirstRecord;
            while (cur != -1)
            {
                var rec = _db.ReadItemRecord(cur);
                if (rec.Deleted == 0 && cur != _parentOffset)
                {
                    string type = (rec.PointerToSpecRecord == -1) ? "Деталь" : "Узел";
                    Components.Add(new ComponentViewModel { Name = rec.Data, Type = type, Offset = cur });
                }
                cur = rec.PointerToNextRecord;
            }
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (ChildCombo.SelectedItem == null) { MessageBox.Show("Выберите комплектующее"); return; }
            if (!ushort.TryParse(QuantityBox.Text, out ushort qty)) { MessageBox.Show("Некорректное количество"); return; }
            SelectedChild = (ComponentViewModel)ChildCombo.SelectedItem;
            Quantity = qty;
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}