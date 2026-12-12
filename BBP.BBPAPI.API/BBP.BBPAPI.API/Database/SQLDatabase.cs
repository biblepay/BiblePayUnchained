using BMSCommon;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;

namespace BBPAPI
{

    public static class SQLDatabase0
    {


        private static string PCS(bool fTestNet, string sDomain)
        {

            string sDB = "bbp";
            string sDbHost = "bbp1"; ;
            string sUser = DbUser();
            string sPass = DbPassword(sUser);

            string connStr = "server=" + sDbHost + ";user=" + sUser + ";database=" + sDB + ";Connect Timeout=90;password="
                + sPass + ";";
            return connStr;
        }


        // For SqlBulkCopy (WeeklyOptionsService): the same login as everything else here.
        internal static string ConnectionString() => PCS(false, "");

        // Database login (2026-11-22): bms.conf "dbuser" (e.g. bbpapi, db_owner of bbp only); "sa" if not set.
        // The password for a non-sa user comes from "dbpasswordapi", so "dbpassword" can stay the sa password that other
        // projects sharing this conf file still use. Also used by Sidechain.PCS.
        public static string DbUser()
        {
            string s = BMSCommon.Common.GetConfigKeyValue("dbuser");
            return String.IsNullOrEmpty(s) ? "sa" : s;
        }

        public static string DbPassword(string sUser)
        {
            if (!String.Equals(sUser, "sa", StringComparison.OrdinalIgnoreCase))
            {
                string sApi = BMSCommon.Common.GetConfigKeyValue("dbpasswordapi");
                if (String.IsNullOrEmpty(sApi))
                {
                    BMSCommon.Common.Log("SQLDatabase: dbuser is '" + sUser + "' but dbpasswordapi is missing from bms.conf.");
                }
                return sApi;
            }
            return BMSCommon.Common.GetConfigKeyValue("dbpassword");
        }

        public static bool ExecuteNonQuery(StringBuilder sb)
        {
            string s1 = sb.ToString();
            string[] v = s1.Split("\r\n");
            StringBuilder babyString = new StringBuilder();
            int nBuilt = 0;
            for (int i = 0; i < v.Length; i++)
            {
                babyString.Append(v[i]);
                nBuilt++;
                if (nBuilt > 50)
                {
                    ExecuteNonQuery(babyString.ToString());
                    babyString = new StringBuilder();
                    nBuilt = 0;
                }
            }

            if (babyString.Length > 1)
            {
                ExecuteNonQuery(babyString.ToString());
            }

            return true;
        }
        public static bool ExecuteNonQuery(string sql)
        {

            if (sql == String.Empty)
            {
                return false;
            }
            SqlCommand s = new SqlCommand(sql);
            bool fResult = ExecuteNonQuery(s, "localhost");
            return fResult;
        }

        public static bool UserPlaysRole(string sUserID)
        {
            string sql = "Select count(*) ct from options.Role inner join UserRole on UserRole.RoleID = Role.ID where UserRole.UserID = @userid;";
            SqlCommand s = new SqlCommand(sql);
            s.Parameters.AddWithValue("userid", sUserID);
            double nCt = GetScalarDouble(s, "ct");
            return nCt > 0 ? true : false;
        }

        public static bool ExecuteNonQuery(SqlCommand c1, string sDomain)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(PCS(false, sDomain)))
                {
                    c1.Connection = connection;
                    c1.CommandTimeout = 580;
                    c1.Connection.Open();
                    c1.ExecuteNonQuery();
                    c1.Connection.Close();
                    return true;
                }
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("Violation of PRIMARY KEY"))
                {
                    return false;
                }
                if (ex.Message.Contains("There is already an object"))
                {
                    return true;
                }

                return false;
            }
        }


        public static bool ExecuteNonQueryThrowError(SqlCommand c1, string sDomain)
        {
            using (SqlConnection connection = new SqlConnection(PCS(false, sDomain)))
            {
                c1.Connection = connection;
                c1.CommandTimeout = 480;
                c1.Connection.Open();
                c1.ExecuteNonQuery();
                c1.Connection.Close();
                return true;
            }
        }

        public static string GetScalarString(SqlCommand cmd, string sField)
        {
            DataTable dt = GetDataTable(cmd);
            if (dt.Rows.Count < 1)
                return "";
            string s = dt.Rows[0][sField].ToStr();
            return s;
        }

        public static string GetScalarString(string sql, string sField)
        {
            SqlCommand cmd = new SqlCommand(sql);
            DataTable dt = GetDataTable(cmd);
            if (dt.Rows.Count < 1)
                return "";
            string s = dt.Rows[0][sField].ToStr();
            return s;
        }


        public static double GetScalarDouble(SqlCommand cmd, string sField)
        {
            double n = BMSCommon.Common.GetDouble(GetScalarString(cmd, sField));
            return n;
        }

        public static DataTable GetDataTable(string sql)
        {
            SqlCommand s = new SqlCommand(sql);
            DataTable dt = GetDataTable(s);
            return dt;
        }


        public static DataTable GetDataTable(SqlCommand cmd, string sConnection = "localhost")
        {
            {
                SqlConnection conn = new SqlConnection(PCS(false, sConnection));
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

