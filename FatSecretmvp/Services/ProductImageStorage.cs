using System.IO;

namespace FatSecretmvp.Services;

public static class ProductImageStorage
{
    private static readonly string ImagesFolder = Path.Combine(
        Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData),
        "FatSecretmvp",
        "ProductImages");

    public static string SaveImage(string sourcePath)
    {
        Directory.CreateDirectory(ImagesFolder);

        string extension = Path.GetExtension(sourcePath);

        string fileName = Guid.NewGuid().ToString() + extension;

        string destinationPath = Path.Combine(
            ImagesFolder,
            fileName);

        File.Copy(sourcePath, destinationPath, true);

        return destinationPath;
    }
}