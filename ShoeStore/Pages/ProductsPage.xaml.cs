using ShoeStore.Helpers;
using ShoeStore.Windows;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Data.Entity;

namespace ShoeStore.Pages
{
    public partial class ProductsPage : Page
    {
        private const string AllSuppliersText = "Все поставщики";
        private List<ProductItem> allProducts = new List<ProductItem>();

        public ProductsPage()
        {
            InitializeComponent();
            Title = "Список товаров";
            ConfigureInterfaceForRole();
            LoadProducts();
        }

        private void ConfigureInterfaceForRole()
        {
            bool canManageCatalog = CurrentUser.IsManager || CurrentUser.IsAdmin;
            ControlPanel.Visibility = canManageCatalog ? Visibility.Visible : Visibility.Collapsed;
            OrdersButton.Visibility = canManageCatalog ? Visibility.Visible : Visibility.Collapsed;
            AddProductButton.Visibility = CurrentUser.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LoadProducts()
        {
            try
            {
                var context = Core.DB;
                List<Size> sizes = context.Sizes.ToList();
                List<ProductSize> stockRows = context.ProductSizes.ToList();

                var products = context.Products
                    .Include(product => product.Category)
                    .Include(product => product.Manufacturer)
                    .Include(product => product.Supplier)
                    .ToList();

                allProducts = products.Select(product => ProductItem.FromEntity(product, stockRows.Where(stock => stock.ProductID == product.ProductID).ToList(), sizes)).ToList();

                FillSupplierFilter(products);
                ApplyFilters();
            }
            catch (Exception exception)
            {
                MessageBox.Show("Не удалось загрузить товары из базы данных.\n" + exception.Message,
                    "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
                ProductsListBox.ItemsSource = null;
            }
        }

        private void FillSupplierFilter(List<Product> products)
        {
            var suppliers = products.Select(product => product.Supplier?.Name)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct()
                .OrderBy(name => name)
                .ToList();

            SupplierFilterComboBox.ItemsSource = new[] { AllSuppliersText }.Concat(suppliers).ToList();
            SupplierFilterComboBox.SelectedIndex = 0;
        }

        private void ApplyFilters()
        {
            if (ProductsListBox == null || SearchTextBox == null || SupplierFilterComboBox == null) { return; }

            List<ProductItem> result = allProducts;
            string query = SearchTextBox.Text?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(query))
            {
                result = result.Where(item => Contains(item.Article, query) || Contains(item.ProductName, query) || Contains(item.CategoryName, query) || Contains(item.Description, query) || Contains(item.ManufacturerName, query) || Contains(item.SupplierName, query) || Contains(item.Unit, query) || Contains(item.SizeRange, query) || Contains(item.AvailableSizes, query) || Contains(item.SizesText, query)).ToList();
            }

            if (SupplierFilterComboBox.SelectedIndex > 0) { result = result.Where(item => item.SupplierName == SupplierFilterComboBox.SelectedItem as string).ToList(); }

            if (SortComboBox.SelectedIndex == 1) { result = result.OrderBy(item => item.StockQuantity).ToList(); }
            else if (SortComboBox.SelectedIndex == 2) { result = result.OrderByDescending(item => item.StockQuantity).ToList(); }

            ProductsListBox.ItemsSource = result.ToList();
        }

        private static bool Contains(string value, string query)
        {
            return !string.IsNullOrEmpty(value) && value.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();
        private void Control_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new OrdersPage());
        }

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            OpenProductEditor(null);
        }

        private void ProductsListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!CurrentUser.IsAdmin) { return; }

            var row = ItemsControl.ContainerFromElement(ProductsListBox, e.OriginalSource as DependencyObject) as ListBoxItem;
            if (row?.DataContext is ProductItem item) { OpenProductEditor(item); }
        }

        private void OpenProductEditor(ProductItem item)
        {
            var editor = new ProductEditWindow(item?.Entity) { Owner = Window.GetWindow(this) };
            if (editor.ShowDialog() == true) { LoadProducts(); }
        }
    }
}

