using ShoeStore.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using WSUniversalLib;

namespace ShoeStore.Windows
{
    public class OrderProductChoice
    {
        public string Article { get; set; }
        public string ProductName { get; set; }
        public bool IsSelected { get; set; }
        public int Quantity { get; set; }
        public Product SourceProduct { get; set; }
    }

    public partial class OrderEditWindow : Window
    {
        private readonly Order editingOrder;
        private readonly System.Collections.Generic.List<OrderProductChoice> productChoices = new System.Collections.Generic.List<OrderProductChoice>();

        public OrderEditWindow(Order order)
        {
            InitializeComponent();
            if (!CurrentUser.IsAdmin) { MessageBox.Show("Добавлять и редактировать заказы может только администратор.", "Действие запрещено", MessageBoxButton.OK, MessageBoxImage.Warning); Loaded += (sender, args) => Close(); return; }
            editingOrder = order;
            var products = Core.DB.Products.OrderBy(product => product.Article).ToList();
            foreach (Product product in products)
            {
                OrderItem existingItem = order?.OrderItems.FirstOrDefault(item => item.Article == product.Article);
                productChoices.Add(new OrderProductChoice { Article = product.Article, ProductName = product.ProductName, IsSelected = existingItem != null, Quantity = existingItem?.Quantity ?? 1, SourceProduct = product });
            }
            ArticlesGrid.ItemsSource = productChoices;
            StatusBox.ItemsSource = Core.DB.Statuses.OrderBy(status => status.Name).ToList();
            PickupPointBox.ItemsSource = Core.DB.PickUpPoints.OrderBy(point => point.Address).ToList();
            if (order == null)
            {
                Title = "Добавление заказа";
                OrderIdBox.Text = ((Core.DB.Orders.Select(item => (int?)item.OrderID).Max() ?? 0) + 1).ToString();
                OrderDatePicker.SelectedDate = DateTime.Today;
            }
            else
            {
                Title = "Редактирование заказа";
                OrderIdBox.Text = order.OrderID.ToString();
                StatusBox.SelectedValue = order.StatusID;
                PickupPointBox.SelectedValue = order.PickUpPointID;
                OrderDatePicker.SelectedDate = order.OrderDate;
                DeliveryDatePicker.SelectedDate = order.DeliveryDate;
                DeleteButton.Visibility = Visibility.Visible;
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            ArticlesGrid.CommitEdit();
            var selectedProducts = productChoices.Where(choice => choice.IsSelected).ToList();
            if (selectedProducts.Count == 0 || StatusBox.SelectedValue == null || PickupPointBox.SelectedValue == null || OrderDatePicker.SelectedDate == null || DeliveryDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите хотя бы один артикул, статус, пункт выдачи, дату заказа и дату доставки.", "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (selectedProducts.Any(choice => choice.Quantity < 1)) { MessageBox.Show("Количество выбранного товара должно быть не меньше 1.", "Некорректное количество", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            if (DeliveryDatePicker.SelectedDate.Value.Date <= OrderDatePicker.SelectedDate.Value.Date)
            {
                MessageBox.Show("Дата доставки должна быть позже даты оформления заказа.", "Проверьте даты", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                Order order = editingOrder ?? new Order();
                if (editingOrder == null) { order.OrderID = int.Parse(OrderIdBox.Text); order.UserID = CurrentUser.User?.UserID; order.PickUpCode = order.OrderID; }
                order.StatusID = (int)StatusBox.SelectedValue;
                order.PickUpPointID = (int)PickupPointBox.SelectedValue;
                order.OrderDate = OrderDatePicker.SelectedDate;
                order.DeliveryDate = DeliveryDatePicker.SelectedDate;
                if (editingOrder == null) { Core.DB.Orders.Add(order); }
                Core.DB.SaveChanges();
                foreach (OrderItem item in Core.DB.OrderItems.Where(item => item.OrderID == order.OrderID).ToList()) { Core.DB.OrderItems.Remove(item); }
                int nextOrderItemId = (Core.DB.OrderItems.Select(item => (int?)item.OrderItemID).Max() ?? 0) + 1;
                foreach (OrderProductChoice product in selectedProducts)
                {
                    Core.DB.OrderItems.Add(new OrderItem { OrderItemID = nextOrderItemId++, OrderID = order.OrderID, Article = product.Article, Quantity = product.Quantity });
                }
                Core.DB.SaveChanges();
                DialogResult = true;
            }
            catch (Exception exception)
            {
                string details = exception.InnerException?.InnerException?.Message ?? exception.InnerException?.Message ?? exception.Message;
                MessageBox.Show("Не удалось сохранить заказ. Проверьте данные и соединение с базой.\n" + details, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CalculatePurchaseButton_Click(object sender, RoutedEventArgs e)
        {
            ArticlesGrid.CommitEdit();
            List<OrderProductChoice> selectedProducts = productChoices.Where(choice => choice.IsSelected).ToList();
            if (selectedProducts.Count == 0) { MessageBox.Show("Выберите товары для расчёта закупки.", "Нет выбранных товаров", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            var calculation = new Calculation();
            long totalQuantity = 0;
            var unavailableArticles = new List<string>();
            foreach (OrderProductChoice choice in selectedProducts)
            {
                Product product = choice.SourceProduct;
                int quantity = calculation.GetQuantityForOrder(product.CategoryID ?? 0, product.SupplierID ?? 0, choice.Quantity, (float)(product.Price ?? 0m), (float)(product.Discount ?? 0m));
                if (quantity < 0) { unavailableArticles.Add(choice.Article); }
                else { totalQuantity += quantity; }
            }

            string result = "Итого условных единиц закупки: " + totalQuantity;
            if (unavailableArticles.Count > 0) { result += "\nНе удалось рассчитать: " + string.Join(", ", unavailableArticles) + ". Проверьте категорию, поставщика, цену и скидку товара."; }
            PurchaseCalculationText.Text = result;
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (editingOrder == null) { return; }
            if (MessageBox.Show("Удалить заказ №" + editingOrder.OrderID + "?", "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) { return; }
            try
            {
                foreach (OrderItem item in Core.DB.OrderItems.Where(item => item.OrderID == editingOrder.OrderID).ToList()) { Core.DB.OrderItems.Remove(item); }
                Core.DB.Orders.Remove(editingOrder);
                Core.DB.SaveChanges();
                DialogResult = true;
            }
            catch (Exception exception)
            {
                MessageBox.Show("Не удалось удалить заказ.\n" + exception.Message, "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
