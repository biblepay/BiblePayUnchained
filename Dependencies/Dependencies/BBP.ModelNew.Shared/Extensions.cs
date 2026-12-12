namespace BMSFunctionCommon
{

    public static class FunctionExtensions
    {

        public static DateTime ToDateOnly(this object dt)
        {
            DateTime dt0 = Convert.ToDateTime(dt);
            DateTime dt1 = new DateTime(dt0.Year, dt0.Month, dt0.Day);
            return dt1;
        }

        public static double GetDouble(object o)
        {
            try
            {
                if (o == null) return 0;
                if (o.ToString() == String.Empty) return 0;
                double d = Convert.ToDouble(o.ToString());
                return d;
            }
            catch (Exception)
            {
                // Someone probably entered letters here
                return 0;
            }
        }
        public static double ToDouble(this object o)
        {
            double d = GetDouble(o);
            return d;
        }

    }
}
