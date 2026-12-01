using CoHome.AI.Clients;
using CoHome.AI.Core;
using Microsoft.EntityFrameworkCore;

namespace CoHome.WinUI;

/// <summary>
/// Geçici kontrol ekranı: veritabanının oluştuğunu ve örnek verinin geldiğini gösterir.
/// DevExpress kurulduktan sonra yerini giriş ekranı ve Ribbon'lu ana pencere alacak.
/// </summary>
public partial class DatabaseCheckForm : Form
{
    public DatabaseCheckForm()
    {
        InitializeComponent();
    }

    private void DatabaseCheckForm_Load(object sender, EventArgs e)
    {
        try
        {
            using var db = Program.CreateDbContext();

            var house = db.Houses.AsNoTracking().FirstOrDefault();
            lblHouse.Text = house is null
                ? "Henüz ev kaydı yok."
                : $"{house.Name}  (davet kodu: {house.InviteCode})";

            lstResidents.Items.Clear();
            foreach (var user in db.Users.AsNoTracking().Include(u => u.Room).OrderBy(u => u.FullName))
            {
                var role = user.IsAdmin ? "Ev yöneticisi" : "Sakin";
                lstResidents.Items.Add($"{user.FullName}  -  {role}  -  {user.Room?.Name ?? "odasız"}");
            }

            lstTables.Items.Clear();
            AddCount("Sakinler (Users)", db.Users.Count());
            AddCount("Odalar (Rooms)", db.Rooms.Count());
            AddCount("Giderler (Expenses)", db.Expenses.Count());
            AddCount("Gider payları (ExpenseShares)", db.ExpenseShares.Count());
            AddCount("Transferler (Payments)", db.Payments.Count());
            AddCount("Görev atamaları (TaskAssignments)", db.TaskAssignments.Count());
            AddCount("Stok (InventoryItems)", db.InventoryItems.Count());
            AddCount("Gönderiler (Posts)", db.Posts.Count());
        }
        catch (Exception ex)
        {
            MessageBox.Show("Veriler okunamadı:\n\n" + ex.Message, "CoHome",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void AddCount(string table, int count) => lstTables.Items.Add($"{table}: {count} kayıt");

    /// <summary>appsettings.Local.json'daki API anahtarıyla yapay zekaya kısa bir soru sorar.</summary>
    private async void btnTestAi_Click(object sender, EventArgs e)
    {
        btnTestAi.Enabled = false;
        lblAiResult.Text = "Yapay zekaya soruluyor...";

        try
        {
            using var httpClient = new HttpClient();
            var client = AiClientFactory.Create(AppConfig.Ai, httpClient);

            var (result, response) = await client.SendForJsonAsync<Dictionary<string, string>>(new AiRequest
            {
                SystemPrompt = "Kısa ve Türkçe yanıt ver.",
                UserPrompt = "Bir öğrenci evi için tek cümlelik bir selamlama yaz. {\"message\": \"...\"} biçiminde JSON döndür."
            });

            var mode = client is FakeAiClient ? " (demo modu: API anahtarı bulunamadı)" : string.Empty;
            lblAiResult.Text = $"{response.Provider} / {response.Model}{mode}\n{result.GetValueOrDefault("message")}";
        }
        catch (AiServiceException ex)
        {
            lblAiResult.Text = "Hata: " + ex.Message;
        }
        finally
        {
            btnTestAi.Enabled = true;
        }
    }
}
