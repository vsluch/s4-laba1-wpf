using SpecApp.Models;
using SpecApp.Services;
using System.Runtime.ConstrainedExecution;
using System.Windows;
using System.Windows.Controls;

namespace SpecApp.Views
{
    public partial class SpecificationWindow : Window
    {
        private Database _db;
        private int _currentComponentOffset = -1;

        public SpecificationWindow(Database db)
        {
            InitializeComponent();
            _db = db;
        }

        private void Find_Click(object sender, RoutedEventArgs e)
        {
            string name = SearchBox.Text.Trim();
            if (string.IsNullOrEmpty(name)) return;

            int off = _db.FindItemByName(name);
            if (off == -1)
            {
                MessageBox.Show("Компонент не найден");
                return;
            }
            _currentComponentOffset = off;
            BuildSpecTree(off);
        }


        private void BuildSpecTree(int componentOffset)
        {
            SpecTree.Items.Clear();
            var rec = _db.ReadItemRecord(componentOffset);
            if (rec.PointerToSpecRecord == -1)
            {
                SpecTree.Items.Add(new TreeViewItem { Header = "(нет спецификации)" });
                return;
            }
            AddSpecNodes(null, rec.PointerToSpecRecord);
            ExpandAllNodes(SpecTree.Items);
        }

        private void AddSpecNodes(TreeViewItem parent, int specOffset)
        {
            int cur = specOffset;
            while (cur != -1)
            {
                var spec = _db.ReadSpecRecord(cur);
                if (spec.Deleted == 0)
                {
                    var childRec = _db.ReadItemRecord(spec.PointerToItemRecord);
                    if (childRec.Deleted == 0)
                    {
                        string type = (childRec.PointerToSpecRecord == -1) ? "Деталь" : "Узел";
                        string header = $"{childRec.Data} ({type}) x{spec.Quantity}";
                        var item = new TreeViewItem { Header = header, Tag = cur };
                        if (parent == null)
                            SpecTree.Items.Add(item);
                        else
                            parent.Items.Add(item);
                        if (childRec.PointerToSpecRecord != -1)
                            AddSpecNodes(item, childRec.PointerToSpecRecord);
                    }
                }
                cur = spec.PointerToNextRecord;
            }
        }


        private void AddMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (_currentComponentOffset == -1)
            {
                MessageBox.Show("Сначала найдите компонент");
                return;
            }
            var dlg = new AddSpecDialog(_db, _currentComponentOffset);
            if (dlg.ShowDialog() == true)
            {
                _db.InputSpec(SearchBox.Text.Trim(), dlg.SelectedChild.Name, dlg.Quantity);
                BuildSpecTree(_currentComponentOffset);
            }
        }

        private void EditMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var selected = SpecTree.SelectedItem as TreeViewItem;
            if (selected == null || selected.Tag == null) { MessageBox.Show("Выберите элемент спецификации"); return; }
            int specOff = (int)selected.Tag;
            var spec = _db.ReadSpecRecord(specOff);
            var dlg = new EditSpecDialog(spec.Quantity);
            if (dlg.ShowDialog() == true)
            {
                spec.Quantity = dlg.NewQuantity;
                _db.WriteSpecRecord(specOff, spec);
                BuildSpecTree(_currentComponentOffset);
            }
        }

        private void DeleteMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var selected = SpecTree.SelectedItem as TreeViewItem;
            if (selected == null || selected.Tag == null) { MessageBox.Show("Выберите элемент спецификации"); return; }
            if (MessageBox.Show("Удалить связь?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                int specOff = (int)selected.Tag;
                var spec = _db.ReadSpecRecord(specOff);
                spec.Deleted = 0xFF;
                _db.WriteSpecRecord(specOff, spec);
                BuildSpecTree(_currentComponentOffset);
            }
        }


        private void ExpandAllNodes(ItemCollection items)
        {
            foreach (object item in items)
            {
                if (item is TreeViewItem tvi)
                {
                    tvi.IsExpanded = true;
                    ExpandAllNodes(tvi.Items);
                }
            }
        }
    }
}