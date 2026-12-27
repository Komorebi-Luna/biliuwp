using ZXing;

namespace BiliBili.UWP.Helper
{
    internal static class QrFrame
    {
        internal static string Decode(byte[] bgra, int width, int height)
        {
            if (bgra == null || width <= 0 || height <= 0 || (long)width * height * 4 != bgra.Length) return null;
            var reader = new BarcodeReaderGeneric
            {
                AutoRotate = true,
                Options = new ZXing.Common.DecodingOptions
                {
                    TryHarder = true, PossibleFormats = new[] { BarcodeFormat.QR_CODE }
                }
            };
            return reader.Decode(bgra, width, height, RGBLuminanceSource.BitmapFormat.BGRA32)?.Text;
        }
    }
}
