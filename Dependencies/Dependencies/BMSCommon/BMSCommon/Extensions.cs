using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Numerics;
using System.Reflection;
using static BMSCommon.Common;

namespace BMSCommon
{

    public static class Extensions
    {

        public static DateTime ToDateOnly(this object dt)
        {
            DateTime dt0 = Convert.ToDateTime(dt);
            DateTime dt1 = new DateTime(dt0.Year, dt0.Month, dt0.Day);
            return dt1;
        }


		public static string[] Split(this string @this, string separator, StringSplitOptions option = StringSplitOptions.None)
		{
			return @this.Split(new[] { separator }, option);
		}
		public static int ToInt(this DataRow row, int index)
        {
            return Convert.ToInt32(row[index].ToString());
        }

        public static int ToInt(this DataRow row, string index)
        {
            return Convert.ToInt32(row[index].ToString());
        }
        public static TimeSpan Elapsed(this DateTime datetime)
        {
            return DateTime.Now - datetime;
        }

        public static DataTable FilterDataTable(this DataTable table, string sql)
        {
            try
            {
                DataRow[] dr1 = table.Select(sql);
                DataTable dtNew = new DataTable();
                if (dr1.Length > 0)
                {
                    dtNew = table.Clone();

                    foreach (DataRow temp in dr1)
                    {
                        dtNew.ImportRow(temp);
                    }
                }
                return dtNew;
            }
            catch (Exception)
            {
                DataTable dt1 = new DataTable();
                return dt1;
            }
        }

        public static string ToIsoDate(this DateTime dt)
        {
            // To Iso8601Date
            string s = dt.ToString("yyyy-MM-ddTHH:mm:ss");
            return s;
        }
        public static DataTable ToDataTable<T>(object @this)
		{
			List<T> dataObject = (List<T>)@this;   
			Type tpDataObject = dataObject.GetType().GetGenericArguments().Single();

			DataTable tbl = new DataTable();
            int iRow = 0;
            for (int y = 0; y < dataObject.Count; y++)
            {
                object curObject = dataObject[y];
				DataRow dataRow = tbl.NewRow();
				foreach (var property in tpDataObject.GetProperties(BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance))
                {
                    //var da = GetAttributeFrom<DisplayAttribute>(objU, info.Name).Name

                    if (property.GetIndexParameters().Length == 0)
                    {
                        //PropertyInfo p2 = t.GetProperty(column.ColumnName, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);
                        if (property.CanRead)
                        {
                            if (iRow == 0)
                            {
                                DataColumn clm = tbl.Columns.Add(property.Name, property.PropertyType);
                            }
                            var val1 = property.GetValue(curObject, null);
                            dataRow[property.Name] = val1;

                        }
                    }
                }
                iRow++;
				tbl.Rows.Add(dataRow);
				tbl.AcceptChanges();
			}

			return tbl;
		}

		public static T GetAttributeFrom<T>(object instance, string propertyName) where T : Attribute
		{
			var attrType = typeof(T);
			var property = instance.GetType().GetProperty(propertyName);
			return (T)property.GetCustomAttributes(attrType, false).First();
		}

		public static DataTable SortDataTable(this DataTable table, string sql)
        {
            try
            {
                table.DefaultView.Sort = sql;
                table.DefaultView.ApplyDefaultSort = true;
                return table;
            }
            catch (Exception)
            {
                return table;
            }

        }

        public static DataTable FilterAndSort(this DataTable table, string sFilter, string sSort)
        {
            try
            {
                DataRow[] dr1 = table.Select(sFilter, sSort);
                DataTable dtNew = new DataTable();
                if (dr1.Length > 0)
                {
                    dtNew = table.Clone();

                    foreach (DataRow temp in dr1)
                    {
                        dtNew.ImportRow(temp);
                    }
                }
                return dtNew;
            }
            catch (Exception)
            {
                DataTable dt1 = new DataTable();
                return dt1;
            }
        }


        public static Int32 AsInt32(this object obj)
        {
            return Convert.ToInt32(obj);
        }
        public static double AsDouble(this object obj)
        {
            double d = Common.GetDouble(obj);
            return d;
        }

        public static string ToShortDateString(this object obj)
        {
            if (obj == null || obj.ToString() == String.Empty)
            {
                return String.Empty;
            }
            DateTime dt = Convert.ToDateTime(obj);
            return dt.ToShortDateString();
        }
        public static string Percentage2(this object obj)
        {
            double n = Math.Round(AsDouble(obj) * 100, 2);
            string s = n.ToString() + "%";
            return s;
        }

        public static int WordCount(this String str)
        {
            return str.Split(new char[] { ' ', '.', '?' },
                             StringSplitOptions.RemoveEmptyEntries).Length;
        }

        public static Guid ToGuid(this object o)
        {
            return o.ToGuid();
        }

        public static Guid ToGuid(this String str)
        {
            return str.ToGuid();
        }

        public static DateTime ToDate(this String str)
        {
            if (str == String.Empty) return Convert.ToDateTime("1-1-1900");
            try
            {
                return Convert.ToDateTime(str);

            }
            catch (Exception)
            {
                return Convert.ToDateTime("1-1-1900");
            }
        }

        public static String ToStr(this object o)
        {
            if (o == null) return String.Empty;
            return o.ToString();
        }

        public static String ToMMDDYYYY(this object o)
        {
            DateTime dt = o.ToDateTime();
            string sFormat = dt.ToString("MMddyyyy");
            return sFormat;
        }

        public static DateTime ToDateTime(this object o)
        {
            try
            {
                if (o == null || o == DBNull.Value) return DateTime.MinValue;

                DateTime dt = Convert.ToDateTime(o.ToString());
                return dt;
            }
            catch (Exception)
            {
                return DateTime.MinValue;
            }
        }
        public static double ToDouble(this object o)
        {
            double d = GetDouble(o);
            return d;
        }
        public static float ToFloat0(this object o)
        {
            double d = GetDouble(o);
            float f = (float)d;
            return f;
        }

        public static Int32 Val(object sInput)
        {
            if (sInput == null || sInput == DBNull.Value) return 0;
            return Convert.ToInt32(sInput);
        }
        public static bool IsNullOrEmpty(this string str)
        {
            if (str == null || str == String.Empty)
                return true;
            return false;
        }

        public static string TrimAndReduce(this string str)
        {
            return str.Trim();
        }

        public static string ToNonNullString(this object o)
        {
            if (o == null)
                return String.Empty;
            return o.ToString();
        }

        public static string[] Split(this string str, string sDelimiter)
        {
            string[] vSplitData = str.Split(new string[] { sDelimiter }, StringSplitOptions.None);
            return vSplitData;
        }

        public static string StrToMilitaryTime(this string o)
        {
            return ToMilitaryTime(o);
        }
        public static string ToMilitaryTime(this object o)
        {
            if (o == null)
            {
                return String.Empty;
            }
            DateTime dt = Convert.ToDateTime(o).AddHours(12);
            string sMyMilitary = dt.ToString("MM-dd-yy HH:mm");
            return sMyMilitary;
        }

        public static BigInteger ToBigInt10(this int d)
        {
            BigInteger b = new BigInteger(d*10000000000);
            return b;
        }

        public static BigInteger ToBigInt17(this decimal d)
        {
            BigInteger b = new BigInteger(d * 100000000000000000);
            return b;
        }

        public static BigInteger ToBigIntPower(this decimal d, int nToPower)
        {
            BigInteger big1 = BigInteger.Pow(10, nToPower); // 10^28
            BigInteger bigMain = new BigInteger(d);
            BigInteger big2 = BigInteger.Multiply(big1, bigMain);
            return big2;
        }

        public static BigInteger ToBigInt28(this decimal d)
        {
            BigInteger big1 = BigInteger.Pow(10, 28); // 10^28
            BigInteger bigMain = new BigInteger(d);
            BigInteger big2 = BigInteger.Multiply(big1, bigMain);
            return big2;
        }

        public static BigInteger ToBigInt18(this decimal d)
        {
            BigInteger b = new BigInteger(d * 1000000000000000000);
            return b;
        }

        public static BigInteger ToBigInt(this string d)
        {
            BigInteger b = BigInteger.Parse(d);
            return b;
        }
        public static BigInteger ToBigInt0(this decimal d)
        {
            BigInteger b = new BigInteger(d);
            return b;
        }
        public static string ToCurrencyDollars3(this object o)
        {
            double nAmt = Math.Round(GetDouble(o), 3);
            string sAmt =  nAmt.ToString("C3");
            return sAmt;
        }

        public static string ToCurrencyDollars2(this object o)
        {
            double nAmt = Math.Round(GetDouble(o), 3);
            string sAmt = nAmt.ToString("C2");
            return sAmt;
        }

        public static bool IntToBoolean(this object o)
        {
            double nInt = GetDouble(o);
            if (nInt == 1) return true;
            if (nInt == 0) return false;
            return false;
        }

		public static int BoolToInt(this object o)
		{
            bool f = Convert.ToBoolean(o);
            int n = f == true ? 1 : 0;
            return n;
		}

		public static string ToCurrencyBBP(this object o)
        {
            double nAmt = Math.Round(GetDouble(o), 2);
            string sAmt = "₿ " + nAmt.ToString();
            return sAmt;
        }

		public static string ToCurrency(this object obj)
		{
			double nDouble = GetDouble(obj);
			string s = nDouble.ToString("C2");
			return s;
		}

		public static string ToPercentage(this object obj)
		{
			double n = Math.Round(GetDouble(obj) * 100, 2);
			string s = n.ToString() + "%";
			return s;
		}
		public static float ToFloat(this object o)
        {
            double n = GetDouble(o);
            return (float)n;
        }

        public static string ToStr2(this string o)
        {
            if (o == null) return "";
            return o.ToString();
        }

        public static double ToDouble(this string o)
        {
            try
            {
                if (o == null)
                    return 0;
                if (o.ToString() == string.Empty)
                    return 0;
                double d = Convert.ToDouble(o.ToString());
                return d;
            }
            catch (Exception)
            {
                return 0;
            }
        }

    }

	public static class MyObjectExtensions
	{
		public static bool IsEmpty(this DateTime o)
		{
			string s = o.ToShortDateString();
			bool fEmpty = (s == "1/1/0001");
			return fEmpty;
		}

		public static DateTime ToDateTime(this DateTime? dt)
		{
			if (dt == null)
				return new DateTime();
			return Convert.ToDateTime(dt);
		}
		public static double StandardDeviation0(IEnumerable<double> sequence)
		{
			double result = 0;

			if (sequence.Any())
			{
				double average = sequence.Average();
				double sum = sequence.Sum(d => Math.Pow(d - average, 2));
				result = Math.Sqrt((sum) / sequence.Count());
			}
			return result;
		}

         
		public static double StandardDeviationBest(this IEnumerable<double> values)
		{
			double avg = values.Average();
			return Math.Sqrt(values.Average(v => Math.Pow(v - avg, 2)));
		}



		public static double StdDev(IEnumerable<double> sequence)
		{
			if (sequence.Count() == 0)
				return 0;

			double average = sequence.Average();
			double sumOfSquaresOfDifferences = sequence.Select(val => (val - average) * (val - average)).Sum();
			double sd = Math.Sqrt(sumOfSquaresOfDifferences / sequence.Count());
			return sd;
		}

		public static Int32 ToInt32(this object obj)
		{
            try
            {
                if (obj == DBNull.Value || obj == null)
                {
                    return 0;
                }
                return Convert.ToInt32(obj);
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log(ex.Message);
                return 0;
            }
		}

        public static long ToLong(this object obj)
        {
            try
            {
                return Convert.ToInt64(obj);
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log(ex.Message);
                return 0;
            }
        }


		public static string ToTwoDigits(this object obj)
		{
			double nDouble = GetDouble(obj);
			string s = nDouble.ToString("0.00");
			return s;
		}
		public static string ToMilitaryTime2(this object o)
		{
			if (o == null)
			{
				return String.Empty;
			}
			DateTime dt = Convert.ToDateTime(o);
			string sMyMilitary = dt.ToString("MM-dd-yy HH:mm");
			return sMyMilitary;
		}
	
	}

}
