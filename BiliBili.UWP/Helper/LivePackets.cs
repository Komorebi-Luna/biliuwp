using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Newtonsoft.Json.Linq;

namespace BiliBili.UWP.Helper
{
    internal static class LivePackets
    {
        public const int Limit = 4 * 1024 * 1024;
        static int U16(byte[] b, int p) => b[p] * 256 + b[p + 1];
        static int I32(byte[] b, int p) => (U16(b, p) << 16) | U16(b, p + 2);

        public static List<JObject> Decode(byte[] bytes)
        {
            var result = new List<JObject>();
            if (bytes.Length <= Limit) Parse(bytes, result, true);
            return result;
        }

        static void Parse(byte[] bytes, List<JObject> result, bool allowCompression)
        {
            int p = 0, remaining = Limit;
            while (bytes.Length - p >= 16 && result.Count < 512)
            {
                int length = I32(bytes, p), header = U16(bytes, p + 4);
                if (header < 16 || length < header || length > bytes.Length - p) return;
                int version = U16(bytes, p + 6), op = I32(bytes, p + 8);
                var start = p + header;
                p += length;
                if (op != 5 && op != 8) continue;
                if (version == 2 && allowCompression && p - start > 6)
                {
                    // Protocol 2 wraps a batch of packets in a zlib stream.
                    using (var input = new MemoryStream(bytes, start + 2, p - start - 6))
                    using (var zip = new DeflateStream(input, CompressionMode.Decompress))
                    using (var output = new MemoryStream())
                    {
                        var block = new byte[8192];
                        int count;
                        while ((count = zip.Read(block, 0, block.Length)) > 0)
                        {
                            remaining -= count;
                            if (remaining < 0) return;
                            output.Write(block, 0, count);
                        }
                        Parse(output.ToArray(), result, false);
                    }
                }
                else if (version <= 1 && p > start)
                {
                    try
                    {
                        var item = JObject.Parse(Encoding.UTF8.GetString(bytes, start, p - start));
                        if (op == 8) item["cmd"] = "JOIN";
                        result.Add(item);
                    }
                    catch (Newtonsoft.Json.JsonException) { }
                }
            }
        }
    }
}
