using System.Security.Cryptography;
using System.Text;

namespace App.Modules.Wikis.Domain.Domains.Wikis.Services
{
    /// <summary>
    /// Computes the content hash of a wiki body, the integrity anchor shared by the database row and its file copy.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Objective: one definition of "the same text". Line endings are normalised to LF before hashing so a file
    /// edited on Windows and the database row hash equal; the hash is SHA-256 of the UTF-8 bytes, lower-case hex.
    /// </para>
    /// <para>
    /// Constellation: the page save, the draft save, the mirror sweep and the bundle seeder all call this, never
    /// their own hash. Endorsement and translation-staleness features anchor on the same value. Invariant: the
    /// server recomputes the hash; a hash supplied by a request is never trusted.
    /// </para>
    /// </remarks>
    public static class WikiContentHasher
    {
        /// <summary>Normalises line endings to LF.</summary>
        /// <param name="body">The body text; null is treated as empty.</param>
        public static string Normalise(string? body)
        {
            if (string.IsNullOrEmpty(body))
            {
                return string.Empty;
            }

            return body.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        }

        /// <summary>Computes the SHA-256 (lower-case hex) of the normalised body.</summary>
        /// <param name="body">The body text; null is treated as empty.</param>
        public static string ComputeHash(string? body)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Normalise(body));
            Span<byte> digest = stackalloc byte[SHA256.HashSizeInBytes];
            SHA256.HashData(bytes, digest);
            return Convert.ToHexStringLower(digest);
        }
    }
}
