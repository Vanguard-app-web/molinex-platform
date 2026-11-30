using System.Security.Cryptography;
using System.Text;
namespace Molinex.Platform.CommercialEngagement.Domain.Model.ValueObjects;
public sealed record PurchaseRecoveryToken {
 public string Hash {get;}
 public PurchaseRecoveryToken(string hash){if(hash.Length!=64)throw new ArgumentException("Invalid token hash.");Hash=hash;}
 public static PurchaseRecoveryToken FromSecret(string token)=>new(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))));
 public bool Matches(string token)=>CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Hash),Encoding.UTF8.GetBytes(FromSecret(token).Hash));
}
