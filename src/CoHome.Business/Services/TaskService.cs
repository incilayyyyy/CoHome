using CoHome.Business.Distribution;
using CoHome.Business.Validation;
using CoHome.DataAccess.Repositories;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CoHome.Business.Services;

/// <summary>
/// Görev tanımları, görev atamaları, müsaitlik kayıtları ve haftalık akıllı dağıtım.
/// </summary>
public class TaskService : ServiceBase
{
    /// <summary>Geçmiş yükte son 4 haftanın ağırlıkları (yakın hafta daha ağır).</summary>
    private static readonly decimal[] WeekWeights = { 1.0m, 0.75m, 0.5m, 0.25m };

    private readonly Func<DateTime> _now;

    public TaskService(IUnitOfWork unitOfWork, IEnumerable<ITaskDistributionStrategy> strategies, Func<DateTime>? now = null)
        : base(unitOfWork)
    {
        Strategies = strategies.ToList();
        _now = now ?? (() => DateTime.Now);
    }

    /// <summary>Sihirbazda seçilebilecek dağıtım stratejileri.</summary>
    public IReadOnlyList<ITaskDistributionStrategy> Strategies { get; }

    // ---------- Görev tanımları ----------

    public async Task<List<TaskTemplate>> GetTemplatesAsync(int actorUserId)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        return await UnitOfWork.Repository<TaskTemplate>().Query()
            .Where(t => t.HouseId == actor.HouseId)
            .OrderBy(t => t.Name)
            .ToListAsync();
    }

    public async Task<TaskTemplate> AddTemplateAsync(int actorUserId, string name, string? description,
        int difficulty, int estimatedMinutes, int recurrenceDays)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var template = new TaskTemplate { HouseId = admin.HouseId };
        ApplyTemplateValues(template, name, description, difficulty, estimatedMinutes, recurrenceDays);

        UnitOfWork.Repository<TaskTemplate>().Add(template);
        await UnitOfWork.SaveChangesAsync();
        return template;
    }

    public async Task UpdateTemplateAsync(int actorUserId, int templateId, string name, string? description,
        int difficulty, int estimatedMinutes, int recurrenceDays)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var template = await GetTemplateAsync(templateId);
        EnsureSameHouse(admin, template.HouseId);

        ApplyTemplateValues(template, name, description, difficulty, estimatedMinutes, recurrenceDays);
        await UnitOfWork.SaveChangesAsync();
    }

    public async Task DeleteTemplateAsync(int actorUserId, int templateId)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var template = await GetTemplateAsync(templateId);
        EnsureSameHouse(admin, template.HouseId);

        if (await UnitOfWork.Repository<TaskAssignment>().AnyAsync(a => a.TaskTemplateId == templateId))
            throw new ValidationException("Bu görevin geçmiş atamaları var, silinemez.");

        UnitOfWork.Repository<TaskTemplate>().Remove(template);
        await UnitOfWork.SaveChangesAsync();
    }

    // ---------- Atamalar ----------

    public async Task<List<TaskAssignment>> GetAssignmentsAsync(int actorUserId, DateTime from, DateTime to, int? userId = null)
    {
        var actor = await GetActiveUserAsync(actorUserId);

        var query = UnitOfWork.Repository<TaskAssignment>().Query()
            .Include(a => a.TaskTemplate)
            .Include(a => a.AssignedUser)
            .Where(a => a.TaskTemplate!.HouseId == actor.HouseId && a.DueDate >= from.Date && a.DueDate <= to.Date);

        if (userId.HasValue)
            query = query.Where(a => a.AssignedUserId == userId.Value);

        return await query.OrderBy(a => a.DueDate).ThenBy(a => a.TaskTemplateId).ToListAsync();
    }

    public async Task<TaskAssignment> AssignAsync(int actorUserId, int templateId, int userId, DateTime dueDate,
        AssignmentSource source = AssignmentSource.Manual)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var template = await GetTemplateAsync(templateId);
        EnsureSameHouse(admin, template.HouseId);
        var assignee = await GetActiveUserAsync(userId);
        EnsureSameHouse(admin, assignee.HouseId);

        var assignment = new TaskAssignment
        {
            TaskTemplateId = template.Id,
            AssignedUserId = assignee.Id,
            DueDate = dueDate.Date,
            Source = source
        };

        UnitOfWork.Repository<TaskAssignment>().Add(assignment);
        await UnitOfWork.SaveChangesAsync();
        return assignment;
    }

    /// <summary>Görevi yapan kişi (ya da yönetici) görevi tamamlandı olarak işaretler.</summary>
    public async Task CompleteAsync(int actorUserId, int assignmentId)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var assignment = await GetAssignmentInHouseAsync(actor, assignmentId);

        if (assignment.AssignedUserId != actor.Id && !actor.IsAdmin)
            throw new AuthorizationException("Bu görevi yalnızca atanan kişi ya da ev yöneticisi tamamlayabilir.");

        if (assignment.Status is AssignmentStatus.Done or AssignmentStatus.Late)
            throw new ValidationException("Bu görev zaten tamamlanmış.");

        assignment.MarkDone(_now());
        await UnitOfWork.SaveChangesAsync();
    }

    public async Task SkipAsync(int actorUserId, int assignmentId)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var assignment = await GetAssignmentInHouseAsync(admin, assignmentId);

        assignment.Status = AssignmentStatus.Skipped;
        await UnitOfWork.SaveChangesAsync();
    }

    /// <summary>Takvimde sürükle-bırak: görevi başka güne ya da başka kişiye taşır.</summary>
    public async Task MoveAsync(int actorUserId, int assignmentId, DateTime newDueDate, int? newUserId = null)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var assignment = await GetAssignmentInHouseAsync(admin, assignmentId);

        if (assignment.Status != AssignmentStatus.Planned)
            throw new ValidationException("Yalnızca planlanan görevler taşınabilir.");

        if (newUserId.HasValue)
        {
            var assignee = await GetActiveUserAsync(newUserId.Value);
            EnsureSameHouse(admin, assignee.HouseId);
            assignment.AssignedUserId = assignee.Id;
        }

        assignment.DueDate = newDueDate.Date;
        await UnitOfWork.SaveChangesAsync();
    }

    // ---------- Müsaitlik ----------

    public async Task<List<Availability>> GetAvailabilitiesAsync(int actorUserId, DateTime from, DateTime to)
    {
        var actor = await GetActiveUserAsync(actorUserId);

        return await UnitOfWork.Repository<Availability>().Query()
            .Include(a => a.User)
            .Where(a => a.User!.HouseId == actor.HouseId && a.EndDate >= from.Date && a.StartDate <= to.Date)
            .OrderBy(a => a.StartDate)
            .ToListAsync();
    }

    /// <summary>Sakin kendi müsait olmadığı dönemi girer.</summary>
    public async Task<Availability> AddAvailabilityAsync(int actorUserId, DateTime start, DateTime end,
        AvailabilityType type, string? note)
    {
        var actor = await GetActiveUserAsync(actorUserId);

        if (end.Date < start.Date)
            throw new ValidationException("Bitiş tarihi başlangıçtan önce olamaz.", nameof(end));

        var availability = new Availability
        {
            UserId = actor.Id,
            StartDate = start.Date,
            EndDate = end.Date,
            Type = type,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
        };

        UnitOfWork.Repository<Availability>().Add(availability);
        await UnitOfWork.SaveChangesAsync();
        return availability;
    }

    public async Task DeleteAvailabilityAsync(int actorUserId, int availabilityId)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var availability = await UnitOfWork.Repository<Availability>().GetByIdAsync(availabilityId)
                           ?? throw new NotFoundException("Müsaitlik kaydı", availabilityId);

        if (availability.UserId != actor.Id)
        {
            var owner = await GetActiveUserAsync(availability.UserId);
            if (!actor.IsAdmin || owner.HouseId != actor.HouseId)
                throw new AuthorizationException("Bu kaydı yalnızca sahibi ya da ev yöneticisi silebilir.");
        }

        UnitOfWork.Repository<Availability>().Remove(availability);
        await UnitOfWork.SaveChangesAsync();
    }

    // ---------- Akıllı dağıtım ----------

    /// <summary>
    /// Seçilen hafta için dağıtım önerisi hazırlar. Veritabanına bir şey yazmaz; öneri onaylanınca
    /// <see cref="ApplyProposalAsync"/> çağrılır.
    /// </summary>
    public async Task<DistributionResult> ProposeWeekAsync(int actorUserId, DateTime weekStart,
        ITaskDistributionStrategy strategy, IReadOnlyCollection<int>? templateIds = null)
    {
        ArgumentNullException.ThrowIfNull(strategy);
        var admin = await EnsureAdminAsync(actorUserId);
        var start = weekStart.Date;
        var end = start.AddDays(6);

        var templates = await UnitOfWork.Repository<TaskTemplate>().FindAsync(t => t.HouseId == admin.HouseId);
        if (templateIds is { Count: > 0 })
            templates = templates.Where(t => templateIds.Contains(t.Id)).ToList();

        var residentIds = (await UnitOfWork.Repository<User>().FindAsync(u => u.HouseId == admin.HouseId && u.IsActive))
            .OrderBy(u => u.Id).Select(u => u.Id).ToList();

        // Son 4 hafta ve bu haftanın atamaları
        var history = await UnitOfWork.Repository<TaskAssignment>().Query()
            .Include(a => a.TaskTemplate)
            .Where(a => a.TaskTemplate!.HouseId == admin.HouseId
                        && a.DueDate >= start.AddDays(-7 * WeekWeights.Length) && a.DueDate <= end)
            .ToListAsync();

        var slots = BuildSlots(templates, start, history);

        var unavailable = (await UnitOfWork.Repository<Availability>().FindAsync(a =>
                residentIds.Contains(a.UserId) && a.EndDate >= start && a.StartDate <= end))
            .Select(a => new UnavailablePeriod(a.UserId, a.StartDate, a.EndDate))
            .ToList();

        var input = new DistributionInput
        {
            Slots = slots,
            ResidentIds = residentIds,
            Unavailable = unavailable,
            PastLoad = CalculatePastLoad(residentIds, history, start),
            RecentAssignees = FindRecentAssignees(history, start)
        };

        return strategy.Distribute(input);
    }

    /// <summary>Onaylanan öneriyi görev atamaları olarak kaydeder.</summary>
    public async Task<int> ApplyProposalAsync(int actorUserId, IEnumerable<ProposedAssignment> proposals)
    {
        var admin = await EnsureAdminAsync(actorUserId);
        var list = proposals.ToList();

        var templateIds = list.Select(p => p.Slot.TaskTemplateId).Distinct().ToList();
        var validTemplates = await UnitOfWork.Repository<TaskTemplate>()
            .CountAsync(t => templateIds.Contains(t.Id) && t.HouseId == admin.HouseId);
        var userIds = list.Select(p => p.UserId).Distinct().ToList();
        var validUsers = await UnitOfWork.Repository<User>()
            .CountAsync(u => userIds.Contains(u.Id) && u.HouseId == admin.HouseId && u.IsActive);

        if (validTemplates != templateIds.Count || validUsers != userIds.Count)
            throw new ValidationException("Öneride bu eve ait olmayan bir görev ya da sakin var.");

        var repository = UnitOfWork.Repository<TaskAssignment>();
        foreach (var proposal in list)
        {
            repository.Add(new TaskAssignment
            {
                TaskTemplateId = proposal.Slot.TaskTemplateId,
                AssignedUserId = proposal.UserId,
                DueDate = proposal.Slot.DueDate.Date,
                Source = AssignmentSource.Auto
            });
        }

        await UnitOfWork.SaveChangesAsync();
        return list.Count;
    }

    /// <summary>
    /// Haftanın görev listesini çıkarır. Tekrar aralığı d gün olan görev haftada d günde bir yapılır
    /// (ör. 7 gün → haftanın son günü, 2 gün → salı, perşembe, cumartesi).
    /// Bu hafta zaten atanmış olan görevler tekrar listelenmez.
    /// </summary>
    internal static List<TaskSlot> BuildSlots(IEnumerable<TaskTemplate> templates, DateTime weekStart, IReadOnlyCollection<TaskAssignment> history)
    {
        var weekEnd = weekStart.AddDays(6);
        var slots = new List<TaskSlot>();

        foreach (var template in templates)
        {
            var days = Math.Max(1, template.RecurrenceDays);
            var dates = new List<DateTime>();

            if (days <= 7)
            {
                for (var offset = days - 1; offset < 7; offset += days)
                    dates.Add(weekStart.AddDays(offset));
            }
            else
            {
                // 7 günden seyrek görevler: son yapıldığı tarihten bu yana yeterince zaman geçtiyse haftanın sonuna konur.
                var last = history.Where(a => a.TaskTemplateId == template.Id && a.DueDate < weekStart)
                    .Select(a => (DateTime?)a.DueDate).Max();
                if (last is null || (weekEnd - last.Value).TotalDays >= days)
                    dates.Add(weekEnd);
            }

            foreach (var date in dates)
            {
                var alreadyAssigned = history.Any(a => a.TaskTemplateId == template.Id && a.DueDate.Date == date.Date
                                                       && a.Status != AssignmentStatus.Skipped);
                if (!alreadyAssigned)
                    slots.Add(new TaskSlot(template.Id, template.Name, date, template.Points));
            }
        }

        return slots;
    }

    /// <summary>Son 4 haftada tamamlanan puanlar (yakın hafta ağırlıklı) + bu hafta zaten atanmış puanlar.</summary>
    internal static Dictionary<int, decimal> CalculatePastLoad(IEnumerable<int> residentIds, IEnumerable<TaskAssignment> history, DateTime weekStart)
    {
        var load = residentIds.ToDictionary(id => id, _ => 0m);

        foreach (var assignment in history)
        {
            if (!load.ContainsKey(assignment.AssignedUserId) || assignment.TaskTemplate is null)
                continue;

            var points = assignment.TaskTemplate.Points;

            if (assignment.DueDate >= weekStart)
            {
                if (assignment.Status != AssignmentStatus.Skipped)
                    load[assignment.AssignedUserId] += points;
                continue;
            }

            if (assignment.Status is not (AssignmentStatus.Done or AssignmentStatus.Late))
                continue;

            var weeksAgo = (int)((weekStart - assignment.DueDate.Date).TotalDays - 1) / 7;
            if (weeksAgo < WeekWeights.Length)
                load[assignment.AssignedUserId] += points * WeekWeights[weeksAgo];
        }

        return load;
    }

    /// <summary>Her görevi önceki hafta ve ondan önceki hafta kimin yaptığı.</summary>
    internal static Dictionary<int, IReadOnlyList<int>> FindRecentAssignees(IEnumerable<TaskAssignment> history, DateTime weekStart)
    {
        var result = new Dictionary<int, IReadOnlyList<int>>();

        foreach (var group in history.Where(a => a.DueDate < weekStart && a.Status != AssignmentStatus.Skipped)
                     .GroupBy(a => a.TaskTemplateId))
        {
            var recent = new List<int>();
            for (var week = 1; week <= 2; week++)
            {
                var from = weekStart.AddDays(-7 * week);
                var assignee = group.Where(a => a.DueDate >= from && a.DueDate < from.AddDays(7))
                    .OrderBy(a => a.DueDate)
                    .Select(a => (int?)a.AssignedUserId)
                    .FirstOrDefault();
                if (assignee is null)
                    break;
                recent.Add(assignee.Value);
            }

            result[group.Key] = recent;
        }

        return result;
    }

    // ---------- Yardımcılar ----------

    private static void ApplyTemplateValues(TaskTemplate template, string name, string? description,
        int difficulty, int estimatedMinutes, int recurrenceDays)
    {
        if (difficulty is < 1 or > 5)
            throw new ValidationException("Zorluk 1 ile 5 arasında olmalıdır.", nameof(difficulty));
        if (estimatedMinutes is < 1 or > 600)
            throw new ValidationException("Tahmini süre 1 ile 600 dakika arasında olmalıdır.", nameof(estimatedMinutes));
        if (recurrenceDays is < 1 or > 60)
            throw new ValidationException("Tekrar aralığı 1 ile 60 gün arasında olmalıdır.", nameof(recurrenceDays));

        template.Name = Guard.NotEmpty(name, nameof(name), "Görev adı", 100);
        template.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        template.Difficulty = difficulty;
        template.EstimatedMinutes = estimatedMinutes;
        template.RecurrenceDays = recurrenceDays;
    }

    private async Task<TaskTemplate> GetTemplateAsync(int templateId) =>
        await UnitOfWork.Repository<TaskTemplate>().GetByIdAsync(templateId) ?? throw new NotFoundException("Görev", templateId);

    private async Task<TaskAssignment> GetAssignmentInHouseAsync(User actor, int assignmentId)
    {
        var assignment = await UnitOfWork.Repository<TaskAssignment>().Query()
                             .Include(a => a.TaskTemplate)
                             .FirstOrDefaultAsync(a => a.Id == assignmentId)
                         ?? throw new NotFoundException("Görev ataması", assignmentId);

        EnsureSameHouse(actor, assignment.TaskTemplate!.HouseId);
        return assignment;
    }
}
