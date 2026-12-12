using BMSCommon;
using System;
using System.Collections.Generic;
using System.Data;
//using System.Data.SqlClient;
using System.Linq;
using System.Text;
using MySql.Data.MySqlClient;

namespace BBPAPI
{

    public static class MySQLDatabase
    {


        private static string PCS(bool fTestNet, string sDomain)
        {

            string sDB = "SMF";
            string sUser = "SMF";
            string sPass = "";
            string sDbHost = "forumsql.biblepay.org"; ;

            sPass = BMSCommon.Common.GetConfigKeyValue("mysqldbpassword");

            string connStr = "server=" + sDbHost + ";user ID=" + sUser + ";database=" + sDB + ";Connect Timeout=14;password="
                + sPass + ";";
            return connStr;
        }


        public static bool ExecuteNonQuery(string sql)
        {

            
            MySqlConnection conn = new MySqlConnection(PCS(false, ""));
            conn.Open();
            MySqlCommand s = new MySqlCommand(sql, conn);

            s.ExecuteNonQuery();
            return true;
        }

        public static string GetScalarValue(string sql, string sFieldName)
        {
            MySqlCommand c = new MySqlCommand(sql);
            DataTable dt = GetDataTable(sql);
            if (dt.Rows.Count < 1) return "";
            DataRow dr = dt.Rows[0];
            string sValue = dr[sFieldName].ToStr();
            return sValue;
        }

        public static DataTable GetDataTable(string sql)
        {
            MySqlCommand s = new MySqlCommand(sql);
            DataTable dt = GetDataTable(s);
            return dt;
        }


        public static DataTable GetDataTable(MySqlCommand cmd, string sConnection = "localhost")
        {
            {
                MySqlConnection conn = new MySqlConnection(PCS(false, sConnection));
                DataTable dt = new DataTable();
                try
                {
                    cmd.Connection = conn;
                    conn.Open();
                    cmd.CommandTimeout = 1200;
                    dt.Load(cmd.ExecuteReader());
                    conn.Close();
                    return dt;
                }
                catch (Exception ex)
                {
                    conn.Close();
                    BMSCommon.Common.Log(ex.ToString());
                }
                return dt;
            }
        }

    }
}

