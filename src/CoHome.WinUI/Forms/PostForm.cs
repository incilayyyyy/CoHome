using CoHome.Business.Models;
using CoHome.Entities.Enums;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Forms;

public enum PostKind
{
    Announcement,
    Maintenance,
    Complaint
}

/// <summary>Yeni duyuru, arıza bildirimi ya da şikayet.</summary>
public class PostForm : DialogBase
{
    private readonly PostKind _kind;
    private readonly TextBox _title = NewTextBox();
    private readonly TextBox _body = NewTextBox(multiline: true);
    private ComboBox? _priority;
    private ComboBox? _target;

    public PostForm(PostKind kind) : base(kind switch
    {
        PostKind.Announcement => "Yeni duyuru",
        PostKind.Maintenance => "Arıza bildir",
        _ => "Şikayet yaz"
    }, 500)
    {
        _kind = kind;
    }

    public async Task<bool> InitializeAsync()
    {
        AddField("Başlık", _title);
        AddField("Açıklama", _body).Height = 110;

        if (_kind == PostKind.Maintenance)
            _priority = AddField("Öncelik", NewCombo(new[] { Priority.Low, Priority.Normal, Priority.High, Priority.Urgent },
                DisplayText.Of, p => p, Priority.Normal));

        if (_kind == PostKind.Complaint)
        {
            try
            {
                await using var scope = Services.CreateScope();
                var residents = (await scope.House.GetResidentsAsync(Me)).Where(r => r.Id != Me).ToList();
                var options = new List<(string Name, int Id)> { ("Belirli bir kişi değil", 0) };
                options.AddRange(residents.Select(r => (r.FullName, r.Id)));
                _target = AddField("İlgili kişi", NewCombo(options, o => o.Name, o => o.Id));
                AddWide(new Label
                {
                    AutoSize = true, ForeColor = Theme.TextMuted, Font = Theme.Small, MaximumSize = new Size(480, 0),
                    Text = "Şikayetiniz evdekilere görünür. Yapay zeka arabulucuya sorulursa isimler modele gönderilmez."
                });
            }
            catch (Exception ex)
            {
                ErrorHandler.Show(Owner, ex);
                return false;
            }
        }

        return true;
    }

    protected override async Task SaveAsync()
    {
        await using var scope = Services.CreateScope();
        switch (_kind)
        {
            case PostKind.Announcement:
                await scope.Posts.CreateAnnouncementAsync(Me, _title.Text, _body.Text);
                break;
            case PostKind.Maintenance:
                await scope.Posts.CreateMaintenanceRequestAsync(Me, _title.Text, _body.Text, ValueOf<Priority>(_priority!));
                break;
            default:
                var target = ValueOf<int>(_target!);
                await scope.Posts.CreateComplaintAsync(Me, _title.Text, _body.Text, target == 0 ? null : target);
                break;
        }
    }
}
