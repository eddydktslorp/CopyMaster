using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace CopyMaster
{
    public sealed class ClipboardService
    {
        private const int MaxImageDimension = 2560;
        private DispatcherTimer _timer;
        private string _lastText = string.Empty;
        private string _lastImageHash;
        private bool _paused;

        public Action<string> TextCaptured;
        public Action<BitmapSource> ImageCaptured;

        public void Start()
        {
            if (_timer != null) return;
            ResetBaseline();
            _timer = new DispatcherTimer(DispatcherPriority.Background);
            _timer.Interval = TimeSpan.FromMilliseconds(500);
            _timer.Tick += OnTick;
            _timer.Start();
        }

        public void Stop()
        {
            if (_timer == null) return;
            _timer.Stop();
            _timer.Tick -= OnTick;
            _timer = null;
        }

        public void SetPaused(bool paused)
        {
            _paused = paused;
            if (!paused) ResetBaseline();
        }

        public bool IsPaused { get { return _paused; } }

        public void ResetBaseline()
        {
            _lastText = ReadText();
            _lastImageHash = null;
            try
            {
                if (string.IsNullOrEmpty(_lastText) && Clipboard.ContainsImage())
                {
                    BitmapSource image = Clipboard.GetImage();
                    if (image != null) _lastImageHash = HashPng(EncodePng(image));
                }
            }
            catch { }
        }

        public void IgnoreCurrentText()
        {
            _lastText = ReadText();
            _lastImageHash = null;
        }

        public void IgnoreCurrentImage()
        {
            _lastText = string.Empty;
            _lastImageHash = null;
            try
            {
                if (Clipboard.ContainsImage())
                {
                    BitmapSource image = Clipboard.GetImage();
                    if (image != null) _lastImageHash = HashPng(EncodePng(image));
                }
            }
            catch { }
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (_paused) return;
            try
            {
                string text = Clipboard.ContainsText(TextDataFormat.UnicodeText)
                    ? Clipboard.GetText(TextDataFormat.UnicodeText)
                    : string.Empty;
                if (!string.IsNullOrEmpty(text))
                {
                    if (!string.Equals(text, _lastText, StringComparison.Ordinal))
                    {
                        _lastText = text;
                        _lastImageHash = null;
                        Action<string> action = TextCaptured;
                        if (action != null) action(text);
                    }
                    return;
                }

                if (Clipboard.ContainsImage())
                {
                    BitmapSource image = Clipboard.GetImage();
                    if (image != null)
                    {
                        string hash = HashPng(EncodePng(image));
                        if (!string.Equals(hash, _lastImageHash, StringComparison.Ordinal))
                        {
                            _lastText = string.Empty;
                            _lastImageHash = hash;
                            Action<BitmapSource> action = ImageCaptured;
                            if (action != null) action(image);
                        }
                        return;
                    }
                }

                _lastText = string.Empty;
                _lastImageHash = null;
            }
            catch
            {
                // El portapapeles puede estar bloqueado unos milisegundos por otra aplicación.
            }
        }

        private static string ReadText()
        {
            try
            {
                return Clipboard.ContainsText(TextDataFormat.UnicodeText)
                    ? Clipboard.GetText(TextDataFormat.UnicodeText)
                    : string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        public static void SetText(string text)
        {
            Exception last = null;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                try
                {
                    Clipboard.SetText(text, TextDataFormat.UnicodeText);
                    return;
                }
                catch (Exception ex)
                {
                    last = ex;
                    Thread.Sleep(25);
                }
            }
            throw last ?? new InvalidOperationException("No se pudo escribir el texto en el portapapeles.");
        }

        public static void SetImage(BitmapSource image)
        {
            Exception last = null;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                try
                {
                    Clipboard.SetImage(image);
                    return;
                }
                catch (Exception ex)
                {
                    last = ex;
                    Thread.Sleep(25);
                }
            }
            throw last ?? new InvalidOperationException("No se pudo escribir la imagen en el portapapeles.");
        }

        public static BitmapSource NormalizeForStorage(BitmapSource source, out int width, out int height)
        {
            int max = Math.Max(source.PixelWidth, source.PixelHeight);
            BitmapSource result = source;
            if (max > MaxImageDimension)
            {
                double scale = (double)MaxImageDimension / max;
                TransformedBitmap transformed = new TransformedBitmap(source, new ScaleTransform(scale, scale));
                transformed.Freeze();
                result = transformed;
            }
            width = result.PixelWidth;
            height = result.PixelHeight;
            return result;
        }

        public static byte[] EncodePng(BitmapSource source)
        {
            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(source));
            using (MemoryStream stream = new MemoryStream())
            {
                encoder.Save(stream);
                return stream.ToArray();
            }
        }

        public static string HashPng(byte[] png)
        {
            return DataStore.ComputeHash(png);
        }
    }
}
