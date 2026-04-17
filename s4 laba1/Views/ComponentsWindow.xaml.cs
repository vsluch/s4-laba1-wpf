using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using SpecApp.Services;
using SpecApp.Models;

namespace SpecApp.Views
{
    public partial class ComponentsWindow : Window
    {
        private Database _db;
        private ObservableCollection<ComponentViewModel> _components = new ObservableCollection<ComponentViewModel>();
        private ComponentViewModel _lastEdited;

        public ComponentsWindow(Database db)
        {
            InitializeComponent();
            _db = db;
            ComponentsGrid.ItemsSource = _components;
            RefreshList();
        }

        private void RefreshList()
        {
            _components.Clear();
            int cur = _db.ItemsHeader.PointerToFirstRecord;
            while (cur != -1)
            {
                var rec = _db.ReadItemRecord(cur);
                if (rec.Deleted == 0)
                {
                    string type = (rec.PointerToSpecRecord != -1) ? "Узел/Изделие" : "Деталь";
                    _components.Add(new ComponentViewModel { Name = rec.Data, Type = type, Offset = cur });
                }
                cur = rec.PointerToNextRecord;
            }
        }

        // Добавление (данные из нижней панели)
        private void Add_Click(object sender, RoutedEventArgs e)
        {
            string name = NameBox.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show("Введите наименование");
                return;
            }
            string type = (TypeCombo.SelectedItem as ComboBoxItem)?.Content.ToString();
            if (string.IsNullOrEmpty(type))
            {
                MessageBox.Show("Выберите тип");
                return;
            }
            try
            {
                _db.InputComponent(name, type);
                RefreshList();
                NameBox.Clear();
                TypeCombo.SelectedIndex = 0;
            }
            catch (System.Exception ex) { MessageBox.Show(ex.Message); }
        }

        
        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            var selected = ComponentsGrid.SelectedItem as ComponentViewModel;
            if (selected == null)
            {
                MessageBox.Show("Выберите компонент для изменения");
                return;
            }
            string newName = NameBox.Text.Trim();
            if (string.IsNullOrEmpty(newName))
            {
                MessageBox.Show("Введите наименование");
                return;
            }
            string newType = (TypeCombo.SelectedItem as ComboBoxItem)?.Content.ToString();
            if (string.IsNullOrEmpty(newType))
            {
                MessageBox.Show("Выберите тип");
                return;
            }
            try
            {
                _lastEdited = new ComponentViewModel { Name = selected.Name, Type = selected.Type, Offset = selected.Offset };
                _db.DeleteComponent(selected.Name);
                _db.InputComponent(newName, newType);
                RefreshList();

                NameBox.Clear();
                TypeCombo.SelectedIndex = 0;
            }
            catch (System.Exception ex) { MessageBox.Show(ex.Message); }
        }

        // Удаление
        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            var selected = ComponentsGrid.SelectedItem as ComponentViewModel;
            if (selected == null)
            {
                MessageBox.Show("Выберите компонент для удаления");
                return;
            }
            if (MessageBox.Show("Удалить компонент?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try
                {
                    _db.DeleteComponent(selected.Name);
                    RefreshList();
                    NameBox.Clear();
                    TypeCombo.SelectedIndex = 0;
                }
                catch (System.Exception ex) { MessageBox.Show(ex.Message); }
            }
        }

        // Загрузка данных в низ при выбре компоненты
        private void ComponentsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selected = ComponentsGrid.SelectedItem as ComponentViewModel;
            if (selected != null)
            {
                NameBox.Text = selected.Name;
                int idx = 0; // по умолчанию Изделие
                if (selected.Type == "Деталь")
                    idx = 2;
                else if (selected.Type == "Узел/Изделие")
                    idx = 1; // Узел
                TypeCombo.SelectedIndex = idx;
            }
        }

        // Отмена
        private void Undo_Click(object sender, RoutedEventArgs e)
        {
            if (_lastEdited != null)
            {
                try
                {
                    _db.InputComponent(_lastEdited.Name, _lastEdited.Type);
                    RefreshList();
                    _lastEdited = null;
                }
                catch (System.Exception ex) { MessageBox.Show(ex.Message); }
            }
            else MessageBox.Show("Нет действия для отмены");
        }

        
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Все изменения уже сохранены в файл");
        }

        private void Restore_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _db.Restore("*");
                RefreshList();
                MessageBox.Show("Все удалённые записи восстановлены, порядок перестроен.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
    }

    public class ComponentViewModel
    {
        public string Name { get; set; }
        public string Type { get; set; }
        public int Offset { get; set; }
    }
}