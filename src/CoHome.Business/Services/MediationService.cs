using CoHome.AI.Core;
using CoHome.AI.Mediation;
using CoHome.DataAccess.Repositories;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CoHome.Business.Services;

/// <summary>
/// Şikayetler için yapay zeka arabulucu: görev kayıtlarını toplar, arabulucuya sorar, sonucu saklar
/// ve yönetici onaylarsa önerilen görev atamalarını tek tıkla uygular.
/// </summary>
public class MediationService : ServiceBase
{
    private const int PeriodDays = 30;

    private readonly IMediator _mediator;
    private readonly Func<DateTime> _now;

    public MediationService(IUnitOfWork unitOfWork, IMediator mediator, Func<DateTime>? now = null) : base(unitOfWork)
    {
        _mediator = mediator;
        _now = now ?? (() => DateTime.Now);
    }

    public async Task<(MediationResult Result, MediationOutcome Outcome)> AskAsync(int actorUserId, int complaintId,
        CancellationToken cancellationToken = default)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var complaint = await UnitOfWork.Repository<Post>().Query().OfType<Complaint>()
                            .FirstOrDefaultAsync(c => c.Id == complaintId, cancellationToken)
                        ?? throw new NotFoundException("Şikayet", complaintId);
        EnsureSameHouse(actor, complaint.HouseId);

        if (complaint.Status == PostStatus.Resolved)
            throw new ValidationException("Çözülmüş bir şikayet için arabulucuya sorulamaz.");

        var today = _now().Date;
        var from = today.AddDays(-PeriodDays);

        var residents = (await UnitOfWork.Repository<User>().FindAsync(u => u.HouseId == actor.HouseId && u.IsActive))
            .OrderBy(u => u.Id).ToList();
        var assignments = await UnitOfWork.Repository<TaskAssignment>().Query()
            .Where(a => a.TaskTemplate!.HouseId == actor.HouseId && a.DueDate >= from && a.DueDate <= today)
            .ToListAsync(cancellationToken);
        var taskNames = (await UnitOfWork.Repository<TaskTemplate>().FindAsync(t => t.HouseId == actor.HouseId))
            .Select(t => t.Name).ToList();

        var input = new MediationInput
        {
            ComplaintTitle = complaint.Title,
            ComplaintText = complaint.Body,
            AuthorUserId = complaint.AuthorUserId,
            TargetUserId = complaint.TargetUserId,
            Residents = residents.Select(r =>
            {
                var own = assignments.Where(a => a.AssignedUserId == r.Id).ToList();
                return new ResidentTaskStats(
                    r.Id,
                    r.FullName,
                    own.Count,
                    own.Count(a => a.Status == AssignmentStatus.Done),
                    own.Count(a => a.Status == AssignmentStatus.Late),
                    own.Count(a => a.Status == AssignmentStatus.Skipped || (a.Status == AssignmentStatus.Planned && a.DueDate < today)));
            }).ToList(),
            TaskNames = taskNames,
            Today = today,
            PeriodDays = PeriodDays
        };

        var outcome = await _mediator.MediateAsync(input, cancellationToken);

        var result = new MediationResult
        {
            ComplaintId = complaint.Id,
            Summary = Truncate(outcome.Summary, 2000),
            SuggestionJson = AiJson.Serialize(new StoredSuggestion(outcome.Facts, outcome.Suggestion, outcome.Actions)),
            ModelName = Truncate(outcome.ModelName, 50)
        };
        UnitOfWork.Repository<MediationResult>().Add(result);
        await UnitOfWork.SaveChangesAsync();

        return (result, outcome);
    }

    /// <summary>
    /// Önerilen eylemleri görev atamalarına dönüştürür. Yalnızca ev yöneticisi uygulayabilir.
    /// Dönen değer uygulanan eylem sayısıdır (uygulanamayanlar atlanır).
    /// </summary>
    public async Task<int> ApplyAsync(int actorUserId, int mediationResultId)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var result = await UnitOfWork.Repository<MediationResult>().Query()
                         .Include(m => m.Complaint)
                         .FirstOrDefaultAsync(m => m.Id == mediationResultId)
                     ?? throw new NotFoundException("Arabulucu sonucu", mediationResultId);
        EnsureSameHouse(admin, result.Complaint!.HouseId);

        if (result.IsApplied)
            throw new ValidationException("Bu öneri zaten uygulanmış.");

        var suggestion = string.IsNullOrEmpty(result.SuggestionJson)
            ? null
            : AiJson.Deserialize<StoredSuggestion>(result.SuggestionJson);

        var templates = await UnitOfWork.Repository<TaskTemplate>().FindAsync(t => t.HouseId == admin.HouseId);
        var activeIds = (await UnitOfWork.Repository<User>().FindAsync(u => u.HouseId == admin.HouseId && u.IsActive))
            .Select(u => u.Id).ToHashSet();
        var today = _now().Date;
        var applied = 0;

        foreach (var action in suggestion?.Actions ?? new List<MediationAction>())
        {
            var template = templates.FirstOrDefault(t =>
                string.Equals(t.Name, action.TaskName, StringComparison.CurrentCultureIgnoreCase));
            if (template is null || !activeIds.Contains(action.UserId))
                continue;

            if (action.Type == MediationActionType.Assign && action.DueDate is DateTime due && due >= today)
            {
                UnitOfWork.Repository<TaskAssignment>().Add(new TaskAssignment
                {
                    TaskTemplateId = template.Id,
                    AssignedUserId = action.UserId,
                    DueDate = due,
                    Source = AssignmentSource.Mediator
                });
                applied++;
            }
            else if (action.Type == MediationActionType.Swap && action.OtherUserId is int otherId && activeIds.Contains(otherId))
            {
                var first = await NextPlannedAsync(template.Id, action.UserId, today);
                var second = await NextPlannedAsync(template.Id, otherId, today);
                if (first is null || second is null)
                    continue;

                (first.AssignedUserId, second.AssignedUserId) = (second.AssignedUserId, first.AssignedUserId);
                first.Source = AssignmentSource.Mediator;
                second.Source = AssignmentSource.Mediator;
                applied++;
            }
        }

        result.AppliedAt = _now();
        result.AppliedByUserId = admin.Id;
        if (result.Complaint.Status == PostStatus.Open)
            result.Complaint.Status = PostStatus.InProgress;

        await UnitOfWork.SaveChangesAsync();
        return applied;
    }

    public async Task<List<MediationResult>> GetResultsAsync(int actorUserId, int complaintId)
    {
        var actor = await GetActiveUserAsync(actorUserId);

        return await UnitOfWork.Repository<MediationResult>().Query()
            .Include(m => m.Complaint)
            .Where(m => m.ComplaintId == complaintId && m.Complaint!.HouseId == actor.HouseId)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();
    }

    private Task<TaskAssignment?> NextPlannedAsync(int templateId, int userId, DateTime today) =>
        UnitOfWork.Repository<TaskAssignment>().Query()
            .Where(a => a.TaskTemplateId == templateId && a.AssignedUserId == userId
                        && a.Status == AssignmentStatus.Planned && a.DueDate >= today)
            .OrderBy(a => a.DueDate)
            .FirstOrDefaultAsync();

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    /// <summary>MediationResults.SuggestionJson sütununda saklanan biçim.</summary>
    internal record StoredSuggestion(List<string> Facts, string Suggestion, List<MediationAction> Actions);
}
