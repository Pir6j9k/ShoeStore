using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShoeStore.Helpers
{
    public class SizeStockRow
    {
        public int SizeId { get; set; }

        public string SizeValue { get; set; }

        public string SizeText => ProductItem.FormatSize(SizeValue);

        // Хранится строкой, чтобы пустое или неверное значение можно было проверить при сохранении
        public string QuantityText { get; set; }
    }
}
