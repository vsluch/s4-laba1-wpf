using System.Windows;

namespace SpecApp.Views
{
    public partial class EditSpecDialog : Window
    {
        public ushort NewQuantity { get; private set; }

        public EditSpecDialog(ushort currentQuantity)
        {
            InitializeComponent();
            QuantityBox.Text = currentQuantity.ToString();
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (!ushort.TryParse(QuantityBox.Text, out ushort qty))
            {
                MessageBox.Show("Некорректное количество");
                return;
            }
            NewQuantity = qty;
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