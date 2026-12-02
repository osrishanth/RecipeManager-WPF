using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RecipeManager.Models;

public class Recipe : INotifyPropertyChanged
{
    private int _recipeId;
    private string _recipeName = string.Empty;
    private string _description = string.Empty;
    private string _imagePath = string.Empty;
    private string _cuisine = "Indian";
    private string _category = "Dinner";
    private int _preparationTime = 15;
    private int _cookingTime = 30;
    private int _servings = 4;
    private DifficultyLevel _difficulty = DifficultyLevel.Medium;
    private string _youTubeUrl = string.Empty;
    private bool _isFavorite;
    private string _dietaryTags = "Vegetarian";
    private string _cookingTips = string.Empty;
    private DateTime _createdAt = DateTime.Now;

    public int RecipeId
    {
        get => _recipeId;
        set => SetProperty(ref _recipeId, value);
    }

    public string RecipeName
    {
        get => _recipeName;
        set => SetProperty(ref _recipeName, value);
    }

    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    public string ImagePath
    {
        get => _imagePath;
        set
        {
            if (SetProperty(ref _imagePath, value))
            {
                OnPropertyChanged(nameof(DisplayImageUrl));
            }
        }
    }

    public string Cuisine
    {
        get => _cuisine;
        set => SetProperty(ref _cuisine, value);
    }

    public string Category
    {
        get => _category;
        set => SetProperty(ref _category, value);
    }

    public int PreparationTime
    {
        get => _preparationTime;
        set
        {
            if (SetProperty(ref _preparationTime, value))
            {
                OnPropertyChanged(nameof(TotalTime));
                OnPropertyChanged(nameof(FormattedPrepTime));
                OnPropertyChanged(nameof(FormattedTotalTime));
            }
        }
    }

    public int CookingTime
    {
        get => _cookingTime;
        set
        {
            if (SetProperty(ref _cookingTime, value))
            {
                OnPropertyChanged(nameof(TotalTime));
                OnPropertyChanged(nameof(FormattedCookTime));
                OnPropertyChanged(nameof(FormattedTotalTime));
            }
        }
    }

    public int TotalTime => PreparationTime + CookingTime;

    public int Servings
    {
        get => _servings;
        set => SetProperty(ref _servings, value);
    }

    public DifficultyLevel Difficulty
    {
        get => _difficulty;
        set
        {
            if (SetProperty(ref _difficulty, value))
            {
                OnPropertyChanged(nameof(DifficultyName));
                OnPropertyChanged(nameof(DifficultyColor));
            }
        }
    }

    public string YouTubeUrl
    {
        get => _youTubeUrl;
        set
        {
            if (SetProperty(ref _youTubeUrl, value))
            {
                OnPropertyChanged(nameof(HasYouTubeVideo));
                OnPropertyChanged(nameof(YouTubeThumbnailUrl));
            }
        }
    }

    public bool IsFavorite
    {
        get => _isFavorite;
        set => SetProperty(ref _isFavorite, value);
    }

    public string DietaryTags
    {
        get => _dietaryTags;
        set => SetProperty(ref _dietaryTags, value);
    }

    public string CookingTips
    {
        get => _cookingTips;
        set => SetProperty(ref _cookingTips, value);
    }

    public DateTime CreatedAt
    {
        get => _createdAt;
        set => SetProperty(ref _createdAt, value);
    }

    public ObservableCollection<RecipeIngredient> Ingredients { get; set; } = new();
    public ObservableCollection<CookingStep> CookingSteps { get; set; } = new();

    // Presentation helpers
    public string FormattedTotalTime => $"{TotalTime} mins";
    public string FormattedPrepTime => $"{PreparationTime} mins";
    public string FormattedCookTime => $"{CookingTime} mins";
    public string DifficultyName => Difficulty.ToString();

    public string DifficultyColor => Difficulty switch
    {
        DifficultyLevel.Easy => "#2E7D32",   // Green
        DifficultyLevel.Medium => "#E85D04", // Orange
        DifficultyLevel.Hard => "#D90429",   // Red
        _ => "#6C757D"
    };

    public bool HasYouTubeVideo => !string.IsNullOrWhiteSpace(YouTubeUrl);

    public string DisplayImageUrl => !string.IsNullOrWhiteSpace(ImagePath) 
        ? ImagePath 
        : YouTubeThumbnailUrl;

    public string YouTubeThumbnailUrl
    {
        get
        {
            if (string.IsNullOrWhiteSpace(YouTubeUrl)) return string.Empty;
            var videoId = ExtractYouTubeId(YouTubeUrl);
            return string.IsNullOrEmpty(videoId) ? string.Empty : $"https://img.youtube.com/vi/{videoId}/hqdefault.jpg";
        }
    }

    public static string ExtractYouTubeId(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return "w2z5bL8l2t4";
        var match = System.Text.RegularExpressions.Regex.Match(
            url, 
            @"(?:youtu\.be\/|youtube\.com\/(?:embed\/|v\/|watch\?v=|watch\?.+&v=|shorts\/))([\w-]{11})", 
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (match.Success) return match.Groups[1].Value;

        // Fallback lookup if URL is a search URL or missing exact ID
        var lower = url.ToLowerInvariant();
        if (lower.Contains("potato")) return "w2z5bL8l2t4";
        if (lower.Contains("pizza")) return "sv3TXMSv6Lw";
        if (lower.Contains("pasta")) return "bJUiWdM__Qw";
        if (lower.Contains("biryani")) return "SgnP_mE5uR0";
        if (lower.Contains("dosa")) return "CCab5oh0ZOc";
        if (lower.Contains("idli")) return "4d8kYm6Y5rI";
        if (lower.Contains("paneer")) return "Jm0uJk9QcI8";
        if (lower.Contains("fried rice")) return "ZNy0eE2N3xU";
        if (lower.Contains("pancake")) return "GLdl71c33P0";
        if (lower.Contains("cake")) return "qtlhdIfojmc";
        if (lower.Contains("sandwich")) return "F01-lJ3jZ3s";
        if (lower.Contains("taco")) return "vC7q5A9k1aA";
        if (lower.Contains("burger")) return "L6yX6Oxy_VU";
        if (lower.Contains("sushi")) return "joweVxPyr6w";
        if (lower.Contains("ramen")) return "o3K4G9w6g9A";
        if (lower.Contains("salad")) return "gXW0Y_4Nf8A";

        return "w2z5bL8l2t4";
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
