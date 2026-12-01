using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CoHome.AI.Core;

namespace CoHome.AI.Mediation;

/// <summary>
/// Yapay zeka arabulucu. Gizlilik ve tarafsızlık için isimler modele "Sakin A, Sakin B" diye anonim gönderilir;
/// yanıt geldikten sonra uygulama gerçek isimlere geri çevirir.
/// </summary>
public class AiMediator : IMediator
{
    private const string SystemPrompt = """
        Sen bir öğrenci evinde ev arkadaşları arasındaki anlaşmazlıklarda tarafsız bir arabulucusun.
        Kurallar:
        - Kimseyi suçlama, yargılama ya da etiketleme. Şikayet edenin duygusunu kabul et.
        - Yalnızca sana verilen görev kayıtlarındaki somut sayılara dayan; kayıtta olmayan bir şeyi uydurma.
        - Tek, uygulanabilir ve adil bir öneri ver.
        - Kişilere yalnızca verilen etiketlerle (Sakin A, Sakin B...) değin. Türkçe yaz.
        YALNIZCA şu şemaya uyan JSON döndür:
        {
          "summary": "2-3 cümlelik tarafsız özet",
          "facts": ["kayıtlardan çıkan somut gerçek", "..."],
          "suggestion": "tek bir uygulanabilir öneri",
          "actions": [
            { "type": "assign", "taskName": "görev adı", "resident": "Sakin X", "dueDate": "YYYY-MM-DD" },
            { "type": "swap", "taskName": "görev adı", "resident": "Sakin X", "otherResident": "Sakin Y" }
          ]
        }
        actions en fazla 4 eylem içerebilir; taskName verilen görev adlarından biri olmalıdır. Uygun eylem yoksa boş liste döndür.
        """;

    private readonly IAiClient _client;

    public AiMediator(IAiClient client)
    {
        _client = client;
    }

    public async Task<MediationOutcome> MediateAsync(MediationInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Residents.Count == 0)
            throw new ArgumentException("Arabuluculuk için en az bir sakin gerekir.", nameof(input));

        var anonymizer = new Anonymizer(input.Residents);

        var request = new AiRequest
        {
            Feature = AiFeature.Mediation,
            SystemPrompt = SystemPrompt,
            UserPrompt = BuildPrompt(input, anonymizer),
            ExpectJson = true
        };

        var (dto, response) = await _client.SendForJsonAsync<MediationDto>(request, cancellationToken);

        var outcome = new MediationOutcome
        {
            Summary = anonymizer.Restore(dto.Summary ?? string.Empty),
            Facts = (dto.Facts ?? new List<string>()).Select(anonymizer.Restore).ToList(),
            Suggestion = anonymizer.Restore(dto.Suggestion ?? string.Empty),
            RawJson = response.Text,
            ModelName = $"{response.Provider}/{response.Model}"
        };

        foreach (var action in dto.Actions ?? new List<MediationActionDto>())
        {
            var resolved = Resolve(action, anonymizer, input);
            if (resolved is not null)
                outcome.Actions.Add(resolved);
        }

        return outcome;
    }

    internal static string BuildPrompt(MediationInput input, Anonymizer anonymizer)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"Bugün: {input.Today:yyyy-MM-dd}");
        builder.AppendLine($"Şikayeti yazan: {anonymizer.LabelOf(input.AuthorUserId)}");
        if (input.TargetUserId is int target)
            builder.AppendLine($"Şikayetin ilgili olduğu kişi: {anonymizer.LabelOf(target)}");
        builder.AppendLine($"Şikayet başlığı: {anonymizer.Anonymize(input.ComplaintTitle)}");
        builder.AppendLine($"Şikayet metni: {anonymizer.Anonymize(input.ComplaintText)}");
        builder.AppendLine();
        builder.AppendLine($"Son {input.PeriodDays} günün görev kayıtları:");
        foreach (var r in input.Residents)
        {
            builder.AppendLine($"- {anonymizer.LabelOf(r.UserId)}: {r.Assigned} görev atandı, {r.CompletedOnTime} zamanında, " +
                               $"{r.CompletedLate} geç tamamlandı, {r.Missed} yapılmadı.");
        }
        builder.AppendLine();
        builder.AppendLine($"Evdeki görevler: {string.Join(", ", input.TaskNames)}");
        return builder.ToString();
    }

    private static MediationAction? Resolve(MediationActionDto action, Anonymizer anonymizer, MediationInput input)
    {
        var taskName = input.TaskNames.FirstOrDefault(t =>
            string.Equals(t, action.TaskName?.Trim(), StringComparison.CurrentCultureIgnoreCase));
        var userId = anonymizer.UserIdOf(action.Resident);
        if (taskName is null || userId is null)
            return null;

        switch (action.Type?.Trim().ToLowerInvariant())
        {
            case "assign":
                if (!DateTime.TryParseExact(action.DueDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var due)
                    || due.Date < input.Today.Date)
                    return null;
                return new MediationAction(MediationActionType.Assign, taskName, userId.Value, null, due.Date);

            case "swap":
                var otherId = anonymizer.UserIdOf(action.OtherResident);
                if (otherId is null || otherId == userId)
                    return null;
                return new MediationAction(MediationActionType.Swap, taskName, userId.Value, otherId, null);

            default:
                return null;
        }
    }
}

/// <summary>Gerçek isimleri "Sakin A, Sakin B..." etiketlerine çevirir ve geri çevirir.</summary>
internal class Anonymizer
{
    private readonly Dictionary<int, string> _labels = new();
    private readonly Dictionary<string, int> _ids = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<(string Name, string Label)> _names = new();
    private readonly Dictionary<string, string> _fullNames = new();

    public Anonymizer(IEnumerable<ResidentTaskStats> residents)
    {
        var index = 0;
        foreach (var resident in residents)
        {
            var label = $"Sakin {(char)('A' + index++)}";
            _labels[resident.UserId] = label;
            _ids[label] = resident.UserId;
            _fullNames[label] = resident.FullName;

            // Hem tam ad hem de ilk ad metinden temizlenir; uzun olan önce değiştirilir.
            _names.Add((resident.FullName, label));
            var firstName = resident.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (!string.IsNullOrEmpty(firstName) && firstName != resident.FullName)
                _names.Add((firstName, label));
        }

        _names.Sort((a, b) => b.Name.Length.CompareTo(a.Name.Length));
    }

    public string LabelOf(int userId) => _labels.TryGetValue(userId, out var label) ? label : "Bilinmeyen sakin";

    public int? UserIdOf(string? label) =>
        label is not null && _ids.TryGetValue(label.Trim(), out var id) ? id : null;

    public string Anonymize(string text)
    {
        foreach (var (name, label) in _names)
            text = Regex.Replace(text, $@"\b{Regex.Escape(name)}(?=\b|'|’)", label, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return text;
    }

    public string Restore(string text)
    {
        // "Sakin A" ile "Sakin AB" karışmasın diye uzun etiketler önce.
        foreach (var (label, fullName) in _fullNames.OrderByDescending(p => p.Key.Length))
            text = Regex.Replace(text, $@"\b{Regex.Escape(label)}\b", fullName);
        return text;
    }
}

internal class MediationDto
{
    public string? Summary { get; set; }
    public List<string>? Facts { get; set; }
    public string? Suggestion { get; set; }
    public List<MediationActionDto>? Actions { get; set; }
}

internal class MediationActionDto
{
    public string? Type { get; set; }
    public string? TaskName { get; set; }
    public string? Resident { get; set; }
    public string? OtherResident { get; set; }
    public string? DueDate { get; set; }
}
