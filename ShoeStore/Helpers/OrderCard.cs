using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShoeStore.Helpers
{
    public class OrderCard
    {
        public Order Entity { get; set; }
        public string Composition { get; set; }
        public string StatusName { get; set; }
        public string PickupAddress { get; set; }
        public DateTime? OrderDate { get; set; }
        public DateTime? DeliveryDate { get; set; }

        // Состав в формате исходного файла: «артикул, количество, артикул, количество»
        public static string FormatComposition(List<OrderItem> items)
        {
            return string.Join(", ", items.Select(item =>
                (string.IsNullOrWhiteSpace(item.Article) ? "—" : item.Article) + ", " + (item.Quantity ?? 0)));
        }

    }
}

