using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DungeonMarketplace.Core.Persistence;

namespace DungeonMarketplace.Persistence;

public sealed class IdentityKeys
{
    private readonly string _path;
    private readonly KeyRing? _ring;
    private readonly object _sync = new();
    private readonly SemaphoreSlim _rotation = new(1, 1);
    public bool Available => _ring is not null;
    private IdentityKeys(string path, KeyRing? ring) { _path = path; _ring = ring; }

    public static async Task<IdentityKeys> OpenAsync(string path, bool createIfMissing)
    {
        path = Path.GetFullPath(path);
        if (!File.Exists(path))
        {
            if (!createIfMissing) return new IdentityKeys(path, null);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var ring = new KeyRing { OperationKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)), Keys = { [1] = NewVersion() } };
            var keys = new IdentityKeys(path, ring); await keys.PersistAsync(); return keys;
        }
        try
        {
            var plain = ProtectedData.Unprotect(await File.ReadAllBytesAsync(path), null, DataProtectionScope.CurrentUser);
            try { return new IdentityKeys(path, JsonSerializer.Deserialize<KeyRing>(plain)); }
            finally { CryptographicOperations.ZeroMemory(plain); }
        }
        catch (CryptographicException) { return new IdentityKeys(path, null); }
    }

    internal bool HasVersion(int version) { lock (_sync) return _ring?.Keys.ContainsKey(version) == true; }
    internal string OperationHash(string value)
    {
        lock (_sync)
        {
            if (_ring is null) throw new LocalStoreException("IdentityKeys", "RequiredKeyUnavailable", 0);
            return Convert.ToHexString(HMACSHA256.HashData(Convert.FromBase64String(_ring.OperationKey), Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
        }
    }
    internal ProtectedEmailWrite ProtectEmail(string canonicalEmail, int version)
    {
        lock (_sync)
        {
            if (_ring is null || !_ring.Keys.TryGetValue(version, out var keys)) throw new LocalStoreException("IdentityKeys", "RequiredKeyUnavailable", 0);
            var encryption = Convert.FromBase64String(keys.Encryption);
            var nonce = RandomNumberGenerator.GetBytes(12); var plaintext = Encoding.UTF8.GetBytes(canonicalEmail);
            var ciphertext = new byte[plaintext.Length]; var tag = new byte[16];
            try
            {
                using var aes = new AesGcm(encryption, 16); aes.Encrypt(nonce, plaintext, ciphertext, tag, BitConverter.GetBytes(version));
                var packed = nonce.Concat(tag).Concat(ciphertext).ToArray();
                var index = Convert.ToHexString(HMACSHA256.HashData(Convert.FromBase64String(keys.Search), plaintext)).ToLowerInvariant();
                return new ProtectedEmailWrite(index, Convert.ToBase64String(packed), version);
            }
            finally { CryptographicOperations.ZeroMemory(encryption); CryptographicOperations.ZeroMemory(plaintext); }
        }
    }
    internal string UnprotectEmail(string ciphertext, int version)
    {
        lock (_sync)
        {
            if (_ring is null || !_ring.Keys.TryGetValue(version, out var keys)) throw new LocalStoreException("IdentityKeys", "RequiredKeyUnavailable", 0);
            var packed = Convert.FromBase64String(ciphertext); var plaintext = new byte[packed.Length - 28];
            using var aes = new AesGcm(Convert.FromBase64String(keys.Encryption), 16);
            try { aes.Decrypt(packed.AsSpan(0,12), packed.AsSpan(28), packed.AsSpan(12,16), plaintext, BitConverter.GetBytes(version)); return Encoding.UTF8.GetString(plaintext); }
            finally { CryptographicOperations.ZeroMemory(plaintext); }
        }
    }

    public async Task<int> RotateAsync(AccessStore store, CancellationToken cancellationToken = default)
    {
        if (!Available) throw new LocalStoreException("IdentityKeys", "RequiredKeyUnavailable", 0);
        await _rotation.WaitAsync(cancellationToken);
        try
        {
            int version;
            lock (_sync) { version = _ring!.Keys.Keys.Max() + 1; _ring.Keys.Add(version, NewVersion()); }
            // Persist both old and candidate keys before the database makes the version authoritative.
            await PersistAsync();
            return await store.WriteAsync("RotateKeys", Guid.NewGuid(), DateTimeOffset.UtcNow, async tx =>
            {
                var schema = (await tx.AllAsync<SchemaRow>()).Single();
                foreach (var account in await tx.AllAsync<AccountRow>())
                {
                    var protectedEmail = ProtectEmail(UnprotectEmail(account.EmailCiphertext, account.KeyVersion), version);
                    account.EmailIndex = protectedEmail.Index; account.EmailCiphertext = protectedEmail.Ciphertext; account.KeyVersion = version;
                    await tx.UpdateAsync(account, "UserId");
                }
                schema.IdentityKeyVersion = version; await tx.UpdateAsync(schema, "SchemaId");
                tx.Touch("audit", Guid.NewGuid().ToString("D"), "IdentityKeysRotated"); return version;
            }, cancellationToken);
        }
        finally { _rotation.Release(); }
    }

    private async Task PersistAsync()
    {
        byte[] plaintext; lock (_sync) plaintext = JsonSerializer.SerializeToUtf8Bytes(_ring);
        try
        {
            var encrypted = ProtectedData.Protect(plaintext, null, DataProtectionScope.CurrentUser);
            var temporary = _path + ".pending"; await File.WriteAllBytesAsync(temporary, encrypted); File.Move(temporary, _path, true);
        }
        finally { CryptographicOperations.ZeroMemory(plaintext); }
    }
    private static KeyVersion NewVersion() => new() { Encryption = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)), Search = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)) };
    private sealed class KeyRing { public string OperationKey { get; set; } = ""; public Dictionary<int, KeyVersion> Keys { get; set; } = []; }
    private sealed class KeyVersion { public string Encryption { get; set; } = ""; public string Search { get; set; } = ""; }

    internal static CredentialWrite HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(24); const int iterations = 600000;
        var verifier = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
        return new CredentialWrite(Convert.ToBase64String(salt), Convert.ToBase64String(verifier), iterations, "PBKDF2-SHA256", 1);
    }
    internal static bool VerifyPassword(string password, AccountRow account)
    {
        if (account.Algorithm != "PBKDF2-SHA256" || account.CredentialVersion != 1 || account.Iterations < 120000 || account.Iterations > 2000000) return false;
        var computed = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(account.Salt), account.Iterations, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(computed, Convert.FromBase64String(account.Verifier));
    }
}

