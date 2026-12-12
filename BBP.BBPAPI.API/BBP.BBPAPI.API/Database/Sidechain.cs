using BBP.CORE.API.Utilities;
using BMSShared;
using System.Data;
using System.Data.SqlClient;
using System.Reflection;


namespace BBP.CORE.API.Database
{
    public class Sidechain
    {
        private static string PropertyToMSSQLType(PropertyInfo myProp)
        {
            if (myProp.PropertyType == typeof(string))
            {
                if (myProp.Name.ToUpper() == "VALUE" || myProp.Name.ToUpper()=="CLIENTKEY" || myProp.Name.ToUpper()=="SERVERKEY" || myProp.Name.ToUpper()=="LISTASSETS")
                {
                    return "varchar(2000)";
                }
                else if (myProp.Name.ToUpper()=="DESCRIPTION")
                {
                    return "varchar(max)";
                }
                return "varchar(512)";
            }
            else if (myProp.PropertyType == typeof(int) 
                || myProp.PropertyType == typeof(short)
                || myProp.PropertyType == typeof(Int64))
            {
                return "int";
            }
            else if (myProp.PropertyType == typeof(DateTime) )
            {
                return "datetime";
            }
            else if (myProp.PropertyType == typeof(DateOnly))
            {
                return "date";
            }
            else if (myProp.PropertyType == typeof(Double) || myProp.PropertyType == typeof(float)
                || myProp.PropertyType == typeof(Decimal))
            {
                return "float";
            }
            else
            {
                return "varchar(256)";
            }
        }

        public static string ScriptCreateTable(object oReferenceObject)
        {
            if (oReferenceObject == null)
            {
                return String.Empty;
            }
            Type t = oReferenceObject.GetType();
            string sTableName = GetTableNameByType(t);
            string sCreate = "IF OBJECT_ID(N'{tbl}', N'U') IS NULL\r\nBEGIN\r\n CREATE TABLE {tbl} ({fields}) \r\nEND;";
            sCreate = sCreate.Replace("{tbl}", sTableName);
            PropertyInfo[] properties = t.GetProperties();

            string sSchema = String.Empty;
            foreach (PropertyInfo property in properties)
            {
                string sType = PropertyToMSSQLType(property);
                string sRow = "[" + property.Name + "] " + sType + ",";
                sSchema += sRow;
            }
            if (sSchema.Length > 1)
            {
                sSchema = sSchema.Substring(0, sSchema.Length - 1);
            }
            sCreate = sCreate.Replace("{fields}", sSchema);


            return sCreate;
        }

        public static bool CreateView(object oRefObj)
        {
            string sSQL = ScriptCreateTable(oRefObj);
            bool f = ExecuteNonQuery(sSQL);
            return f;
        }

        public static string ScriptDeleteObject(object o)
        {
            // script a delete by primary key
            Type t = o.GetType();
            string sPK = QuorumUtils.GetPrimaryKeyName(t);
            string sVal = GenericTypeManipulation.GetPropertyValue(o, sPK);
            string sDel = "DELETE FROM {TBL} WHERE {ID}='{VALUE}';";
            sDel = sDel.Replace("{TBL}", GetTableNameByObj(o));
            sDel = sDel.Replace("{ID}", sPK);
            sDel = sDel.Replace("{VALUE}", sVal);
            return sDel;
        }

        public static string ScriptUpsertObject(object o)
        {
            string sDel = ScriptDeleteObject(o);
            string sIns = ScriptObjectInsert(o);
            string sCombined = sDel + "\r\n" + sIns;
            return sCombined;
        }
        public static bool UpsertObject(object o)
        {
            string sUpsert = ScriptUpsertObject(o);
            bool f = ExecuteNonQuery(sUpsert);
            return f;
        }

        public static string GetTableNameByObj(object o)
        {
            Type t = o.GetType();
            return GetTableNameByType(t);
        }

        public static string GetTableNameByType(Type t)
        {
            string sTableName = t.FullName ?? String.Empty;
            sTableName = sTableName.Replace(".", "_");
            return sTableName;
        }

        private static DateTime dtMinMSSQL = Convert.ToDateTime("1-1-1800");
        public static string ScriptObjectInsert(object o)
        {
            Type t = o.GetType();
            string sIns = "INSERT INTO {TBL} ({FIELDS}) VALUES ({VALUES});";
            PropertyInfo[] properties = t.GetProperties();
            string sTableName = GetTableNameByObj(o);

            string sFields = String.Empty;
            string sValues = String.Empty;
            foreach (PropertyInfo property in properties)
            {
                bool fHide = false;
                if (property.Name=="ERC20Signature" && sTableName=="BMSCommon_Model_User")
                {
                    fHide = true;
                }
                if (!fHide)
                {
                    sFields += "[" + property.Name + "],";
                    object oVal = GenericTypeManipulation.GetPropertyValue(o, property.Name);
                    string sVal = oVal.ToString() ?? String.Empty;
                    // if the property is a date, we must use the ISO8601 format:
                    if (property.PropertyType == typeof(DateTime) || property.PropertyType == typeof(DateOnly))
                    {
                        DateTime dtRef = Convert.ToDateTime(oVal);
                        sVal = dtRef.ToString("yyyy-MM-ddTHH:mm:ss");
                        if (dtRef < dtMinMSSQL)
                        {
                            sVal = "null";

                        }

                    }
                    sVal = sVal.Replace("'", "''");

                    if (sVal.StartsWith("A7EQKSzQoFQrqB6OGgXQLMgMpU"))
                    {
                        // Old voximplant service
                        sVal = "...";
                    }


                    if (sVal == "null")
                    {
                        sValues += sVal + ",";
                    }
                    else
                    {
                        sValues += "'" + sVal + "',";
                    }
                }
            }
            if (sFields.Length > 0) sFields = sFields.Substring(0, sFields.Length - 1);
            if (sValues.Length > 0) sValues = sValues.Substring(0, sValues.Length - 1);
            sIns = sIns.Replace("{TBL}", sTableName);
            sIns = sIns.Replace("{FIELDS}", sFields);
            sIns = sIns.Replace("{VALUES}", sValues);
            return sIns;
        }

        private static string PCS(bool fTestNet, string sDomain)
        {
            string sDB = "bbp";
            string sDbHost = "bbp1"; ;
            string sUser = BBPAPI.SQLDatabase0.DbUser();             // bms.conf dbuser / dbpasswordapi (2026-11-22)
            string sPass = BBPAPI.SQLDatabase0.DbPassword(sUser);
            string connStr = "server=" + sDbHost + ";user=" + sUser + ";database=" + sDB + ";Connect Timeout=90;password="
                + sPass + ";";
            return connStr;
        }

        public static string GetConnStr()
        {
            string sFolder = BMSCommon.Common.GetFolder("Database");
            string sFile = "bbp.db";
            string sPath = Path.Combine(sFolder, sFile);
            string sCN = "Data source=" + sPath;
            return sCN;
        }
        public static bool ExecuteNonQuery(string sql)
        {
            try
            {
                using (SqlConnection connection = new SqlConnection(PCS(false, "")))
                {
                    connection.Open();
                    using (var command = connection.CreateCommand())
                    {
                        command.CommandText = sql;
                        command.ExecuteNonQuery();
                        return true;
                    }
                }
            } catch (Exception ex)
            {
                BMSCommon.Common.Log(ex.Message);
                return false;
            }
        }
        public static List<T> GetViewObjects<T>(string sWhere = "", string sOrderby = "")
        {
            Type t = typeof(T);
            List<T> l = new List<T>();
            try
            {
                // populates an object with values from a data row
                using (SqlConnection connection = new SqlConnection(PCS(false, "")))
                {
                    connection.Open();
                    using (var command = connection.CreateCommand())
                    {
                        string sTableName = GetTableNameByType(t);
                        string sql = "Select * from {TBL} {WHERE} {ORDERBY}";
                        if (sWhere != String.Empty)
                        {
                            sWhere = "WHERE " + sWhere;
                        }
                        if (sOrderby != String.Empty)
                        {
                            sOrderby = "ORDER BY " + sOrderby;
                        }
                        sql = sql.Replace("{TBL}", sTableName);
                        sql = sql.Replace("{WHERE}", sWhere);
                        sql = sql.Replace("{ORDERBY}", sOrderby);

                        command.CommandText = sql;
                        var reader = command.ExecuteReader();
                        while (reader.Read())
                        {
                            T? obj = (T?)Activator.CreateInstance(typeof(T));
                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                string sField = reader.GetName(i);
                                object oValue = reader[i];
                                PropertyInfo? property = t.GetProperty(sField, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);
                                if (sField=="Permissions" || sField=="ERC20Signature" || (sTableName=="BMSCommon_Model_Proposal" && sField == "User"))
                                {
                                    continue;
                                }
                                if (property != null)
                                {
                                    if (oValue == DBNull.Value)
                                    {
                                        oValue = null;
                                    }
                                    property.SetValue(obj, GenericTypeManipulation.ChangeType(oValue, property.PropertyType), null);
                                }
                            }
                            if (obj != null)
                            {
                                l.Add(obj);
                            }
                        }
                    }
                }
                return l;
            }
            catch (Exception)
            {
                return l;
            }
        }

        public static DataTable GetDataTable(string sql)
        {
            SqlCommand c = new SqlCommand(sql);
            DataTable t = GetDataTable(c, "");
            return t;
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
