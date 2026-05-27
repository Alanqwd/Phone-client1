using Phone_client;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Client
{
    public partial class MainWindow : Window
    {
        public ObservableCollection<Phone> Phones { get; set; }
        public ObservableCollection<Company> Companies { get; set; }

        public MainWindow()
        {
            InitializeComponent();
            this.DataContext = this;

            Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                Console.WriteLine("🔄 Загрузка данных с сервера...");

                // 🔥 Сначала загружаем компании, чтобы связать их с телефонами
                var companies = await ServerControl.GetCompanies();
                var companiesDict = companies?.ToDictionary(c => c.Id, c => c) ?? new Dictionary<int, Company>();

                var phones = await ServerControl.GetPhones();

                // 🔥 Связываем CompanyEntity вручную (важно для отображения в DataGrid!)
                foreach (var phone in phones)
                {
                    if (phone.CompanyId > 0 && companiesDict.TryGetValue(phone.CompanyId, out var company))
                    {
                        phone.CompanyEntity = company;
                    }
                }

                Companies = new ObservableCollection<Company>(companies);
                Phones = new ObservableCollection<Phone>(phones);

                mainDataGridView.ItemsSource = Phones;
                Console.WriteLine($"✅ Загружено: {Phones.Count} телефонов, {Companies.Count} компаний");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ Ошибка загрузки с сервера: {ex.Message}");
                MessageBox.Show(
                    $"Не удалось подключиться к серверу:\n{ex.Message}\n\n" +
                    $"Проверьте:\n" +
                    $"• Запущен ли сервер (консольное приложение)?\n" +
                    $"• Запущен ли Visual Studio от имени администратора?\n" +
                    $"• Не блокирует ли брандмауэр порт 9000?",
                    "Ошибка подключения",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                mainDataGridView.ItemsSource = Phones;
            }
        }

        private async void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var addWindow = new Window1();

            // 🔥 Передаём список компаний для ComboBox
            addWindow.CompaniesList = Companies?.ToList() ?? new List<Company>();
            addWindow.IsEditMode = false;
            addWindow.Owner = this; // Чтобы окно было модальным относительно главного

            // 🔥 ShowDialog() ждёт закрытия окна и возвращает DialogResult
            if (addWindow.ShowDialog() == true)
            {
                try
                {
                    var newPhone = addWindow.ResultPhone;
                    if (newPhone == null) return;

                    // 🔥 Отправляем на сервер
                    bool success = await ServerControl.AddPhone(newPhone);

                    if (success)
                    {
                        MessageBox.Show("✅ Телефон добавлен!", "Успех",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        // 🔥 Обновляем таблицу
                     
                    }
                    else
                    {
                        MessageBox.Show("❌ Ошибка при добавлении", "Ошибка");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // 🔥 КНОПКА "РЕДАКТИРОВАТЬ" (в строке DataGrid)
        private async void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is Phone selectedPhone)
            {
                var editWindow = new Window1(); 
                editWindow.CompaniesList = Companies?.ToList() ?? new List<Company>();
                editWindow.IsEditMode = true;
                editWindow.ResultPhone = selectedPhone; 
                editWindow.Owner = this;

                if (editWindow.ShowDialog() == true)
                {
                    try
                    {
                        var updatedPhone = editWindow.ResultPhone;
                        if (updatedPhone == null) return;

                        bool success = await ServerControl.UpdatePhone(updatedPhone);

                        if (success)
                        {
                            MessageBox.Show("✅ Обновлено!", "Успех");
                        
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка: {ex.Message}");
                    }
                }
            }
        }


        private async void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is Phone phoneToDelete)
            {
                var result = MessageBox.Show($"Вы уверены, что хотите удалить '{phoneToDelete.Title}'?",
                                             "Подтверждение",
                                             MessageBoxButton.YesNo,
                                             MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {

                        Phones.Remove(phoneToDelete);

                        MessageBox.Show("Запись удалена.");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при удалении: {ex.Message}");
                    }
                }
            }
        }
    }
}
