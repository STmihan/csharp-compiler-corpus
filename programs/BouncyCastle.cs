using System;
using System.Text;
using Org.BouncyCastle.Crypto.Digests;

class Program
{
    static void Main()
    {
        var input = Encoding.UTF8.GetBytes("csharp-corpus");
        var sha = new Sha256Digest();
        sha.BlockUpdate(input, 0, input.Length);
        var hash = new byte[sha.GetDigestSize()];
        sha.DoFinal(hash, 0);
        Console.WriteLine(Convert.ToHexString(hash));
    }
}
