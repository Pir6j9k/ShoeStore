using Microsoft.Win32;
using ShoeStore.Helpers;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media.Imaging;

namespace ShoeStore.Windows
{
    public partial class ProductEditWindow : Window
    {
        private readonly Product editingProduct;
        private string selectedPhotoPath;
        private string savedPhotoPath;
        private readonly List<SizeStockRow> stockRows = new List<SizeStockRow>();

        public ProductEditWindow(Product product)
        {
            InitializeComponent();
            editingProduct = product;
            LoadFormData();
        }

        private void LoadFormData()
        {
            try
            {
                CategoryBox.ItemsSource = Core.DB.Categories.OrderBy(item => item.CategoryName).ToList();
                ManufacturerBox.ItemsSource = Core.DB.Manufacturers.OrderBy(item => item.ManufacturerName).ToList();
                SupplierBox.ItemsSource = Core.DB.Suppliers.OrderBy(item => item.Name).ToList();
                List<Size> sizes = Core.DB.Sizes.ToList();
                if (editingProduct == null)
                {
                    ProductIdBox.Text = ((Core.DB.Products.Select(item => (int?)item.ProductID).Max() ?? 0) + 1).ToString();
                    DiscountBox.Text = "0";
                    UnitBox.Text = "шт.";
                    savedPhotoPath = ImageHelper.PlaceholderName;
                    ProductPhoto.Source = ImageHelper.Load(savedPhotoPath);
                }
                else
                {
                    ProductIdBox.Text = editingProduct.ProductID.ToString();
                    ProductNameBox.Text = editingProduct.ProductName;
                    DescriptionBox.Text = editingProduct.Description;
                    PriceBox.Text = (editingProduct.Price ?? 0m).ToString(CultureInfo.CurrentCulture);
                    UnitBox.Text = editingProduct.Unit;
                    DiscountBox.Text = (editingProduct.Discount ?? 0m).ToString(CultureInfo.CurrentCulture);
                    SizeRangeBox.Text = editingProduct.SizeRange;
                    CategoryBox.SelectedValue = editingProduct.CategoryID;
                    ManufacturerBox.SelectedValue = editingProduct.ManufacturerID;
                    SupplierBox.SelectedValue = editingProduct.SupplierID;
                    savedPhotoPath = editingProduct.Photo;
                    ProductPhoto.Source = ImageHelper.Load(savedPhotoPath);
                    DeleteButton.Visibility = Visibility.Visible;
                }

                foreach (Size size in sizes)
                {
                    ProductSize existingStock = editingProduct?.ProductSizes.FirstOrDefault(item => item.SizeID == size.SizeID);
                    stockRows.Add(new SizeStockRow { SizeId = size.SizeID, SizeValue = size.Size1, QuantityText = (existingStock?.StockQuantity ?? 0).ToString() });
                }

                StockGrid.ItemsSource = stockRows;
            }
            catch (Exception exception)
            {
                MessageBox.Show("Не удалось загрузить справочники товара.\n" + exception.Message, "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private void ChoosePhotoButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "Изображения (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg", Title = "Выберите фото товара" };
            if (dialog.ShowDialog() == true)
            {
                try
                {
                    selectedPhotoPath = dialog.FileName;
                    ProductPhoto.Source = ImageHelper.LoadFromFile(selectedPhotoPath);
                }
                catch (Exception exception)
                {
                    MessageBox.Show("Не удалось открыть выбранное изображение. Выберите файл PNG или JPG.\n" + exception.Message, "Ошибка изображения", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            StockGrid.CommitEdit();
            if (!ValidateForm()) { return; }
            string oldPhotoPath = editingProduct?.Photo;
            try
            {
                if (!string.IsNullOrWhiteSpace(selectedPhotoPath)) { savedPhotoPath = ImageHelper.SaveResized(selectedPhotoPath); }
                Product product = editingProduct ?? new Product();
                if (editingProduct == null) { product.ProductID = int.Parse(ProductIdBox.Text); product.Article = "ART" + product.ProductID.ToString("D5"); }
                product.ProductName = ProductNameBox.Text.Trim();
                product.CategoryID = (int)CategoryBox.SelectedValue;
                product.Description = DescriptionBox.Text.Trim();
                product.ManufacturerID = (int)ManufacturerBox.SelectedValue;
                product.SupplierID = (int)SupplierBox.SelectedValue;
                product.Price = decimal.Parse(PriceBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture);
                product.Unit = UnitBox.Text.Trim();
                product.Discount = decimal.Parse(DiscountBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture);
                product.SizeRange = SizeRangeBox.Text.Trim();
                product.Photo = savedPhotoPath;
                if (editingProduct == null) { Core.DB.Products.Add(product); }
                Core.DB.SaveChanges();
                SaveStock(product.ProductID);
                Core.DB.SaveChanges();
                if (!string.IsNullOrWhiteSpace(oldPhotoPath) && oldPhotoPath != savedPhotoPath) { ImageHelper.Delete(oldPhotoPath); }
                DialogResult = true;
            }
            catch (Exception exception)
            {
                if (!string.IsNullOrWhiteSpace(savedPhotoPath) && savedPhotoPath != oldPhotoPath && savedPhotoPath != ImageHelper.PlaceholderName) { ImageHelper.Delete(savedPhotoPath); }
                MessageBox.Show("Не удалось сохранить товар. Проверьте введённые данные и подключение к базе.\n" + exception.Message, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateForm()
        {
            if (string.IsNullOrWhiteSpace(ProductNameBox.Text) || CategoryBox.SelectedValue == null || ManufacturerBox.SelectedValue == null || SupplierBox.SelectedValue == null)
            {
                MessageBox.Show("Заполните название, категорию, производителя, поставщика и единицу измерения.", "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (!decimal.TryParse(PriceBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal price) || price < 0)
            {
                MessageBox.Show("Цена должна быть числом не меньше нуля. Дробную часть вводите через запятую или точку согласно настройкам Windows.", "Некорректная цена", MessageBoxButton.OK, MessageBoxImage.Warning);
                PriceBox.Focus();
                return false;
            }

            if (!decimal.TryParse(DiscountBox.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть числом от 0 до 100.", "Некорректная скидка", MessageBoxButton.OK, MessageBoxImage.Warning);
                DiscountBox.Focus();
                return false;
            }


            if (!IsWithinDatabaseSizeRange(SizeRangeBox.Text))
            {
                MessageBox.Show(GetDatabaseSizeRangeMessage(), "Размер вне диапазона БД", MessageBoxButton.OK, MessageBoxImage.Warning);
                SizeRangeBox.Focus();
                return false;
            }

            foreach (SizeStockRow row in stockRows)
            {
                if (!int.TryParse(row.QuantityText, out int quantity) || quantity < 0)
                {
                    MessageBox.Show("Для каждого размера укажите целое количество не меньше нуля.", "Некорректный остаток", MessageBoxButton.OK, MessageBoxImage.Warning);
                    StockGrid.Focus();
                    return false;
                }
            }

            return true;
        }

        private static bool IsValidSizeText(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) { return true; }
            return Regex.IsMatch(value.Trim(), @"^\d+(?:[.,]\d+)?(?:\s*[-,;]\s*\d+(?:[.,]\d+)?)*$");
        }

        private bool IsWithinDatabaseSizeRange(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) { return true; }
            List<decimal> databaseSizes = Core.DB.Sizes.ToList().Select(size => ParseSize(size.Size1)).Where(size => size.HasValue).Select(size => size.Value).ToList();
            if (databaseSizes.Count == 0) { return false; }
            decimal minimumSize = databaseSizes.Min();
            decimal maximumSize = databaseSizes.Max();
            foreach (Match match in Regex.Matches(value, @"\d+(?:[.,]\d+)?"))
            {
                decimal size = ParseSize(match.Value).GetValueOrDefault(decimal.MinValue);
                if (size < minimumSize || size > maximumSize) { return false; }
            }
            return true;
        }

        private static decimal? ParseSize(string value)
        {
            string normalized = (value ?? string.Empty).Trim().Replace(',', '.');
            if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal size)) { return size; }
            return null;
        }

        private string GetDatabaseSizeRangeMessage()
        {
            List<decimal> sizes = Core.DB.Sizes.ToList().Select(size => ParseSize(size.Size1)).Where(size => size.HasValue).Select(size => size.Value).ToList();
            if (sizes.Count == 0) { return "В базе данных нет размеров для проверки. Сначала добавьте размеры в справочник."; }
            return "Введите размерный диапазон от " + ProductItem.FormatSize(sizes.Min()) + " до " + ProductItem.FormatSize(sizes.Max()) + ", согласно размерам в базе данных.";
        }

        private void SaveStock(int productId)
        {
            foreach (SizeStockRow row in stockRows)
            {
                ProductSize stock = Core.DB.ProductSizes.FirstOrDefault(item => item.ProductID == productId && item.SizeID == row.SizeId);
                int quantity = int.Parse(row.QuantityText);
                if (stock == null && quantity > 0) { Core.DB.ProductSizes.Add(new ProductSize { ProductID = productId, SizeID = row.SizeId, StockQuantity = quantity }); }
                else if (stock != null && quantity == 0) { Core.DB.ProductSizes.Remove(stock); }
                else if (stock != null) { stock.StockQuantity = quantity; }
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (editingProduct == null) { return; }
            if (MessageBox.Show("Удалить товар «" + editingProduct.ProductName + "»? Это действие нельзя отменить.", "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) { return; }
            try
            {
                if (Core.DB.OrderItems.Any(item => item.Article == editingProduct.Article))
                {
                    MessageBox.Show("Товар присутствует в заказе и не может быть удалён.", "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                foreach (ProductSize stock in Core.DB.ProductSizes.Where(item => item.ProductID == editingProduct.ProductID).ToList()) { Core.DB.ProductSizes.Remove(stock); }
                Core.DB.Products.Remove(editingProduct);
                Core.DB.SaveChanges();
                if (!string.IsNullOrWhiteSpace(editingProduct.Photo)) { ImageHelper.Delete(editingProduct.Photo); }
                DialogResult = true;
            }
            catch (Exception exception)
            {
                MessageBox.Show("Не удалось удалить товар.\n" + exception.Message, "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
