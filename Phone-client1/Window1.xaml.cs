using Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Phone_client
{
    /// <summary>
    /// Логика взаимодействия для Window1.xaml
    /// </summary>
    public partial class Window1 : Window
    {
        public List<Company> CompaniesList { get; set; }
        public bool IsEditMode { get; set; } = false;
        public Phone ResultPhone { get; set; }

        public Window1()
        {
            InitializeComponent();
            Loaded += Window1_Loaded;
        }

        private void Window1_Loaded(object sender, RoutedEventArgs e)
        {
            // Заполняем ComboBox компаниями
            CompanyComboBox.ItemsSource = CompaniesList;
            CompanyComboBox.IsEnabled = true; // 🔥 Включаем, если был False в XAML

            // 🔥 Если редактирование — заполняем поля
            if (IsEditMode && ResultPhone != null)
            {
                Title = "Редактирование телефона";
                TitleTextBox.Text = ResultPhone.Title;
                PriceTextBox.Text = ResultPhone.Price.ToString();

                if (ResultPhone.CompanyId > 0)
                {
                    CompanyComboBox.SelectedValue = ResultPhone.CompanyId;
                }
            }
            else
            {
                Title = "Добавление телефона";
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            SavePhone();
        }

        // 🔥 Универсальный метод сохранения (для добавления и редактирования)
        private void SavePhone()
        {
            // Валидация
            if (string.IsNullOrWhiteSpace(TitleTextBox.Text))
            {
                MessageBox.Show("Введите название", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TitleTextBox.Focus();
                return;
            }

            if (!decimal.TryParse(PriceTextBox.Text, out decimal price) || price <= 0)
            {
                MessageBox.Show("Введите корректную цену", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                PriceTextBox.Focus();
                return;
            }

            if (CompanyComboBox.SelectedItem is not Company selectedCompany)
            {
                MessageBox.Show("Выберите компанию", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ResultPhone = new Phone
            {
                Id = IsEditMode ? (ResultPhone?.Id ?? 0) : 0,
                Title = TitleTextBox.Text.Trim(),
                Price = price,
                CompanyId = selectedCompany.Id  // 🔥 Берём Id из объекта
            };

            // 🔥 Возвращаем результат и закрываем окно
            this.DialogResult = true;
            this.Close();
        }

        // Кнопка "Отмена" (добавьте в XAML если нужно)
        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}
