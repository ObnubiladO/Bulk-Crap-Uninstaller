using System;
using System.Collections.Concurrent;
using System.Text;

namespace BulkCrapUninstaller.Functions.Ratings
{
    public partial class UninstallerRatingManager
    {
        internal static class Utils
        {
            [ThreadStatic] private static System.Security.Cryptography.MD5 _md5;
            private static readonly ConcurrentDictionary<string, ulong> _hashCache = new();

            public static ulong StableHash(string str)
            {
                if (str == null) return 0;
                if (_hashCache.TryGetValue(str, out var hash))
                {
                    return hash;
                }
                else
                {
                    if (_md5 == null) _md5 = System.Security.Cryptography.MD5.Create();
                    byte[] inputBytes = Encoding.UTF8.GetBytes(str);
                    var hashBytes = _md5.ComputeHash(inputBytes);
                    var stableHash = BitConverter.ToUInt64(hashBytes, 0) ^ BitConverter.ToUInt64(hashBytes, 8);
                    _hashCache.TryAdd(str, stableHash);
                    return stableHash;
                }
            }

        }
    }
}
