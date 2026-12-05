namespace Syllabits.Models;

public sealed record UserProfile(
    string DisplayName = "Alex",
    string AvatarColor = "brand-600",
    ThemePreference Theme = ThemePreference.System,
    string[]? ExamKeywords = null);

public enum ThemePreference { System, Light, Dark }
