namespace CoHome.WinUI.Forms;

/// <summary>Birkaç metin alanı soran genel pencere (oda, kategori, ev bilgileri gibi basit kayıtlar için).</summary>
public class TextFieldsForm : DialogBase
{
    private readonly List<TextBox> _boxes = new();
    private CheckBox? _check;

    public TextFieldsForm(string title, params (string Label, string Value)[] fields) : base(title)
    {
        foreach (var (label, value) in fields)
            _boxes.Add(AddField(label, NewTextBox(value)));
    }

    public IReadOnlyList<string> Values => _boxes.Select(b => b.Text.Trim()).ToList();

    public bool Checked => _check?.Checked ?? false;

    public void AddCheck(string text, bool value) =>
        _check = AddWide(new CheckBox { Text = text, Checked = value, AutoSize = true });

    protected override Task SaveAsync()
    {
        if (_boxes.Count > 0 && string.IsNullOrWhiteSpace(_boxes[0].Text))
            throw new Entities.Exceptions.ValidationException("İlk alan boş bırakılamaz.");
        return Task.CompletedTask;
    }
}

/// <summary>Listeden tek seçim yaptıran genel pencere.</summary>
public class ChoiceForm : DialogBase
{
    private readonly ComboBox _combo;

    public ChoiceForm(string title, string label, IEnumerable<(string Name, int Id)> options, int selectedId) : base(title)
    {
        _combo = AddField(label, NewCombo(options, o => o.Name, o => o.Id, selectedId));
    }

    public int SelectedId => ValueOf<int>(_combo);
}

/// <summary>Görev tanımı ekleme / düzenleme.</summary>
public class TaskTemplateForm : DialogBase
{
    private readonly int? _id;
    private readonly TextBox _name;
    private readonly TextBox _description;
    private readonly NumericUpDown _difficulty;
    private readonly NumericUpDown _minutes;
    private readonly NumericUpDown _recurrence;

    public TaskTemplateForm(int? id, string? name, string? description, int difficulty, int minutes, int recurrence)
        : base(id is null ? "Görev ekle" : "Görevi düzenle")
    {
        _id = id;
        _name = AddField("Görev adı", NewTextBox(name ?? ""));
        _description = AddField("Açıklama", NewTextBox(description ?? ""));
        _difficulty = AddField("Zorluk (1-5)", NewNumber(difficulty, 1, 5, 0));
        _minutes = AddField("Süre (dakika)", NewNumber(minutes, 5, 240, 0));
        _recurrence = AddField("Kaç günde bir", NewNumber(recurrence, 1, 30, 0));
    }

    protected override async Task SaveAsync()
    {
        await using var scope = Services.CreateScope();
        var description = string.IsNullOrWhiteSpace(_description.Text) ? null : _description.Text;
        if (_id is int id)
            await scope.Tasks.UpdateTemplateAsync(Me, id, _name.Text, description, (int)_difficulty.Value, (int)_minutes.Value, (int)_recurrence.Value);
        else
            await scope.Tasks.AddTemplateAsync(Me, _name.Text, description, (int)_difficulty.Value, (int)_minutes.Value, (int)_recurrence.Value);
    }
}

/// <summary>Şifre değiştirme.</summary>
public class ChangePasswordForm : DialogBase
{
    private readonly TextBox _current = new() { UseSystemPasswordChar = true };
    private readonly TextBox _new = new() { UseSystemPasswordChar = true };
    private readonly TextBox _repeat = new() { UseSystemPasswordChar = true };

    public ChangePasswordForm() : base("Şifre değiştir")
    {
        AddField("Mevcut şifre", _current);
        AddField("Yeni şifre", _new);
        AddField("Yeni şifre (tekrar)", _repeat);
    }

    protected override async Task SaveAsync()
    {
        if (_new.Text != _repeat.Text)
            throw new Entities.Exceptions.ValidationException("Yeni şifreler aynı değil.");
        await using var scope = Services.CreateScope();
        await scope.Auth.ChangePasswordAsync(Me, _current.Text, _new.Text);
    }
}
