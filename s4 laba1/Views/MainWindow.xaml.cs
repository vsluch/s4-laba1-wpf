using System.Windows;
using SpecApp.Services;

namespace SpecApp.Views
{
    public partial class MainWindow : Window
    {
        private Database _db = new Database();

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Open_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "PRD files|*.prd" };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    _db.Open(dlg.FileName);
                    MessageBox.Show("Файл открыт", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (System.Exception ex)
                {
                    MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void Components_Click(object sender, RoutedEventArgs e)
        {
            var win = new ComponentsWindow(_db);
            win.Owner = this;
            win.Show();
        }

        private void Specification_Click(object sender, RoutedEventArgs e)
        {
            var win = new SpecificationWindow(_db);
            win.Owner = this;
            win.Show();
        }
    }
}