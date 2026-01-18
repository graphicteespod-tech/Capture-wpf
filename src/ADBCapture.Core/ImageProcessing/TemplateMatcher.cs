namespace ADBCapture.Core.ImageProcessing;

/// <summary>
/// Result of a template matching operation.
/// </summary>
/// <param name="X">X coordinate of match (top-left corner)</param>
/// <param name="Y">Y coordinate of match (top-left corner)</param>
/// <param name="Confidence">Match confidence (0.0 to 1.0)</param>
public readonly record struct MatchResult(int X, int Y, double Confidence)
{
    /// <summary>Center X coordinate of the matched region.</summary>
    public int CenterX(int templateWidth) => X + templateWidth / 2;
    
    /// <summary>Center Y coordinate of the matched region.</summary>
    public int CenterY(int templateHeight) => Y + templateHeight / 2;
    
    /// <summary>Check if confidence meets threshold.</summary>
    public bool IsMatch(double threshold = 0.9) => Confidence >= threshold;
}

/// <summary>
/// AOT-safe template matching using Sum of Absolute Differences (SAD).
/// No external dependencies, pure Span-based implementation.
/// </summary>
public static class TemplateMatcher
{
    /// <summary>
    /// Finds the best match of a template image within a source image.
    /// Uses Sum of Absolute Differences (SAD) algorithm.
    /// </summary>
    /// <param name="source">Source image RGBA pixels</param>
    /// <param name="srcWidth">Source image width</param>
    /// <param name="srcHeight">Source image height</param>
    /// <param name="template">Template image RGBA pixels</param>
    /// <param name="tplWidth">Template width</param>
    /// <param name="tplHeight">Template height</param>
    /// <param name="threshold">Minimum confidence threshold (0.0 to 1.0)</param>
    /// <returns>Best match result, or null if no match above threshold</returns>
    public static MatchResult? FindTemplate(
        ReadOnlySpan<byte> source, int srcWidth, int srcHeight,
        ReadOnlySpan<byte> template, int tplWidth, int tplHeight,
        double threshold = 0.85)
    {
        if (tplWidth > srcWidth || tplHeight > srcHeight)
            return null;
        
        if (source.Length < srcWidth * srcHeight * 4 || 
            template.Length < tplWidth * tplHeight * 4)
            return null;
        
        double bestConfidence = 0;
        int bestX = 0, bestY = 0;
        
        int searchWidth = srcWidth - tplWidth + 1;
        int searchHeight = srcHeight - tplHeight + 1;
        
        // Maximum possible SAD (all pixels max difference)
        double maxSad = tplWidth * tplHeight * 3 * 255.0;
        
        for (int y = 0; y < searchHeight; y++)
        {
            for (int x = 0; x < searchWidth; x++)
            {
                double sad = ComputeSAD(source, srcWidth, x, y, template, tplWidth, tplHeight);
                double confidence = 1.0 - (sad / maxSad);
                
                if (confidence > bestConfidence)
                {
                    bestConfidence = confidence;
                    bestX = x;
                    bestY = y;
                    
                    // Early exit for perfect match
                    if (confidence >= 0.999) 
                        return new MatchResult(bestX, bestY, bestConfidence);
                }
            }
        }
        
        return bestConfidence >= threshold 
            ? new MatchResult(bestX, bestY, bestConfidence) 
            : null;
    }
    
    /// <summary>
    /// Finds all matches of a template above the threshold.
    /// Uses non-maximum suppression to avoid overlapping results.
    /// </summary>
    public static List<MatchResult> FindAllTemplates(
        ReadOnlySpan<byte> source, int srcWidth, int srcHeight,
        ReadOnlySpan<byte> template, int tplWidth, int tplHeight,
        double threshold = 0.85,
        int maxResults = 100)
    {
        var results = new List<MatchResult>();
        
        if (tplWidth > srcWidth || tplHeight > srcHeight)
            return results;
        
        int searchWidth = srcWidth - tplWidth + 1;
        int searchHeight = srcHeight - tplHeight + 1;
        double maxSad = tplWidth * tplHeight * 3 * 255.0;
        
        // Step size for faster scanning (adjust based on template size)
        int stepX = Math.Max(1, tplWidth / 4);
        int stepY = Math.Max(1, tplHeight / 4);
        
        for (int y = 0; y < searchHeight && results.Count < maxResults; y += stepY)
        {
            for (int x = 0; x < searchWidth && results.Count < maxResults; x += stepX)
            {
                double sad = ComputeSAD(source, srcWidth, x, y, template, tplWidth, tplHeight);
                double confidence = 1.0 - (sad / maxSad);
                
                if (confidence >= threshold)
                {
                    // Refine position with local search
                    var refined = RefineMatch(source, srcWidth, srcHeight, template, tplWidth, tplHeight, x, y);
                    
                    // Check if not overlapping with existing results
                    if (!IsOverlapping(results, refined.X, refined.Y, tplWidth, tplHeight))
                    {
                        results.Add(refined);
                    }
                }
            }
        }
        
        return results;
    }
    
    /// <summary>
    /// Computes Sum of Absolute Differences between source region and template.
    /// </summary>
    private static double ComputeSAD(
        ReadOnlySpan<byte> source, int srcWidth,
        int offsetX, int offsetY,
        ReadOnlySpan<byte> template, int tplWidth, int tplHeight)
    {
        double sad = 0;
        
        for (int ty = 0; ty < tplHeight; ty++)
        {
            int srcRowStart = ((offsetY + ty) * srcWidth + offsetX) * 4;
            int tplRowStart = ty * tplWidth * 4;
            
            for (int tx = 0; tx < tplWidth; tx++)
            {
                int srcIdx = srcRowStart + tx * 4;
                int tplIdx = tplRowStart + tx * 4;
                
                // Compare RGB (skip alpha)
                sad += Math.Abs(source[srcIdx] - template[tplIdx]);         // R
                sad += Math.Abs(source[srcIdx + 1] - template[tplIdx + 1]); // G
                sad += Math.Abs(source[srcIdx + 2] - template[tplIdx + 2]); // B
            }
        }
        
        return sad;
    }
    
    /// <summary>
    /// Refines match position with pixel-level local search.
    /// </summary>
    private static MatchResult RefineMatch(
        ReadOnlySpan<byte> source, int srcWidth, int srcHeight,
        ReadOnlySpan<byte> template, int tplWidth, int tplHeight,
        int startX, int startY)
    {
        double maxSad = tplWidth * tplHeight * 3 * 255.0;
        double bestConfidence = 0;
        int bestX = startX, bestY = startY;
        
        // Search in 3x3 neighborhood
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                int x = startX + dx;
                int y = startY + dy;
                
                if (x < 0 || y < 0 || x + tplWidth > srcWidth || y + tplHeight > srcHeight)
                    continue;
                
                double sad = ComputeSAD(source, srcWidth, x, y, template, tplWidth, tplHeight);
                double confidence = 1.0 - (sad / maxSad);
                
                if (confidence > bestConfidence)
                {
                    bestConfidence = confidence;
                    bestX = x;
                    bestY = y;
                }
            }
        }
        
        return new MatchResult(bestX, bestY, bestConfidence);
    }
    
    /// <summary>
    /// Checks if a position overlaps with existing results.
    /// </summary>
    private static bool IsOverlapping(List<MatchResult> results, int x, int y, int width, int height)
    {
        foreach (var result in results)
        {
            if (Math.Abs(result.X - x) < width / 2 && Math.Abs(result.Y - y) < height / 2)
                return true;
        }
        return false;
    }
}
