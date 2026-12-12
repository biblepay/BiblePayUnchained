using BBP.ModelNew.Shared;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Wisej.Web;

namespace BBP.WIDGET.UI.Models
{
    public class ChatSettings
    {
        public string ChatUserGuid1 { get; set; }
        public string ChatUserGuid2 { get; set; }
        public string ChatUserNickName1 { get; set; }
        public string ChatUserNickName2 { get; set; }
        public string ChatAvatar1 { get; set; } = String.Empty;
        public string ChatAvatar2 { get; set; } = String.Empty;
        public string RoomName { get; set; } = String.Empty;
        public List<ChatItem> chats { get; set; } = new List<ChatItem>();
        public string GetDeterministicName()
        {
            List<string> l = new List<string>();
            l.Add(ChatUserGuid1);
            l.Add(ChatUserGuid2);

            l.Sort();
            
            string sKey = String.Empty;
            for (int i = 0; i < l.Count; i++) 
            {
                sKey += l[i] + "|";
            }
            if (sKey.Length > 0)
            {
                sKey = sKey.Substring(0, sKey.Length - 1);
            }
            return sKey;
        }
        public string GetUserNotMe()
        {
            if (ChatUserGuid1 != AppSession.User.id)
            {
                return ChatUserGuid1;
            }
            else if (ChatUserGuid2 != AppSession.User.id)
            {
                return ChatUserGuid2;
            }
            return "";
        }
    }

    public class GalleryItem
    {
        public string Title { get; set; } = String.Empty;
        public string Description { get; set; } = String.Empty;
        public double BuyItNowAmount { get; set; } = 0;
        public string ImageURL { get; set; } = String.Empty;
        public string AnchorURL { get; set; } = String.Empty;
        public object Tag { get; set; } = new object();
        public string Type { get; set; } = String.Empty;
        public string embed { get;set;  } = String.Empty;
        public string embed_url { get; set; } = String.Empty;
        public string footer { get; set; } = String.Empty;
        public string provider { get; set; } = String.Empty;
        public string ImageURLFromAPI()
        {
            if (Type == "video")
            {
                return ImageURL;
            }
            string sData = FreshUpload.GetImageEncodedURLDecision(ImageURL);
            return sData;
        }
    }

    public class ERC20Balance
    {
        public Dictionary<string,double> Balances = new Dictionary<string,double>();
        public Dictionary<string, double> Prices = new Dictionary<string, double>();
        public void SetBal(string sAsset, double price)
        {
            Balances[sAsset] = price;   
        }
        public double GetBal(string Asset)
        {
            double nOut = 0;
            Balances.TryGetValue(Asset, out nOut);
            return nOut;
        }

        public void SetPrice(string sAsset, double price)
        {
            Prices[sAsset] = price;
        }
        public double GetPrice(string Asset)
        {
            double nOut = 0;
            Prices.TryGetValue(Asset, out nOut);
            return nOut;
        }



        public string ERC20Address { get; set; } = String.Empty;
        public ERC20Balance(int nUseNative)
        {
            bool f1 = Init(nUseNative).Result;
        }
        public async Task<bool> Init(int nUseNative)
        {
            Order o = new Order();
            o.Symbol = "SHIBA";
            o.Session = AppSession.BBP;
            o.UseNative = nUseNative;
            try
            {
                OrderResult orShib = await BBPAPI.Interface.Core.GetERC20BalanceBSC(o);
                o.Symbol = "BBP";
                OrderResult orBBP = await BBPAPI.Interface.Core.GetERC20BalanceBSC(o);
                o.Symbol = "BSC";
                OrderResult orBSC = await BBPAPI.Interface.Core.GetERC20BalanceBSC(o);
                SetBal("SHIBA", orShib.Balance);
                SetBal("BBP", orBBP.Balance);
                SetBal("BSC", orBSC.Balance);
                SetPrice("SHIBA", orShib.Price);
                SetPrice("BBP", orBBP.Price);
                SetPrice("BSC", orBSC.Price);
                ERC20Address = orBBP.Address;
            }
            catch(Exception ex)
            {
                BMSCommon.Common.Log(ex.Message);
            }
            return true;
        }
    }


}
