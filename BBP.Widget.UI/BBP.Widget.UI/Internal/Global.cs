using BMSCommon.Model;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace BBP.WIDGET.UI.Internal
{
    public class Globalz
    {
        
        private static List<User> _cachedUsers = null;
        private static async Task<List<User>> GetCachedUsers()
        {
            if (_cachedUsers != null)
            {
                return _cachedUsers;
            }
            _cachedUsers = await BBPAPI.Interface.Repository.GetActiveUsers();
            return _cachedUsers;
        }

        public static void ClearCache()
        {
            _cachedUsers = null;
        }

        public static async Task<string> GetCachedAvatar(string id)
        {
            User u = await GetCachedUser(id);
            if (u != null)
            {
                return MainMenu.GetBioURL(u.BioURL);
            }
            else
            {
                return MainMenu.GetBioURL("");
            }

        }
        private static async Task<User> GetCachedUser(string id)
        {
            List<User> l = await GetCachedUsers();
            User lNick = l.Where(a => a.id == id).FirstOrDefault();
            return lNick;
        }
        public static async Task<string> GetCachedNickName(string id)
        {
            User u = await GetCachedUser(id);
            if (u != null)
            {
                return u.NickName;
            }
            else
            {
                return "N/A";
            }
        }
    }
}
