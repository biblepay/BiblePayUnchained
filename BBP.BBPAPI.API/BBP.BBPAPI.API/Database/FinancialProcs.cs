using BBP.OPTIONS.API.Utilities.TastyTrade.TastyTradeModels;
using BBPAPI;
using BBPModelShared.Analysis;
using BMSCommon;
using BMSShared;
using Npgsql;
using Org.BouncyCastle.Bcpg.OpenPgp;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Security.Cryptography;
using System.Text;

namespace Options
{
    public static partial class DB
    {
        public class ConfigKey
        {
            public string Key { get; set; } = String.Empty;
            public string Value { get; set; } = String.Empty;   
            public DateTime Added { get; set; } = DateTime.MinValue;
            public TimeSpan Age { get; set; }
        }
        public static class Financial
        {
            // FINANCIAL

            public static bool SetKeyValue(string sKey, string sValue)
            {
                string sql = "Delete from dboptions.dbo.Config where TheKey=@key; Insert into dboptions.dbo.config (id,added,thekey,thevalue) values (newid(),getdate(),@key,@value);";
                SqlCommand s1 = new SqlCommand();
                s1.CommandType = CommandType.Text;
                s1.CommandText = sql;
                s1.Parameters.AddWithValue("@key", sKey);
                s1.Parameters.AddWithValue("@value", sValue);
                SQLDatabase0.ExecuteNonQuery(s1, "");
                return true;
            }
            public static bool SetKeyValue(string sKey, string sValue, bool fTestNet)
            {
                string sKeyName = fTestNet ? sKey + "_test" : sKey + "_prod";
                return SetKeyValue(sKeyName, sValue);
            }
            public static ConfigKey GetKeyValue(string sKey, bool fTestNet)
            {
                string sKeyName = fTestNet ? sKey + "_test" : sKey + "_prod";
                return GetKeyValue(sKeyName);
            }
            public static ConfigKey GetKeyValue(string sKey)
            {
                string sql = "Select Added,TheValue,ID from dboptions.dbo.Config where TheKey=@Key;";
                SqlCommand c1 = new SqlCommand();
                c1.CommandText = sql;
                c1.CommandType = CommandType.Text;
                c1.Parameters.AddWithValue("@key", sKey);
                DataTable dt0 = SQLDatabase0.GetDataTable(c1, "");
                ConfigKey k =                     new ConfigKey();
                if (dt0.Rows.Count > 0)
                {
                    k.Added = dt0.Rows[0]["Added"].ToDateTime();
                    k.Key = sKey;
                    k.Value = dt0.Rows[0]["TheValue"].ToStr();
                    k.Age = DateTime.Now - k.Added;
                }
                
                return k;
            }

            public static bool UpsertAnalysisPosition(AnalysisPosition a, string sTableName)
            {
                string sql3 = "Delete from " + sTableName + " where id = '" + a.id + "'";
                SqlCommand c1 = new SqlCommand(sql3);
                SQLDatabase0.ExecuteNonQuery(c1, "dboptions");
                for (int i = 0; i < a.Legs.Count; i++)
                {
                    PriceB p = a.Legs[i];
                    // (The try/catch here only did "throw ex;", which lost the stack trace; errors now propagate as they are.)
                    string sql2 = "Insert into " + sTableName
                        + " (id,enabled,userid,ordinal,strategy,midprice,Optype,symbol,strike,quantity,expiration,underlyingprice,added) values ('"
                        + a.id + "','"
                        + a.Enabled.ToInt32() + "','"
                        + a.UserID.ToString() + "','" + i.ToString()
                        + "', '" + a.Strategy + "','" + p.MidPrice + "','"
                        + p.Type
                        + "','" + p.Symbol + "','"
                        + p.Strike + "','" + p.Quantity + "','"
                        + p.Expiration + "','" + p.UnderlyingPrice + "',getdate());";
                    SqlCommand c = new SqlCommand(sql2);
                    SQLDatabase0.ExecuteNonQuery(c, "dboptions");
                }
                return true;
            }



            public static List<AnalysisPosition> RetrieveAnalysisPosition(OptionRequest sr)
            {
                string sql3 = "Select * from analysisPosition where userid = '" 
                    + sr.UserID
                    + "' and symbol='" + sr.Symbol + "' order by id,ordinal;";
                SqlCommand c1 = new SqlCommand(sql3);
                DataTable dt = SQLDatabase0.GetDataTable(c1, "dboptions");
                List<AnalysisPosition> lPos = new List<AnalysisPosition>();
                AnalysisPosition a = new AnalysisPosition();
                string sLastPosID = String.Empty;

                for (int i = 0; i < dt.Rows.Count; i++)
                {
					DataRow dr = dt.Rows[i];
					string sID = dr["id"].ToStr();
                    PriceB p = new PriceB();
                    p.Quantity = dr["Quantity"].ToInt32();
                    p.MidPrice = dr["MidPrice"].ToDouble();
                    p.Expiration = dr["Expiration"].ToDateTime();
                    p.Enabled = dr["Enabled"].ToInt32();
                    p.Type = dr["OpType"].ToStr();
                    p.Symbol = dr["Symbol"].ToStr();
                    p.Strike = dr["Strike"].ToDouble();
                    p.UnderlyingPrice = dr["UnderlyingPrice"].ToDouble();
                    string sCurID = dr["id"].ToStr();
                    if (sLastPosID != sCurID)
                    {
                        if (a.Legs.Count > 0)
                        {
                            lPos.Add(a);
                        }
                        a = new AnalysisPosition();
                        a.id = dr["id"].ToStr();
                        a.Symbol = dr["Symbol"].ToStr();
                        a.Strategy = dr["Strategy"].ToStr();
                        a.UserID = dr["userid"].ToStr();
                    }

                    a.Legs.Add(p);

                    sLastPosID = dr["id"].ToStr();

                    if (i == dt.Rows.Count-1)
                    {
                        lPos.Add(a);
                    }
				}
                return lPos;
            }



            public static string Mydt(DateTime dt)
            {
                string s = dt.ToString("yyyy-MM-dd 00:00:01");
                return s;
            }






        }

        // END OF FINANCIAL
    }
}
