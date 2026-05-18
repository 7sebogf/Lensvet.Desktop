using System.Collections.Generic;
using System.Windows;
using Lensvet.Desktop.Models;

namespace Lensvet.Desktop.Views
{
    public partial class SelectWorkerDialog : Window
    {
        public Employee? SelectedWorker { get; private set; }

        public SelectWorkerDialog(List<Employee> workers)
        {
            InitializeComponent();
            WorkersList.ItemsSource = workers;
        }

        private void WorkersList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            SelectedWorker = WorkersList.SelectedItem as Employee;
            OkButton.IsEnabled = SelectedWorker != null;
        }

        private void Ok_Click(object sender, RoutedEventArgs e) { DialogResult = true; Close(); }
        private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
    }
}