using CoHome.Business.Validation;
using CoHome.DataAccess.Repositories;
using CoHome.Entities;
using CoHome.Entities.Enums;
using CoHome.Entities.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CoHome.Business.Services;

/// <summary>
/// Duyuru, arıza ve şikayet gönderileri. Üçü de Post sınıfından türediği için listeleme ve durum
/// güncelleme tek yerden yapılır.
/// </summary>
public class PostService : ServiceBase
{
    private readonly Func<DateTime> _now;

    public PostService(IUnitOfWork unitOfWork, Func<DateTime>? now = null) : base(unitOfWork)
    {
        _now = now ?? (() => DateTime.Now);
    }

    /// <summary>Evdeki gönderiler; T verilirse yalnızca o tür (ör. GetPostsAsync&lt;Complaint&gt;).</summary>
    public async Task<List<T>> GetPostsAsync<T>(int actorUserId, bool includeResolved = true) where T : Post
    {
        var actor = await GetActiveUserAsync(actorUserId);

        return await UnitOfWork.Repository<Post>().Query()
            .OfType<T>()
            .Include(p => p.AuthorUser)
            .Where(p => p.HouseId == actor.HouseId && (includeResolved || p.Status != PostStatus.Resolved))
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public Task<List<Post>> GetAllPostsAsync(int actorUserId, bool includeResolved = true) =>
        GetPostsAsync<Post>(actorUserId, includeResolved);

    public async Task<Announcement> CreateAnnouncementAsync(int actorUserId, string title, string body) =>
        await CreateAsync(actorUserId, new Announcement(), title, body);

    public async Task<MaintenanceRequest> CreateMaintenanceRequestAsync(int actorUserId, string title, string body, Priority priority) =>
        await CreateAsync(actorUserId, new MaintenanceRequest { Priority = priority }, title, body);

    public async Task<Complaint> CreateComplaintAsync(int actorUserId, string title, string body, int? targetUserId = null)
    {
        if (targetUserId.HasValue)
        {
            var actor = await GetActiveUserAsync(actorUserId);
            if (targetUserId == actor.Id)
                throw new ValidationException("Kendiniz hakkında şikayet açamazsınız.", nameof(targetUserId));

            var target = await GetActiveUserAsync(targetUserId.Value);
            EnsureSameHouse(actor, target.HouseId);
        }

        return await CreateAsync(actorUserId, new Complaint { TargetUserId = targetUserId }, title, body);
    }

    /// <summary>Durumu değiştirir. Gönderiyi açan kişi ya da ev yöneticisi yapabilir.</summary>
    public async Task UpdateStatusAsync(int actorUserId, int postId, PostStatus status)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var post = await UnitOfWork.Repository<Post>().GetByIdAsync(postId) ?? throw new NotFoundException("Gönderi", postId);
        EnsureSameHouse(actor, post.HouseId);

        if (post.AuthorUserId != actor.Id && !actor.IsAdmin)
            throw new AuthorizationException("Durumu yalnızca gönderiyi açan kişi ya da ev yöneticisi değiştirebilir.");

        if (status == PostStatus.Resolved)
        {
            post.Resolve(_now());
        }
        else
        {
            post.Status = status;
            post.ResolvedAt = null;
        }

        await UnitOfWork.SaveChangesAsync();
    }

    public async Task DeletePostAsync(int actorUserId, int postId)
    {
        var actor = await GetActiveUserAsync(actorUserId);
        var post = await UnitOfWork.Repository<Post>().GetByIdAsync(postId) ?? throw new NotFoundException("Gönderi", postId);
        EnsureSameHouse(actor, post.HouseId);

        if (post.AuthorUserId != actor.Id && !actor.IsAdmin)
            throw new AuthorizationException("Gönderiyi yalnızca açan kişi ya da ev yöneticisi silebilir.");

        if (post is Complaint && await UnitOfWork.Repository<MediationResult>().AnyAsync(m => m.ComplaintId == postId))
            throw new ValidationException("Arabulucu sonucu olan bir şikayet silinemez; çözüldü olarak işaretleyin.");

        UnitOfWork.Repository<Post>().Remove(post);
        await UnitOfWork.SaveChangesAsync();
    }

    private async Task<T> CreateAsync<T>(int actorUserId, T post, string title, string body) where T : Post
    {
        var actor = await GetActiveUserAsync(actorUserId);

        post.HouseId = actor.HouseId;
        post.AuthorUserId = actor.Id;
        post.Title = Guard.NotEmpty(title, nameof(title), "Başlık", 150);
        post.Body = Guard.NotEmpty(body, nameof(body), "Açıklama", 2000);
        post.Status = PostStatus.Open;
        post.CreatedAt = _now();

        UnitOfWork.Repository<Post>().Add(post);
        await UnitOfWork.SaveChangesAsync();
        return post;
    }
}
