using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ShoeStore.Helpers
{
    public static class ImageHelper
    {
        public const int MaxWidth = 300;
        public const int MaxHeight = 200;
        public const string PlaceholderName = "picture.png";

        // Папка Images рядом с exe (файлы: Действие при сборке = Содержимое, копировать более новые)
        public static readonly string ImagesFolder =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");

        private static readonly string[] Extensions = { ".png", ".jpg", ".jpeg" };

        // Для каталога: никогда не бросает исключение, одно битое фото не ломает весь список
        public static ImageSource Load(string photoPath)
        {
            string fullPath = FindPhotoFile(photoPath)
                ?? Path.Combine(ImagesFolder, PlaceholderName);

            if (!File.Exists(fullPath))
            {
                return null;
            }

            try
            {
                return LoadFromFile(fullPath);
            }
            catch (Exception)
            {
                return null;
            }
        }

        // Ищет файл фото: сначала по точному имени, потом с другим расширением
        // (в данных заказчика написано 1.jpg, а на диске лежит 1.png)
        public static string FindPhotoFile(string photoPath)
        {
            if (string.IsNullOrWhiteSpace(photoPath))
            {
                return null;
            }

            // Берём только имя файла: в БД может лежать и «1.jpg», и «Images\1.jpg»
            string fileName = Path.GetFileName(photoPath.Trim());
            string exactPath = Path.Combine(ImagesFolder, fileName);

            if (File.Exists(exactPath))
            {
                return exactPath;
            }

            string baseName = Path.GetFileNameWithoutExtension(fileName);

            foreach (string extension in Extensions)
            {
                string candidate = Path.Combine(ImagesFolder, baseName + extension);

                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        public static BitmapImage LoadFromFile(string fullPath)
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;   // прочитать и сразу отпустить файл
            bitmap.UriSource = new Uri(fullPath, UriKind.Absolute);
            bitmap.EndInit();
            return bitmap;
        }

        // Уменьшает фото до 300x200 (с сохранением пропорций), кладёт в Images
        // и возвращает имя файла, которое сохраняется в БД
        public static string SaveResized(string sourcePath)
        {
            BitmapSource source = LoadFromFile(sourcePath);

            double scale = Math.Min(1.0, Math.Min(
                (double)MaxWidth / source.PixelWidth,
                (double)MaxHeight / source.PixelHeight));

            BitmapSource result = source;

            if (scale < 1.0)
            {
                result = new TransformedBitmap(source, new ScaleTransform(scale, scale));
            }

            bool isPng = string.Equals(Path.GetExtension(sourcePath), ".png",
                StringComparison.OrdinalIgnoreCase);

            BitmapEncoder encoder;

            if (isPng)
            {
                encoder = new PngBitmapEncoder();
            }
            else
            {
                encoder = new JpegBitmapEncoder { QualityLevel = 90 };
            }

            encoder.Frames.Add(BitmapFrame.Create(result));

            Directory.CreateDirectory(ImagesFolder);

            // Уникальное имя: новые фото не затирают старые
            string fileName = Guid.NewGuid().ToString("N") + (isPng ? ".png" : ".jpg");

            using (FileStream stream = File.Create(Path.Combine(ImagesFolder, fileName)))
            {
                encoder.Save(stream);
            }

            return fileName;
        }

        public static void Delete(string fileName)
        {
            string fullPath = FindPhotoFile(fileName);

            if (fullPath == null)
            {
                return;
            }

            // Заглушку удалять нельзя
            if (string.Equals(Path.GetFileName(fullPath), PlaceholderName,
                StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                File.Delete(fullPath);
            }
            catch (IOException)
            {
                // Файл занят: это не должно ломать сохранение или удаление товара
            }
        }
    }
}
