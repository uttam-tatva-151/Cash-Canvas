using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Security.Cryptography;
using System.Text.Json;

namespace CashCanvas.WebApi.Attributes
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class AesProtectionAttribute : Attribute
    {
        // private readonly byte[] _key;
        // private readonly byte[] _iv;

        // public AesProtectionAttribute(IConfiguration configuration)
        // {
        //     ArgumentNullException.ThrowIfNull(configuration);

        //     try
        //     {
        //         string? keyBase64 = configuration["AesEncryption:Key"];
        //         string? ivBase64 = configuration["AesEncryption:IV"];

        //         if (string.IsNullOrWhiteSpace(keyBase64) || string.IsNullOrWhiteSpace(ivBase64))
        //             throw new InvalidOperationException("AES Key or IV not configured properly in appsettings.json.");

        //         _key = Convert.FromBase64String(keyBase64);
        //         _iv = Convert.FromBase64String(ivBase64);

        //         if (_key.Length != 32 || _iv.Length != 16)
        //             throw new InvalidOperationException("AES Key must be 32 bytes (256 bits) and IV must be 16 bytes (128 bits).");
        //     }
        //     catch (FormatException ex)
        //     {
        //         throw new InvalidOperationException("AES Key or IV is not a valid Base64 string.", ex);
        //     }
        //     catch (Exception ex)
        //     {
        //         throw new InvalidOperationException("An error occurred while configuring AES protection.", ex);
        //     }
        // }

        // private string EncryptString(string plainText)
        // {
        //     ArgumentNullException.ThrowIfNull(plainText);

        //     using Aes aes = Aes.Create();
        //     aes.Key = _key;
        //     aes.IV = _iv;
        //     ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

        //     using MemoryStream ms = new();
        //     using CryptoStream cs = new(ms, encryptor, CryptoStreamMode.Write);
        //     using StreamWriter sw = new(cs, Encoding.UTF8);
        //     sw.Write(plainText);
        //     sw.Flush();
        //     cs.FlushFinalBlock();
        //     return Convert.ToBase64String(ms.ToArray());
        // }

        // private string DecryptString(string cipherText)
        // {
        //     ArgumentNullException.ThrowIfNull(cipherText);

        //     byte[] buffer = Convert.FromBase64String(cipherText);

        //     using Aes aes = Aes.Create();
        //     aes.Key = _key;
        //     aes.IV = _iv;
        //     ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);

        //     using MemoryStream ms = new(buffer);
        //     using CryptoStream cs = new(ms, decryptor, CryptoStreamMode.Read);
        //     using StreamReader sr = new(cs, Encoding.UTF8);
        //     return sr.ReadToEnd();
        // }

        // public void OnResourceExecuting(ResourceExecutingContext context)
        // {
        //     HttpRequest request = context.HttpContext.Request;
        //     if (request.ContentLength > 0 && (request.Method == "POST" || request.Method == "PUT" || request.Method == "PATCH"))
        //     {
        //         request.EnableBuffering();
        //         using StreamReader reader = new(request.Body, Encoding.UTF8, leaveOpen: true);
        //         string cipherText = reader.ReadToEnd();
        //         request.Body.Position = 0;

        //         if (!string.IsNullOrWhiteSpace(cipherText))
        //         {
        //             string plainJson = DecryptString(cipherText);

        //             // Debug log
        //             Console.WriteLine("Decrypted JSON: " + plainJson);

        //             byte[] bytes = Encoding.UTF8.GetBytes(plainJson);
        //             request.Body = new MemoryStream(bytes);
        //         }
        //     }
        // }

        // public void OnResourceExecuted(ResourceExecutedContext context)
        // {
        //     Console.WriteLine("AesProtectionAttribute: OnResourceExecuted called");
        //     // Handle ObjectResult, NotFoundObjectResult, OkObjectResult, etc.
        //     if (context.Result is ObjectResult objResult)
        //     {
        //         string json = JsonSerializer.Serialize(objResult.Value);
        //         string cipher = EncryptString(json);
        //         // context.Result = new ObjectResult(cipher);
        //         context.Result = new ContentResult
        //         {
        //             Content = cipher,
        //             ContentType = "text/plain",
        //             StatusCode = objResult.StatusCode
        //         };
        //     }
        //     // Handle JsonResult (if you use return Json(...))
        //     else if (context.Result is JsonResult jsonResult)
        //     {
        //         string json = JsonSerializer.Serialize(jsonResult.Value);
        //         string cipher = EncryptString(json);
        //         context.Result = new ContentResult
        //         {
        //             Content = cipher,
        //             ContentType = "text/plain",
        //             StatusCode = jsonResult.StatusCode ?? 200
        //         };
        //     }
        //     // Handle ContentResult (if you use return Content(...))
        //     else if (context.Result is ContentResult contentResult)
        //     {
        //         string content = contentResult.Content ?? "";
        //         string cipher = EncryptString(content);
        //         context.Result = new ContentResult
        //         {
        //             Content = cipher,
        //             ContentType = "text/plain",
        //             StatusCode = contentResult.StatusCode
        //         };
        //     }
        // }
    }
}