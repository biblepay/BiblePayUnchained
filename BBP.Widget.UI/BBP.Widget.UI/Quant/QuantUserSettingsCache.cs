using BBPAPI.Interface;
using BBPModelShared.Quant;
using System.Threading.Tasks;
using Wisej.Web;

namespace BBP.WIDGET.UI
{
    // The signed-in user's Quant settings, loaded once per Wisej session (Application.Session, never a static: the
    // Widget server serves many users) and replaced when the gear dialog saves them.
    internal static class QuantUserSettingsCache
    {
        private const string Key = "QuantUserSettings";

        // The saved settings, or the defaults if they can't be loaded right now.
        public static async Task<QuantUserSettings> GetAsync()
        {
            var s = Application.Session[Key] as QuantUserSettings;
            if (s != null) return s;
            QuantUserSettings r = await Quant.GetUserSettings();
            if (!string.IsNullOrEmpty(r.Error)) return new QuantUserSettings();
            Application.Session[Key] = r;
            return r;
        }

        public static void Set(QuantUserSettings s)
        {
            Application.Session[Key] = s;
        }
    }
}
