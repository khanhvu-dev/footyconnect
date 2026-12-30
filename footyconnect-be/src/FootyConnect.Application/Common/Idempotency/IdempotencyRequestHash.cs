using System.Security.Cryptography;
using System.Text;

namespace FootyConnect.Application.Common.Idempotency;

public static class IdempotencyRequestHash
{
    public static string Compute(string method, string path, ReadOnlySpan<byte> body)
    {
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        hash.AppendData(Encoding.UTF8.GetBytes(method));
        hash.AppendData([0]);
        hash.AppendData(Encoding.UTF8.GetBytes(path));
        hash.AppendData([0]);
        hash.AppendData(body);

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }
}
