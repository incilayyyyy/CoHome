using CoHome.Entities;
using CoHome.WinUI.Common;

namespace CoHome.WinUI.Forms;

/// <summary>Elle görev atama ya da var olan atamayı başka güne / kişiye taşıma (yönetici).</summary>
public class TaskAssignForm : DialogBase
{
    private readonly DateTime _defaultDate;
    private readonly int? _assignmentId;
    private readonly int? _currentUserId;
    private ComboBox? _template;
    private ComboBox _user = new();
    private readonly DateTimePicker _date;

    public TaskAssignForm(DateTime weekStart, int? assignmentId = null, int? currentUserId = null)
        : base(assignmentId is null ? "Görev ata" : "Görevi taşı")
    {
        _defaultDate = DateTime.Today >= weekStart && DateTime.Today < weekStart.AddDays(7) ? DateTime.Today : weekStart;
        _assignmentId = assignmentId;
        _currentUserId = currentUserId;
        _date = NewDate(_defaultDate);
    }

    public async Task<bool> InitializeAsync()
    {
        try
        {
            await using var scope = Services.CreateScope();
            var residents = await scope.House.GetResidentsAsync(Me);
            if (_assignmentId is null)
            {
                var templates = await scope.Tasks.GetTemplatesAsync(Me);
                if (templates.Count == 0)
                {
                    Ui.Warn(Owner, "Önce Ev ayarları > Görev tanımları bölümünden bir görev ekleyin.");
                    return false;
                }
                _template = AddField("Görev", NewCombo(templates, t => $"{t.Name} ({Format.Number(t.Points)} puan)", t => t.Id));
            }
            _user = AddField("Sorumlu", NewCombo(residents, u => u.FullName, u => u.Id, _currentUserId));
            AddField(_assignmentId is null ? "Son tarih" : "Yeni tarih", _date);
            return true;
        }
        catch (Exception ex)
        {
            ErrorHandler.Show(Owner, ex);
            return false;
        }
    }

    protected override async Task SaveAsync()
    {
        await using var scope = Services.CreateScope();
        if (_assignmentId is int id)
            await scope.Tasks.MoveAsync(Me, id, _date.Value.Date, ValueOf<int>(_user));
        else
            await scope.Tasks.AssignAsync(Me, ValueOf<int>(_template!), ValueOf<int>(_user), _date.Value.Date);
    }
}
