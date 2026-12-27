using vizaudio.UI;
using vizaudio.Storage;
using overlaykit.Storage;
using overlaykit.Helpers;

namespace vizaudio;

static class Program
{
    [STAThread]
    static void Main()
    {
        // WindowsHelper.AttachConsole(-1);

        var settings = AppStorage.Load<AppSettings>(App.GetPath(AppSettings.FileName));
        var config = AppStorage.Load<AppConfig>(App.GetPath(AppConfig.FileName));
        var form = new OverlayForm(settings, config);

        try
        {
            Application.Run(form);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Launch error", ex.Message, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            AppStorage.Save(settings, App.GetPath(AppSettings.FileName));
        }

        if (form.IsRestarting)
            Application.Restart();
    }
}