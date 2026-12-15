using System;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace ManagerServer.Helpers
{
    /// <summary>
    /// BCrypt is slow on purpose, which is right for a login form and wrong for an API client that presents the
    /// same credential on every request: a modest script would spend all of the server's CPU proving, over and
    /// over, something already proven. A secret that has matched a hash once is remembered for the life of the
    /// process, so only the first request pays.
    /// </summary>
    internal static class VerifiedSecrets
    {
        // Only matches are stored, so the cache grows by one entry per credential that has actually worked and
        // cannot be filled by guessing. The hash is part of the entry: change the password and the old entry
        // simply never matches again, which is why nothing here needs to expire.
        private static readonly ConcurrentDictionary<string, bool> verified = new ConcurrentDictionary<string, bool>();

        /// <summary>
        /// Same answer and same exceptions as BCrypt.Verify. A wrong secret is never remembered, so every wrong
        /// guess still costs a full BCrypt check.
        /// </summary>
        internal static bool Verify(string secret, string hash)
        {
            if (secret == null || hash == null) return BCrypt.Net.BCrypt.Verify(secret, hash);

            var entry = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(hash + secret)));

            if (verified.ContainsKey(entry)) return true;
            if (!BCrypt.Net.BCrypt.Verify(secret, hash)) return false;

            verified.TryAdd(entry, true);
            return true;
        }
    }
}
