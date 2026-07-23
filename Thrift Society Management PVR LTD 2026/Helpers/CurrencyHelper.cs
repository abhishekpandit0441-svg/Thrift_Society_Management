using System.Globalization;

namespace Thrift_Society_Management_PVR_LTD_2026.Helpers
{
    public static class CurrencyHelper
    {
        private static readonly CultureInfo India = new CultureInfo("en-IN");

        public static string INR(decimal amount)
        {
            return string.Format(India, "₹ {0:N2}", amount);
        }

        public static string INR(decimal? amount)
        {
            return string.Format(India, "₹ {0:N2}", amount ?? 0);
        }
    }

}
