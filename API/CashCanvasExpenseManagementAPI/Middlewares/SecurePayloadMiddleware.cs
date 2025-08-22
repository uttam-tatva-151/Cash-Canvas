using System.Security.Cryptography;
using System.Text;
using CashCanvas.WebApi.Attributes;

namespace CashCanvas.WebApi.Middlewares;

public class SecurePayloadMiddleware
{
    private readonly RequestDelegate _next;
    private readonly byte[] _key;
    private readonly byte[] _iv;

    public SecurePayloadMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        // Get the key/iv once on startup (safest)
        string? keyBase64 = configuration["AesEncryption:Key"];
        string? ivBase64 = configuration["AesEncryption:IV"];
        if (string.IsNullOrWhiteSpace(keyBase64) || string.IsNullOrWhiteSpace(ivBase64))
            throw new InvalidOperationException("AES Key or IV not configured properly in appsettings.json.");
        _key = Convert.FromBase64String(keyBase64);
        _iv = Convert.FromBase64String(ivBase64);
        if (_key.Length != 32 || _iv.Length != 16)
            throw new InvalidOperationException("AES Key must be 32 bytes (256 bits) and IV must be 16 bytes (128 bits).");
    }

    public async Task Invoke(HttpContext context)
    {
        Endpoint? endpoint = context.GetEndpoint();
        bool shouldProtect = endpoint?.Metadata.GetMetadata<AesProtectionAttribute>() != null;
        if (shouldProtect)
        {
            await _next(context);
            return;
        }

        // --- Decrypt request body if needed ---
        if (context.Request.ContentLength > 0 && 
            (context.Request.Method == "POST" || context.Request.Method == "PUT" || context.Request.Method == "PATCH"))
        {
            context.Request.EnableBuffering();
            using StreamReader reader = new (context.Request.Body, Encoding.UTF8, leaveOpen: true);
            string cipherText = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;
            if (!string.IsNullOrWhiteSpace(cipherText))
            {
                string plainJson = DecryptString(cipherText);
                byte[]? bytes = Encoding.UTF8.GetBytes(plainJson);
                context.Request.Body = new MemoryStream(bytes);
            }
        }

        // --- Capture and encrypt response ---
        Stream originalBody = context.Response.Body;
        using MemoryStream memStream = new();
        context.Response.Body = memStream;

        await _next(context);

        memStream.Position = 0;
        string plainResponse = await new StreamReader(memStream).ReadToEndAsync();

        // Only encrypt if the response is not empty (to avoid encrypting empty responses)
        if (!string.IsNullOrWhiteSpace(plainResponse))
        {
            string cipher = EncryptString(plainResponse);
            context.Response.Body = originalBody;
            context.Response.ContentType = "text/plain";
            context.Response.ContentLength = Encoding.UTF8.GetByteCount(cipher);
            await context.Response.WriteAsync(cipher);
        }
        else
        {
            // If empty, just restore original body
            context.Response.Body = originalBody;
        }
    }

    private string EncryptString(string plainText)
    {
        using Aes aes = Aes.Create();
        aes.Key = _key;
        aes.IV = _iv;
        ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

        using MemoryStream ms = new();
        using CryptoStream cs = new(ms, encryptor, CryptoStreamMode.Write);
        using StreamWriter sw = new(cs, Encoding.UTF8);
        sw.Write(plainText);
        sw.Flush();
        cs.FlushFinalBlock();
        return Convert.ToBase64String(ms.ToArray());
    }

    private string DecryptString(string cipherText)
    {
        byte[] buffer = Convert.FromBase64String(cipherText);
        using Aes aes = Aes.Create();
        aes.Key = _key;
        aes.IV = _iv;
        ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
        using MemoryStream ms = new(buffer);
        using CryptoStream cs = new(ms, decryptor, CryptoStreamMode.Read);
        using StreamReader sr = new(cs, Encoding.UTF8);
        return sr.ReadToEnd();
    }
}
