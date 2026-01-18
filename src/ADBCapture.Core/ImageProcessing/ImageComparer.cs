namespace ADBCapture.Core.ImageProcessing;

/// <summary>
/// Compares images and computes differences.
/// AOT-safe, pure Span-based implementation.
/// </summary>
public static class ImageComparer
{
    /// <summary>
    /// Computes similarity between two images of the same size.
    /// </summary>
    /// <param name="image1">First image RGBA pixels</param>
    /// <param name="image2">Second image RGBA pixels</param>
    /// <param name="width">Image width</param>
    /// <param name="height">Image height</param>
    /// <returns>Similarity score (0.0 = completely different, 1.0 = identical)</returns>
    public static double ComputeSimilarity(
        ReadOnlySpan<byte> image1,
        ReadOnlySpan<byte> image2,
        int width, int height)
    {
        int pixelCount = width * height;
        int expectedLength = pixelCount * 4;
        
        if (image1.Length < expectedLength || image2.Length < expectedLength)
            return 0;
        
        long totalDiff = 0;
        long maxDiff = (long)pixelCount * 3 * 255; // RGB channels
        
        for (int i = 0; i < expectedLength; i += 4)
        {
            totalDiff += Math.Abs(image1[i] - image2[i]);         // R
            totalDiff += Math.Abs(image1[i + 1] - image2[i + 1]); // G
            totalDiff += Math.Abs(image1[i + 2] - image2[i + 2]); // B
        }
        
        return 1.0 - (double)totalDiff / maxDiff;
    }
    
    /// <summary>
    /// Computes similarity for a specific region.
    /// </summary>
    public static double ComputeRegionSimilarity(
        ReadOnlySpan<byte> image1, int width1,
        ReadOnlySpan<byte> image2, int width2,
        int x, int y, int regionWidth, int regionHeight)
    {
        long totalDiff = 0;
        long maxDiff = (long)regionWidth * regionHeight * 3 * 255;
        
        for (int ry = 0; ry < regionHeight; ry++)
        {
            int row1Start = ((y + ry) * width1 + x) * 4;
            int row2Start = ((y + ry) * width2 + x) * 4;
            
            for (int rx = 0; rx < regionWidth; rx++)
            {
                int idx1 = row1Start + rx * 4;
                int idx2 = row2Start + rx * 4;
                
                totalDiff += Math.Abs(image1[idx1] - image2[idx2]);
                totalDiff += Math.Abs(image1[idx1 + 1] - image2[idx2 + 1]);
                totalDiff += Math.Abs(image1[idx1 + 2] - image2[idx2 + 2]);
            }
        }
        
        return 1.0 - (double)totalDiff / maxDiff;
    }
    
    /// <summary>
    /// Creates a diff image highlighting differences.
    /// Returns new byte array with highlighted pixels.
    /// </summary>
    public static byte[] CreateDiffImage(
        ReadOnlySpan<byte> image1,
        ReadOnlySpan<byte> image2,
        int width, int height,
        byte diffThreshold = 30)
    {
        int length = width * height * 4;
        byte[] result = new byte[length];
        
        for (int i = 0; i < length; i += 4)
        {
            int rDiff = Math.Abs(image1[i] - image2[i]);
            int gDiff = Math.Abs(image1[i + 1] - image2[i + 1]);
            int bDiff = Math.Abs(image1[i + 2] - image2[i + 2]);
            
            int totalDiff = rDiff + gDiff + bDiff;
            
            if (totalDiff > diffThreshold * 3)
            {
                // Highlight difference in red
                result[i] = 255;     // R
                result[i + 1] = 0;   // G
                result[i + 2] = 0;   // B
                result[i + 3] = 255; // A
            }
            else
            {
                // Keep original from image1 (dimmed)
                result[i] = (byte)(image1[i] / 2);
                result[i + 1] = (byte)(image1[i + 1] / 2);
                result[i + 2] = (byte)(image1[i + 2] / 2);
                result[i + 3] = 255;
            }
        }
        
        return result;
    }
    
    /// <summary>
    /// Checks if two images are identical within tolerance.
    /// </summary>
    public static bool AreIdentical(
        ReadOnlySpan<byte> image1,
        ReadOnlySpan<byte> image2,
        int width, int height,
        double tolerance = 0.99)
    {
        return ComputeSimilarity(image1, image2, width, height) >= tolerance;
    }
    
    /// <summary>
    /// Counts the number of different pixels.
    /// </summary>
    public static int CountDifferentPixels(
        ReadOnlySpan<byte> image1,
        ReadOnlySpan<byte> image2,
        int width, int height,
        byte threshold = 10)
    {
        int diffCount = 0;
        int length = width * height * 4;
        
        for (int i = 0; i < length; i += 4)
        {
            int diff = Math.Abs(image1[i] - image2[i]) +
                       Math.Abs(image1[i + 1] - image2[i + 1]) +
                       Math.Abs(image1[i + 2] - image2[i + 2]);
            
            if (diff > threshold * 3)
                diffCount++;
        }
        
        return diffCount;
    }
}
