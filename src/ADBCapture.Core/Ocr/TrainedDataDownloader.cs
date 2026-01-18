namespace ADBCapture.Core.Ocr;

/// <summary>
/// Downloads Tesseract trained data files from GitHub tessdata repository.
/// </summary>
public static class TrainedDataDownloader
{
    private const string TessdataBaseUrl = "https://github.com/tesseract-ocr/tessdata/raw/main";
    
    /// <summary>
    /// Ensures trained data file exists, downloads if missing.
    /// </summary>
    /// <param name="tessdataPath">Path to tessdata folder</param>
    /// <param name="language">Language code (e.g., "vie", "eng")</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>True if file exists or downloaded successfully</returns>
    public static async Task<bool> EnsureTrainedDataAsync(
        string tessdataPath,
        string language,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tessdataPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(language);
        
        string filePath = Path.Combine(tessdataPath, $"{language}.traineddata");
        
        if (File.Exists(filePath))
            return true;
        
        Directory.CreateDirectory(tessdataPath);
        
        string downloadUrl = $"{TessdataBaseUrl}/{language}.traineddata";
        
        using var httpClient = new HttpClient();
        httpClient.Timeout = TimeSpan.FromMinutes(5);
        
        try
        {
            using var response = await httpClient.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            await using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 81920, useAsync: true);
            await response.Content.CopyToAsync(fileStream, cancellationToken);
            
            return true;
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (TaskCanceledException)
        {
            // Clean up partial download
            if (File.Exists(filePath))
                File.Delete(filePath);
            return false;
        }
    }
    
    /// <summary>
    /// Downloads multiple language trained data files.
    /// </summary>
    public static async Task<Dictionary<string, bool>> EnsureMultipleTrainedDataAsync(
        string tessdataPath,
        IEnumerable<string> languages,
        CancellationToken cancellationToken = default)
    {
        var results = new Dictionary<string, bool>();
        
        foreach (var lang in languages)
        {
            results[lang] = await EnsureTrainedDataAsync(tessdataPath, lang, cancellationToken);
        }
        
        return results;
    }
    
    /// <summary>
    /// Gets the default tessdata path (app directory/tessdata).
    /// </summary>
    public static string GetDefaultTessdataPath()
    {
        string appDir = AppContext.BaseDirectory;
        return Path.Combine(appDir, "tessdata");
    }
}
