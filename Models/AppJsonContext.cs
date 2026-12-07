using System.Text.Json;
using System.Text.Json.Serialization;

namespace Syllabits.Models;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Course))]
[JsonSerializable(typeof(List<Course>))]
[JsonSerializable(typeof(Session))]
[JsonSerializable(typeof(List<Session>))]
[JsonSerializable(typeof(PracticeCard))]
[JsonSerializable(typeof(List<PracticeCard>))]
[JsonSerializable(typeof(UserProfile))]
[JsonSerializable(typeof(PomodoroPreferences))]
public sealed partial class AppJsonContext : JsonSerializerContext;
