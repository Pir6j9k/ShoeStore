using ShoeStore.Helpers;
using ShoeStore.Windows;
using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ShoeStore.Pages
{
    public partial class OrdersPage : Page
    {
        public OrdersPage()
        {
            InitializeComponent();
            Title = "Заказы";
            AddOrderButton.Visibility = CurrentUser.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                var orders = Core.DB.Orders.Include(order => order.Status).Include(order => order.PickUpPoint).Include(order => order.OrderItems).ToList();
                OrdersListBox.ItemsSource = orders.OrderBy(order => order.OrderID).Select(order => new OrderCard
                {
                    Entity = order,
                    Composition = OrderCard.FormatComposition(order.OrderItems.ToList()),
                    StatusName = order.Status == null ? "—" : order.Status.Name,
                    PickupAddress = order.PickUpPoint == null ? "—" : order.PickUpPoint.Address,
                    OrderDate = order.OrderDate,
                    DeliveryDate = order.DeliveryDate
                }).ToList();
            }
            catch (Exception exception)
            {
                MessageBox.Show("Не удалось загрузить заказы из базы данных.\n" + exception.Message, "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (!CurrentUser.IsAdmin) { MessageBox.Show("Добавлять заказы может только администратор.", "Действие запрещено", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            OpenEditor(null);
        }

        private void OrdersListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!CurrentUser.IsAdmin) { return; }
            if (OrdersListBox.SelectedItem is OrderCard card) { OpenEditor(card.Entity); }
        }

        private void OpenEditor(Order order)
        {
            var editor = new OrderEditWindow(order) { Owner = Window.GetWindow(this) };
            if (editor.ShowDialog() == true) { LoadOrders(); }
        }
    }
}
