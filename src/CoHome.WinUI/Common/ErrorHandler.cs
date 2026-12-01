using CoHome.AI.Core;
using CoHome.Entities.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace CoHome.WinUI.Common;

/// <summary>
/// Servislerden gelen hataları kullanıcıya anlaşılır biçimde gösterir.
/// İş kuralı hataları (CoHomeException) uyarı, beklenmeyen hatalar hata olarak gösterilir.
/// </summary>
public static class ErrorHandler
{
    public static void Show(IWin32Window? owner, Exception exception)
    {
        switch (exception)
        {
            case AiServiceException:
                Ui.Warn(owner, "Yapay zeka şu anda kullanılamıyor.\n\n" + exception.Message);
                break;
            case CoHomeException:   // ValidationException, AuthorizationException, NotFoundException
                Ui.Warn(owner, exception.Message);
                break;
            case DbUpdateException:
                MessageBox.Show(owner, "Kayıt veritabanına yazılamadı. Veriler başka bir işlemle değişmiş olabilir; ekranı yenileyip tekrar deneyin.\n\n"
                                       + (exception.InnerException?.Message ?? exception.Message),
                    "CoHome", MessageBoxButtons.OK, MessageBoxIcon.Error);
                break;
            default:
                MessageBox.Show(owner, "Beklenmeyen bir hata oluştu:\n\n" + exception.Message,
                    "CoHome", MessageBoxButtons.OK, MessageBoxIcon.Error);
                break;
        }
    }
}
