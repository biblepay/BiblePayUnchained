using BBPAPI;
using BMSCommon;
using BMSCommon.Model;
using System.Data;
using System.Data.SqlClient;

namespace BBP.CORE.API.Database
{
    public class NFTProcs
    {

        public static void UpsertNFT(RetiredNFT n)
        {
            string sSQL = "Delete from NFT where tokenid=@tokenid;\r\nInsert into NFT (added,name,description,TreasureChestDescription, AssetURL, TreasureChestURL, JsonURL, TreasureChestJSONURL, TokenID , Type, "
                + " BuyItNoWAmount, OwnerERC20Address,  SoulBound,   Marketable, Deleted, Hidden, Version, Chain, Category) values (getdate(),@name,@description,@tcd,@asseturl,@tcurl,@jsonurl,"
                + "@tcjurl,@tokenid,@type"
                + ",@bna,@ercaddress,@soulbound,@marketable,@deleted,@hidden,@version,@chain,@category);";
            SqlCommand s = new SqlCommand(sSQL);
            s.Parameters.AddWithValue("@name", n.Name);
            s.Parameters.AddWithValue("@description", n.Description);
            s.Parameters.AddWithValue("@tcd", n.TreasureChestDescription.ToStr());
            s.Parameters.AddWithValue("@asseturl", n.AssetURL);
            s.Parameters.AddWithValue("@tcurl", n.TreasureChestURL);
            s.Parameters.AddWithValue("@jsonurl", n.JSONURL);
            s.Parameters.AddWithValue("@tcjurl", n.TreasureChestJSONURL);
            s.Parameters.AddWithValue("@tokenid", n.TokenID);
            s.Parameters.AddWithValue("@type", n.Type.ToStr());
            s.Parameters.AddWithValue("@bna", n.BuyItNowAmount);
            s.Parameters.AddWithValue("@ercaddress", n.OwnerERC20Address);
            s.Parameters.AddWithValue("@soulbound", n.SoulBound.ToInt32());
            s.Parameters.AddWithValue("@marketable", n.Marketable.ToInt32());
            s.Parameters.AddWithValue("@deleted", n.Deleted.ToInt32());
            s.Parameters.AddWithValue("@hidden", n.hidden.ToInt32());
            s.Parameters.AddWithValue("@version", n.Version.ToInt32());
            s.Parameters.AddWithValue("@chain", n.Chain.ToStr());
            s.Parameters.AddWithValue("@category", n.Category);
            SQLDatabase0.ExecuteNonQuery(s, "");
        }

        public static List<RetiredNFT>GetNFTs2()
        {
            string sSQL = "Select * from NFT where isnull(deleted,0)=0 order by tokenid;";
            SqlCommand s = new SqlCommand(sSQL);
            DataTable dt = SQLDatabase0.GetDataTable(sSQL);
            List<RetiredNFT> l = new List<RetiredNFT>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                RetiredNFT n = new RetiredNFT();
                DataRow dr = dt.Rows[i];
                n.Name = dr["name"].ToStr();
                n.Description = dr["description"].ToStr();
                n.TreasureChestDescription = dr["TreasureChestDescription"].ToStr();
                n.JSONURL = dr["JSONURL"].ToStr();
                n.TreasureChestJSONURL = dr["TreasureChestJSONURL"].ToStr();
                n.TokenID = dr["TokenID"].ToStr();
                n.AssetURL = dr["AssetURL"].ToStr();

                n.Type = dr["Type"].ToStr();
                n.BuyItNowAmount = dr["BuyItNowAmount"].ToDouble();
                n.OwnerERC20Address = dr["OwnerERC20Address"].ToStr();
                n.SoulBound = dr["SoulBound"].ToInt32();
                n.Marketable = dr["Marketable"].ToInt32();
                n.Deleted = dr["Deleted"].ToInt32();
                n.hidden = dr["hidden"].ToInt32();
                n.Version = dr["Version"].ToInt32();
                n.Chain = dr["Chain"].ToStr();
                n.Category = dr["Category"].ToStr();
                l.Add(n);
            }
            return l;
        }


    }
}
