using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace ShoeStore.Helpers
{
    public class ProductItem
    {
        // Скидка выше этого порога подсвечивает строку
        private const decimal BigDiscountThreshold = 15m;

        private static readonly CultureInfo RussianCulture = new CultureInfo("ru-RU");

        // Исходная запись из БД: понадобится форме редактирования
        public Product Entity { get; set; }

        public string Article { get; set; }
        public string ProductName { get; set; }
        public string CategoryName { get; set; }
        public string Description { get; set; }
        public string ManufacturerName { get; set; }
        public string SupplierName { get; set; }
        public decimal Price { get; set; }
        public string Unit { get; set; }
        public string SizeRange { get; set; }
        public string AvailableSizes { get; set; }
        public decimal Discount { get; set; }
        public ImageSource Photo { get; set; }

        // Общий остаток: сумма остатков по всем размерам
        public int StockQuantity { get; set; }

        // Размеры, которые есть в наличии: «36, 36,5, 37»
        public string SizesText { get; set; }

        public bool HasDiscount => Discount > 0;
        public bool IsBigDiscount => Discount > BigDiscountThreshold;

        public decimal FinalPrice => Price - Price * Discount / 100;

        // Нет на складе: голубой. Скидка выше порога: #2E8B57. Иначе белый
        public Brush RowBackground
        {
            get
            {
                if (StockQuantity == 0)
                {
                    return GetBrush("OutOfStockBrush");
                }

                if (Discount > BigDiscountThreshold)
                {
                    return GetBrush("BigDiscountBrush");
                }

                return GetBrush("BackgroundBrush");
            }
        }

        private static Brush GetBrush(string key)
        {
            return Application.Current?.TryFindResource(key) as Brush ?? Brushes.White;
        }

        // 36 -> «36», 36.5 -> «36,5»
        public static string FormatSize(decimal size)
        {
            return size.ToString("0.#", RussianCulture);
        }

        public static string FormatSize(string size)
        {
            string normalized = (size ?? string.Empty).Trim().Replace(',', '.');
            if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsedSize))
            {
                return FormatSize(parsedSize);
            }

            return size ?? "—";
        }

        public static ProductItem FromEntity(Product p, List<ProductSize> stockRows, List<Size> sizes)
        {
            List<string> available = stockRows
                .Where(stock => stock.StockQuantity > 0 && sizes.Any(size => size.SizeID == stock.SizeID))
                .OrderBy(stock => ParseSize(sizes.First(size => size.SizeID == stock.SizeID).Size1))
                .Select(stock => FormatSize(sizes.First(size => size.SizeID == stock.SizeID).Size1))
                .ToList();

            return new ProductItem
            {
                Entity = p,
                Article = p.Article,
                ProductName = p.ProductName,
                CategoryName = (p.Category == null ? "—" : p.Category.CategoryName),
                Description = p.Description,
                ManufacturerName = (p.Manufacturer == null ? "—" : p.Manufacturer.ManufacturerName),
                SupplierName = (p.Supplier == null ? "—" : p.Supplier.Name),
                Price = p.Price ?? 0m,
                Unit = p.Unit,
                SizeRange = p.SizeRange,
                AvailableSizes = p.AvailableSizes,
                Discount = p.Discount ?? 0m,
                StockQuantity = stockRows.Sum(s => s.StockQuantity ?? 0),
                SizesText = available.Count > 0 ? string.Join(", ", available) : "нет в наличии",
                Photo = ImageHelper.Load(p.Photo)
            };
        }

        private static decimal ParseSize(string size)
        {
            string normalized = (size ?? string.Empty).Trim().Replace(',', '.');
            if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value))
            {
                return value;
            }

            return decimal.MaxValue;
        }
    }
}


