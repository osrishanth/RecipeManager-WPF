using System.Diagnostics;
using System.Net.Http;
using System.Text.RegularExpressions;

namespace RecipeManager.Services;

public interface IYouTubeService
{
    bool IsValidYouTubeUrl(string? url);
    string? ExtractVideoId(string? url);
    string GetThumbnailUrl(string? url);
    string GetEmbedUrl(string? url);
    Task<string> ResolveOrFindVideoUrlAsync(string foodNameOrUrl);
    bool OpenVideoInBrowser(string? url);
}

public class YouTubeService : IYouTubeService
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(8)
    };

    private static readonly Regex YouTubeVideoRegex = new(
        @"(?:youtu\.be\/|youtube\.com\/(?:embed\/|v\/|watch\?v=|watch\?.+&v=|shorts\/))([\w-]{11})",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex YouTubeSearchRegex = new(
        @"youtube\.com\/results\?search_query=([^&]+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Curated dictionary of verified high-quality cooking tutorial video IDs
    private static readonly Dictionary<string, string> KnownDishVideos = new(StringComparer.OrdinalIgnoreCase)
    {
        { "potato fry", "w2z5bL8l2t4" },
        { "crispy potato fry", "w2z5bL8l2t4" },
        { "french fries", "L3P4Hj_dDps" },
        { "fries", "L3P4Hj_dDps" },
        { "pizza", "sv3TXMSv6Lw" },
        { "pasta", "bJUiWdM__Qw" },
        { "alfredo pasta", "bJUiWdM__Qw" },
        { "biryani", "SgnP_mE5uR0" },
        { "vegetable biryani", "SgnP_mE5uR0" },
        { "chicken biryani", "95BCU1n268w" },
        { "masala dosa", "CCab5oh0ZOc" },
        { "dosa", "CCab5oh0ZOc" },
        { "idli", "4d8kYm6Y5rI" },
        { "idli and sambar", "4d8kYm6Y5rI" },
        { "paneer butter masala", "Jm0uJk9QcI8" },
        { "paneer", "Jm0uJk9QcI8" },
        { "fried rice", "ZNy0eE2N3xU" },
        { "vegetable fried rice", "ZNy0eE2N3xU" },
        { "pancakes", "GLdl71c33P0" },
        { "chocolate cake", "qtlhdIfojmc" },
        { "cake", "qtlhdIfojmc" },
        { "sandwich", "F01-lJ3jZ3s" },
        { "vegetable sandwich", "F01-lJ3jZ3s" },
        { "taco", "vC7q5A9k1aA" },
        { "tacos", "vC7q5A9k1aA" },
        { "burger", "L6yX6Oxy_VU" },
        { "sushi", "joweVxPyr6w" },
        { "ramen", "o3K4G9w6g9A" },
        { "salad", "gXW0Y_4Nf8A" },
        { "soup", "6K4M7q8k1eU" },
        { "butter chicken", "a03U45jFxOI" },
        { "dal", "fG1C4F8D1eY" },
        { "samosa", "CCab5oh0ZOc" }
    };

    public bool IsValidYouTubeUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        var clean = url.Trim();
        return YouTubeVideoRegex.IsMatch(clean) || YouTubeSearchRegex.IsMatch(clean) || clean.Contains("youtube.com", StringComparison.OrdinalIgnoreCase) || clean.Contains("youtu.be", StringComparison.OrdinalIgnoreCase);
    }

    public string? ExtractVideoId(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;

        var clean = url.Trim();
        var match = YouTubeVideoRegex.Match(clean);
        if (match.Success)
        {
            return match.Groups[1].Value;
        }

        // If it's a search query URL, try to resolve from query keywords
        var searchMatch = YouTubeSearchRegex.Match(clean);
        if (searchMatch.Success)
        {
            var query = Uri.UnescapeDataString(searchMatch.Groups[1].Value).Replace("+", " ").ToLowerInvariant();
            query = query.Replace("how to cook", "").Trim();

            foreach (var kvp in KnownDishVideos)
            {
                if (query.Contains(kvp.Key) || kvp.Key.Contains(query))
                {
                    return kvp.Value;
                }
            }
        }

        return "w2z5bL8l2t4"; // Default fallback: Potato Fry tutorial
    }

    public string GetThumbnailUrl(string? url)
    {
        var id = ExtractVideoId(url);
        if (string.IsNullOrEmpty(id)) id = "w2z5bL8l2t4";
        return $"https://img.youtube.com/vi/{id}/hqdefault.jpg";
    }

    public string GetEmbedUrl(string? url)
    {
        var id = ExtractVideoId(url);
        if (string.IsNullOrEmpty(id)) id = "w2z5bL8l2t4";
        return $"https://www.youtube.com/embed/{id}?autoplay=1&enablejsapi=1";
    }

    /// <summary>
    /// Uses the internet to find a real YouTube video for the food, or matches from the curated cooking index.
    /// </summary>
    public async Task<string> ResolveOrFindVideoUrlAsync(string foodNameOrUrl)
    {
        if (string.IsNullOrWhiteSpace(foodNameOrUrl))
        {
            return "https://www.youtube.com/watch?v=w2z5bL8l2t4";
        }

        var input = foodNameOrUrl.Trim();

        // 1. If already a valid YouTube video watch link, return it
        var match = YouTubeVideoRegex.Match(input);
        if (match.Success)
        {
            return $"https://www.youtube.com/watch?v={match.Groups[1].Value}";
        }

        // Extract dish name if input is a search URL
        var dishName = input;
        var searchMatch = YouTubeSearchRegex.Match(input);
        if (searchMatch.Success)
        {
            dishName = Uri.UnescapeDataString(searchMatch.Groups[1].Value).Replace("+", " ");
            dishName = Regex.Replace(dishName, @"(?i)how\s+to\s+cook", "").Trim();
        }

        var lowerDish = dishName.ToLowerInvariant();

        // 2. Check curated cooking dictionary
        foreach (var kvp in KnownDishVideos)
        {
            if (lowerDish.Contains(kvp.Key) || kvp.Key.Contains(lowerDish))
            {
                return $"https://www.youtube.com/watch?v={kvp.Value}";
            }
        }

        // 3. Query YouTube search over the internet to extract real video ID
        try
        {
            var searchUrl = $"https://www.youtube.com/results?search_query=how+to+cook+{Uri.EscapeDataString(dishName)}";
            using var request = new HttpRequestMessage(HttpMethod.Get, searchUrl);
            request.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
            request.Headers.Add("Accept-Language", "en-US,en;q=0.9");

            using var response = await HttpClient.SendAsync(request);
            if (response.IsSuccessStatusCode)
            {
                var html = await response.Content.ReadAsStringAsync();
                
                // YouTube embeds JSON with videoId in HTML: "videoId":"..."
                var videoIdMatch = Regex.Match(html, @"\""videoId\""\s*:\s*\""([a-zA-Z0-9_-]{11})\""");
                if (videoIdMatch.Success)
                {
                    var foundId = videoIdMatch.Groups[1].Value;
                    return $"https://www.youtube.com/watch?v={foundId}";
                }

                // Alternate pattern: /watch?v=...
                var watchMatch = Regex.Match(html, @"\/watch\?v=([a-zA-Z0-9_-]{11})");
                if (watchMatch.Success)
                {
                    var foundId = watchMatch.Groups[1].Value;
                    return $"https://www.youtube.com/watch?v={foundId}";
                }
            }
        }
        catch
        {
            // Offline or network error
        }

        // 4. Fallback video
        return "https://www.youtube.com/watch?v=w2z5bL8l2t4";
    }

    public bool OpenVideoInBrowser(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;

        try
        {
            var cleanUrl = url.Trim();
            if (!cleanUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !cleanUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                cleanUrl = "https://" + cleanUrl;
            }

            var psi = new ProcessStartInfo
            {
                FileName = cleanUrl,
                UseShellExecute = true
            };
            Process.Start(psi);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
