using System;
using System.Security.Cryptography;
using SimpleHashing.Net;

namespace MCBA.Web.Security;

//tiny helper around password hashing/verification with a safe upgrade path...
public static class PasswordHelper
{
    //simplehashing.net helper (argon2/pbkdf2 under the hood depending on package config)...
    private static readonly ISimpleHash Hasher = new SimpleHash();

    //hash a plain text password for storage...
    public static string Hash(string plain) => Hasher.Compute(plain);

    //verify a password against what's stored; if we detect a legacy/plain case, propose an upgrade...
    public static (bool ok, string? upgradedHash) VerifyOrUpgrade(string plain, string stored)
    {
        //bail if the stored value is empty/null...
        if (string.IsNullOrWhiteSpace(stored)) return (false, null);

        try
        {
            //happy path: stored is a proper hash and verify succeeds...
            if (Hasher.Verify(plain, stored))
                return (true, null); //no need to upgrade if the format is current
        }
        catch (ArgumentException)
        {
            //some libraries throw if the stored string isn’t a valid hash format; we fall through to legacy check...
        }

        //fallback: fixed-time compare for legacy/plaintext storage...
        //if it matches, we signal success and return an upgraded modern hash to persist...
        if (FixedTimeEquals(plain, stored))
            return (true, Hash(plain));  //caller should replace stored with this new hash

        //no match in any format...
        return (false, null);
    }

    //constant time equality to avoid timing attacks when comparing strings...
    private static bool FixedTimeEquals(string a, string b)
    {
        if (a is null || b is null) return false;
        var aBytes = System.Text.Encoding.UTF8.GetBytes(a);
        var bBytes = System.Text.Encoding.UTF8.GetBytes(b);
        return CryptographicOperations.FixedTimeEquals(aBytes, bBytes);
    }
}
