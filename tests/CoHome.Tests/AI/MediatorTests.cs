using CoHome.AI.Clients;
using CoHome.AI.Core;
using CoHome.AI.Mediation;

namespace CoHome.Tests.AI;

public class MediatorTests
{
    private static MediationInput Input() => new()
    {
        ComplaintTitle = "Bulaşıklar birikiyor",
        ComplaintText = "Can mutfağı hiç temizlemiyor, Deniz de bu yüzden çok yoruldu.",
        AuthorUserId = 4,
        Residents =
        [
            new ResidentTaskStats(1, "Ayşe Yılmaz", 2, 2, 0, 0),
            new ResidentTaskStats(2, "Burak Demir", 2, 2, 0, 0),
            new ResidentTaskStats(3, "Can Kaya", 2, 0, 1, 1),
            new ResidentTaskStats(4, "Deniz Arslan", 2, 2, 0, 0)
        ],
        TaskNames = ["Mutfak temizliği", "Banyo temizliği"],
        Today = new DateTime(2026, 12, 1)
    };

    [Fact]
    public void Prompt_DoesNotContainRealNames()
    {
        var input = Input();
        var prompt = AiMediator.BuildPrompt(input, new Anonymizer(input.Residents));

        Assert.DoesNotContain("Can", prompt.Replace("Sakin", ""));
        Assert.DoesNotContain("Deniz", prompt);
        Assert.Contains("Sakin C mutfağı hiç temizlemiyor", prompt);
        Assert.Contains("Şikayeti yazan: Sakin D", prompt);
    }

    [Fact]
    public async Task DemoMode_ActionsAreMappedBackToRealUsers()
    {
        var outcome = await new AiMediator(new FakeAiClient()).MediateAsync(Input());

        Assert.Equal(2, outcome.Actions.Count);
        Assert.All(outcome.Actions, a =>
        {
            Assert.Equal(MediationActionType.Assign, a.Type);
            Assert.Equal(3, a.UserId);
            Assert.Equal("Mutfak temizliği", a.TaskName);
        });
        Assert.Contains("Can Kaya", outcome.Suggestion);
        Assert.DoesNotContain("Sakin C", outcome.Suggestion);
    }

    [Fact]
    public async Task InvalidActions_AreDropped()
    {
        var fake = new FakeAiClient();
        fake.SetResponse(AiFeature.Mediation, """
            { "summary": "Özet", "facts": [], "suggestion": "Öneri",
              "actions": [
                { "type": "assign", "taskName": "Cam silme", "resident": "Sakin A", "dueDate": "2026-12-10" },
                { "type": "assign", "taskName": "Mutfak temizliği", "resident": "Sakin Z", "dueDate": "2026-12-10" },
                { "type": "assign", "taskName": "Mutfak temizliği", "resident": "Sakin A", "dueDate": "2026-11-01" },
                { "type": "swap", "taskName": "Banyo temizliği", "resident": "Sakin A", "otherResident": "Sakin A" },
                { "type": "swap", "taskName": "banyo temizliği", "resident": "Sakin A", "otherResident": "Sakin B" }
              ] }
            """);

        var outcome = await new AiMediator(fake).MediateAsync(Input());

        var action = Assert.Single(outcome.Actions);
        Assert.Equal(MediationActionType.Swap, action.Type);
        Assert.Equal(1, action.UserId);
        Assert.Equal(2, action.OtherUserId);
        Assert.Equal("Banyo temizliği", action.TaskName);
    }
}
