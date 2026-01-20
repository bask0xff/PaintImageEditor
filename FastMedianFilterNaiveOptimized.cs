using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

public static class FastMedianFilterNaiveOptimized
{
    /// <summary>
    /// Оптимизированный наивный медианный фильтр с параллельной обработкой строк
    /// </summary>
    /// <param name="bmp">Изображение (24bppRgb, BGR)</param>
    /// <param name="radius">Радиус окна (1 = 3×3, 2 = 5×5 и т.д.)</param>
    /// <param name="useParallel">Использовать параллельную обработку (по умолчанию true)</param>
    public static unsafe void ApplyMedianFilter(
        Bitmap bmp,
        int radius,
        bool useParallel = true)
    {
        if (radius < 1)
            throw new ArgumentException("Radius must be at least 1");

        int windowSize = 2 * radius + 1;
        int maxWindowArea = windowSize * windowSize;

        // Если окно слишком большое — stackalloc может не поместиться на стеке
        // В таком случае переходим на обычный new byte[]
        bool useStackAlloc = maxWindowArea <= 65 * 65; // ~16 КБ — безопасный предел

        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var bmpData = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);

        try
        {
            int stride = bmpData.Stride;
            int width = bmp.Width;
            int height = bmp.Height;
            byte* ptr = (byte*)bmpData.Scan0;

            // Параллельная обработка строк
            Action<int> processRow = y =>
            {
                // Буферы для окна (stackalloc если возможно)
                byte* windowBPtr = stackalloc byte[useStackAlloc ? maxWindowArea : 0];
                byte* windowGPtr = stackalloc byte[useStackAlloc ? maxWindowArea : 0];
                byte* windowRPtr = stackalloc byte[useStackAlloc ? maxWindowArea : 0];

                byte[] windowBArray = useStackAlloc ? null : new byte[maxWindowArea];
                byte[] windowGArray = useStackAlloc ? null : new byte[maxWindowArea];
                byte[] windowRArray = useStackAlloc ? null : new byte[maxWindowArea];

                byte* windowB = useStackAlloc ? windowBPtr : (byte*)GCHandle.Alloc(windowBArray, GCHandleType.Pinned).AddrOfPinnedObject();
                byte* windowG = useStackAlloc ? windowGPtr : (byte*)GCHandle.Alloc(windowGArray, GCHandleType.Pinned).AddrOfPinnedObject();
                byte* windowR = useStackAlloc ? windowRPtr : (byte*)GCHandle.Alloc(windowRArray, GCHandleType.Pinned).AddrOfPinnedObject();

                try
                {
                    byte* outLine = ptr + y * stride;

                    for (int x = 0; x < width; x++)
                    {
                        int count = 0;

                        // Собираем окно
                        for (int dy = -radius; dy <= radius; dy++)
                        {
                            int yy = y + dy;
                            yy = Math.Max(0, Math.Min(height - 1, yy)); // clamp

                            byte* inLine = ptr + yy * stride;

                            for (int dx = -radius; dx <= radius; dx++)
                            {
                                int xx = x + dx;
                                xx = Math.Max(0, Math.Min(width - 1, xx)); // clamp

                                int offset = xx * 3;
                                windowB[count] = inLine[offset + 0]; // B
                                windowG[count] = inLine[offset + 1]; // G
                                windowR[count] = inLine[offset + 2]; // R
                                count++;
                            }
                        }

                        // Сортируем только реально собранные элементы (важно для границ!)
                        if (useStackAlloc)
                        {
                            Sort(windowB, count);
                            Sort(windowG, count);
                            Sort(windowR, count);
                        }
                        else
                        {
                            Array.Sort(windowBArray, 0, count);
                            Array.Sort(windowGArray, 0, count);
                            Array.Sort(windowRArray, 0, count);
                        }

                        int medianIdx = count / 2;

                        outLine[x * 3 + 0] = useStackAlloc ? windowB[medianIdx] : windowBArray[medianIdx];
                        outLine[x * 3 + 1] = useStackAlloc ? windowG[medianIdx] : windowGArray[medianIdx];
                        outLine[x * 3 + 2] = useStackAlloc ? windowR[medianIdx] : windowRArray[medianIdx];
                    }
                }
                finally
                {
                    if (!useStackAlloc)
                    {
                        GCHandle.Alloc(windowBArray, GCHandleType.Pinned).Free();
                        GCHandle.Alloc(windowGArray, GCHandleType.Pinned).Free();
                        GCHandle.Alloc(windowRArray, GCHandleType.Pinned).Free();
                    }
                }
            };

            if (useParallel)
            {
                Parallel.For(0, height, processRow);
            }
            else
            {
                for (int y = 0; y < height; y++)
                    processRow(y);
            }
        }
        finally
        {
            bmp.UnlockBits(bmpData);
        }
    }

    // Быстрая сортировка маленьких массивов (можно заменить на Array.Sort)
    private static unsafe void Sort(byte* arr, int length)
    {
        // Для маленьких массивов можно использовать Insertion Sort или просто Array.Sort
        // Но здесь оставим Array.Sort через временный массив для простоты
        byte[] temp = new byte[length];
        for (int i = 0; i < length; i++)
            temp[i] = arr[i];

        Array.Sort(temp);

        for (int i = 0; i < length; i++)
            arr[i] = temp[i];
    }

    // Пример использования в Main
    public static void ExampleUsage()
    {
        string input = "input.jpg";
        string outputTemplate = "median_{0}x{0}.jpg";

        int[] radii = { 1, 2, 3, 5, 10, 15 }; 

        using (var bmp = new Bitmap(input))

            foreach (int r in radii)
            {
                Console.WriteLine($"Processing {2 * r + 1}x{2 * r + 1}...");
                var sw = Stopwatch.StartNew();

                ApplyMedianFilter(bmp, r, useParallel: true);

                sw.Stop();
                Console.WriteLine($"Complete for {sw.ElapsedMilliseconds,5} ms → {string.Format(outputTemplate, 2 * r + 1)}");

                // Сохраняем после каждой обработки
                bmp.Save(string.Format(outputTemplate, 2 * r + 1));
            }
    }
}