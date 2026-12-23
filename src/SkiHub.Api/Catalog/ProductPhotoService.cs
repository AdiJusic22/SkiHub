using Microsoft.EntityFrameworkCore;
using SkiHub.Api.Data;
using SkiaSharp;

namespace SkiHub.Api.Catalog;

public sealed class ProductPhotoService(SkiHubDbContext db)
{
    public const int MaxBytes = 2 * 1024 * 1024;
    public async Task<(byte[] Data, string ContentType)?> GetAsync(int productId)
    {
        var photo = await db.ProductPhotos.AsNoTracking().SingleOrDefaultAsync(x => x.ProductId == productId);
        return photo is null ? null : (photo.Data, photo.ContentType);
    }

    public async Task<(bool Found, string? Error)> SaveAsync(int productId, byte[] data, string? contentType)
    {
        if (!await db.Products.AnyAsync(x => x.Id == productId)) return (false, null);
        var png = data.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var jpeg = data.AsSpan().StartsWith(new byte[] { 255, 216, 255 });
        if (data.Length == 0 || data.Length > MaxBytes ||
            !(png && contentType == "image/png" || jpeg && contentType == "image/jpeg"))
            return (true, "Odaberite PNG ili JPEG sliku veličine do 2 MB.");
        using var encoded = SKData.CreateCopy(data);
        using var codec = SKCodec.Create(encoded);
        if (codec is null) return (true, "Slika nije ispravna. Odaberite drugi PNG ili JPEG fajl.");
        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0 || info.Width > 4096 || info.Height > 4096 || (long)info.Width * info.Height > 16_000_000)
            return (true, "Dimenzije slike ne smiju biti veće od 4096 × 4096 piksela.");
        using var bitmap = new SKBitmap(info.Width, info.Height);
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
            return (true, "Slika nije ispravna. Odaberite drugi PNG ili JPEG fajl.");
        var photo = await db.ProductPhotos.FindAsync(productId);
        if (photo is null) db.ProductPhotos.Add(new ProductPhoto { ProductId = productId, Data = data, ContentType = contentType! });
        else { photo.Data = data; photo.ContentType = contentType!; }
        await db.SaveChangesAsync();
        return (true, null);
    }
}
